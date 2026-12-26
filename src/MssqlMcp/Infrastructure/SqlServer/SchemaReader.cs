using System.Data;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

using MssqlMcp.Application.Common.Options;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Common.Schema;
using MssqlMcp.Application.Databases;
using MssqlMcp.Application.Definitions;
using MssqlMcp.Application.Tables;
using MssqlMcp.Infrastructure.Queries;

namespace MssqlMcp.Infrastructure.SqlServer;

/// <summary>
/// Consultas fijas sobre sys.*: ningún texto del usuario se concatena en ellas.
/// </summary>
internal sealed class SchemaReader(ISqlConnectionFactory connectionFactory, IOptions<McpConfiguration> options) : ISchemaReader
{
    private const string DatabasesSql = "SELECT name, state_desc, collation_name FROM sys.databases ORDER BY name";

    /// <summary>
    /// Los filtros viajan como parámetros: un NULL desactiva el filtro. Las vistas solo entran con @includeViews = 1.
    /// Las filas estimadas suman las particiones del montón (index_id 0) o del índice agrupado (1); en una vista no aplican.
    /// </summary>
    private const string TablesSql =
        """
        SELECT
            s.name,
            o.name,
            CASE o.type WHEN 'U' THEN 'TABLE' ELSE 'VIEW' END,
            CASE o.type
                WHEN 'U' THEN (
                    SELECT SUM(p.rows) FROM sys.partitions AS p
                    WHERE p.object_id = o.object_id AND p.index_id IN (0, 1))
            END
        FROM sys.objects AS o
        INNER JOIN sys.schemas AS s ON s.schema_id = o.schema_id
        WHERE o.is_ms_shipped = 0
            AND (o.type = 'U' OR (o.type = 'V' AND @includeViews = 1))
            AND (@schema IS NULL OR s.name = @schema)
            AND (@nameLike IS NULL OR o.name LIKE @nameLike)
        ORDER BY s.name, o.name
        """;

    /// <summary>
    /// Tabla o vista por nombre exacto. La vista de catálogo solo muestra lo que el login puede ver: lo oculto es "no existe".
    /// </summary>
    private const string ObjectSql =
        """
        SELECT o.object_id, s.name, o.name, CASE o.type WHEN 'U' THEN 'TABLE' ELSE 'VIEW' END
        FROM sys.objects AS o
        INNER JOIN sys.schemas AS s ON s.schema_id = o.schema_id
        WHERE s.name = @schema AND o.name = @table AND o.type IN ('U', 'V')
        """;

    /// <summary>
    /// Un solo lote con los tres conjuntos de resultados, en este orden: columnas, índices y claves foráneas.
    /// </summary>
    private const string DescribeSql =
        """
        SELECT c.name, t.name, c.max_length, c.precision, c.scale, c.is_nullable, dc.definition, c.is_identity, cc.definition
        FROM sys.columns AS c
        INNER JOIN sys.types AS t ON t.user_type_id = c.user_type_id
        LEFT JOIN sys.default_constraints AS dc ON dc.object_id = c.default_object_id
        LEFT JOIN sys.computed_columns AS cc ON cc.object_id = c.object_id AND cc.column_id = c.column_id
        WHERE c.object_id = @objectId
        ORDER BY c.column_id;

        SELECT i.index_id, i.name, i.type_desc, i.is_unique, i.is_primary_key, i.filter_definition,
            c.name, ic.is_included_column, ic.is_descending_key
        FROM sys.indexes AS i
        INNER JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
        INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
        WHERE i.object_id = @objectId AND i.index_id > 0 AND i.is_hypothetical = 0
        ORDER BY i.index_id, ic.is_included_column, ic.key_ordinal, ic.index_column_id;

        SELECT fk.object_id, fk.name, pc.name, rs.name, ro.name, rc.name,
            fk.delete_referential_action_desc, fk.update_referential_action_desc
        FROM sys.foreign_keys AS fk
        INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
        INNER JOIN sys.columns AS pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
        INNER JOIN sys.objects AS ro ON ro.object_id = fkc.referenced_object_id
        INNER JOIN sys.schemas AS rs ON rs.schema_id = ro.schema_id
        INNER JOIN sys.columns AS rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
        WHERE fk.parent_object_id = @objectId
        ORDER BY fk.object_id, fkc.constraint_column_id;
        """;

    /// <summary>
    /// Vista, procedimiento, función (escalar, en línea o de tabla) o trigger de tabla, por nombre exacto. Solo se lee el comienzo
    /// del texto (@maxChars) y se informa su longitud total; NULL en ambos es un módulo cifrado o sin VIEW DEFINITION.
    /// </summary>
    private const string DefinitionSql =
        """
        SELECT s.name, o.name,
            CASE o.type WHEN 'V' THEN 'VIEW' WHEN 'P' THEN 'PROCEDURE' WHEN 'TR' THEN 'TRIGGER' ELSE 'FUNCTION' END,
            SUBSTRING(m.definition, 1, @maxChars),
            DATALENGTH(m.definition) / 2
        FROM sys.objects AS o
        INNER JOIN sys.schemas AS s ON s.schema_id = o.schema_id
        INNER JOIN sys.sql_modules AS m ON m.object_id = o.object_id
        WHERE s.name = @schema AND o.name = @name AND o.type IN ('V', 'P', 'FN', 'IF', 'TF', 'TR')
        """;

    private const int IdentifierLength = 128;
    private const int PatternLength = 256;

    public async Task<Result<IReadOnlyList<DatabaseDto>>> GetDatabasesAsync(CancellationToken cancellationToken = default)
    {
        Result<SqlConnection> opened = await connectionFactory.OpenAsync(null, cancellationToken);
        if (opened.IsFailure)
        {
            return opened.Error;
        }

        await using SqlConnection connection = opened.Value;
        await using SqlCommand command = new SqlCommand(DatabasesSql, connection) { CommandTimeout = options.Value.TimeoutSeconds };
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<DatabaseDto> databases = [];
        while (await reader.ReadAsync(cancellationToken))
        {
            // collation_name es NULL en las bases de datos que no están en línea.
            databases.Add(new DatabaseDto(
                reader.GetString(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? string.Empty : reader.GetString(2)));
        }

        return databases;
    }

    public async Task<Result<IReadOnlyList<TableDto>>> GetTablesAsync(
        string? database,
        string? schema,
        bool includeViews,
        string? nameLike,
        CancellationToken cancellationToken = default)
    {
        Result<SqlConnection> opened = await connectionFactory.OpenAsync(database, cancellationToken);
        if (opened.IsFailure)
        {
            return opened.Error;
        }

        await using SqlConnection connection = opened.Value;
        await using SqlCommand command = new SqlCommand(TablesSql, connection) { CommandTimeout = options.Value.TimeoutSeconds };
        command.Parameters.Add(new SqlParameter("@includeViews", SqlDbType.Bit) { Value = includeViews });
        command.Parameters.Add(new SqlParameter("@schema", SqlDbType.NVarChar, IdentifierLength) { Value = (object?)schema ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@nameLike", SqlDbType.NVarChar, PatternLength) { Value = (object?)nameLike ?? DBNull.Value });
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<TableDto> tables = [];
        while (await reader.ReadAsync(cancellationToken))
        {
            tables.Add(new TableDto(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetInt64(3)));
        }

        return tables;
    }

    public async Task<Result<TableDescriptionDto>> GetTableAsync(
        string? database,
        string schema,
        string table,
        CancellationToken cancellationToken = default)
    {
        Result<SqlConnection> opened = await connectionFactory.OpenAsync(database, cancellationToken);
        if (opened.IsFailure)
        {
            return opened.Error;
        }

        await using SqlConnection connection = opened.Value;

        await using SqlCommand objectCommand = new SqlCommand(ObjectSql, connection) { CommandTimeout = options.Value.TimeoutSeconds };
        objectCommand.Parameters.Add(new SqlParameter("@schema", SqlDbType.NVarChar, IdentifierLength) { Value = schema });
        objectCommand.Parameters.Add(new SqlParameter("@table", SqlDbType.NVarChar, IdentifierLength) { Value = table });

        int objectId;
        string actualSchema;
        string actualTable;
        string type;
        await using (SqlDataReader found = await objectCommand.ExecuteReaderAsync(cancellationToken))
        {
            if (!await found.ReadAsync(cancellationToken))
            {
                return TableErrors.NotFound(schema, table);
            }

            // Los nombres se devuelven como están en el catálogo (la comparación no distingue mayúsculas con la collation habitual).
            objectId = found.GetInt32(0);
            actualSchema = found.GetString(1);
            actualTable = found.GetString(2);
            type = found.GetString(3);
        }

        await using SqlCommand command = new SqlCommand(DescribeSql, connection) { CommandTimeout = options.Value.TimeoutSeconds };
        command.Parameters.Add(new SqlParameter("@objectId", SqlDbType.Int) { Value = objectId });
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<ColumnRow> columns = await ReadColumnsAsync(reader, cancellationToken);
        await reader.NextResultAsync(cancellationToken);
        List<IndexColumnRow> indexColumns = await ReadIndexColumnsAsync(reader, cancellationToken);
        await reader.NextResultAsync(cancellationToken);
        List<ForeignKeyColumnRow> foreignKeyColumns = await ReadForeignKeyColumnsAsync(reader, cancellationToken);

        return TableDescriptionAssembler.Assemble(actualSchema, actualTable, type, columns, indexColumns, foreignKeyColumns);
    }

    public async Task<Result<DefinitionDto>> GetDefinitionAsync(
        string? database,
        string schema,
        string name,
        int maxChars,
        CancellationToken cancellationToken = default)
    {
        Result<SqlConnection> opened = await connectionFactory.OpenAsync(database, cancellationToken);
        if (opened.IsFailure)
        {
            return opened.Error;
        }

        await using SqlConnection connection = opened.Value;
        await using SqlCommand command = new SqlCommand(DefinitionSql, connection) { CommandTimeout = options.Value.TimeoutSeconds };
        command.Parameters.Add(new SqlParameter("@schema", SqlDbType.NVarChar, IdentifierLength) { Value = schema });
        command.Parameters.Add(new SqlParameter("@name", SqlDbType.NVarChar, IdentifierLength) { Value = name });
        command.Parameters.Add(new SqlParameter("@maxChars", SqlDbType.Int) { Value = maxChars });
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            return DefinitionErrors.NotFound(schema, name);
        }

        // Los nombres se devuelven como están en el catálogo.
        string actualSchema = reader.GetString(0);
        string actualName = reader.GetString(1);
        if (reader.IsDBNull(3))
        {
            return DefinitionErrors.NotReadable(actualSchema, actualName);
        }

        string text = reader.GetString(3);
        int totalChars = (int)Math.Min(reader.GetInt64(4), int.MaxValue);

        return new DefinitionDto(actualSchema, actualName, reader.GetString(2), text, text.Length < totalChars, totalChars);
    }

    private static async Task<List<ColumnRow>> ReadColumnsAsync(SqlDataReader reader, CancellationToken cancellationToken)
    {
        List<ColumnRow> rows = [];
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new ColumnRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetInt16(2),
                reader.GetByte(3),
                reader.GetByte(4),
                reader.GetBoolean(5),
                reader.IsDBNull(6) ? null : reader.GetString(6),
                reader.GetBoolean(7),
                reader.IsDBNull(8) ? null : reader.GetString(8)));
        }

        return rows;
    }

    private static async Task<List<IndexColumnRow>> ReadIndexColumnsAsync(SqlDataReader reader, CancellationToken cancellationToken)
    {
        List<IndexColumnRow> rows = [];
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new IndexColumnRow(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetBoolean(3),
                reader.GetBoolean(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetString(6),
                reader.GetBoolean(7),
                reader.GetBoolean(8)));
        }

        return rows;
    }

    private static async Task<List<ForeignKeyColumnRow>> ReadForeignKeyColumnsAsync(SqlDataReader reader, CancellationToken cancellationToken)
    {
        List<ForeignKeyColumnRow> rows = [];
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new ForeignKeyColumnRow(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6),
                reader.GetString(7)));
        }

        return rows;
    }
}
