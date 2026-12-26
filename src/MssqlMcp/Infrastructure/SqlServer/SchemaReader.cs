using System.Data;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

using MssqlMcp.Application.Databases;
using MssqlMcp.Application.Options;
using MssqlMcp.Application.Results;
using MssqlMcp.Application.Schema;
using MssqlMcp.Application.Tables;

namespace MssqlMcp.Infrastructure.SqlServer;

// Consultas fijas sobre sys.*: ningún texto del usuario se concatena en ellas.
internal sealed class SchemaReader(ISqlConnectionFactory connectionFactory, IOptions<McpConfiguration> options) : ISchemaReader
{
    private const string DatabasesSql = "SELECT name, state_desc, collation_name FROM sys.databases ORDER BY name";

    // Los filtros viajan como parámetros: un NULL desactiva el filtro. Las vistas solo entran con @includeViews = 1.
    // Las filas estimadas suman las particiones del montón (index_id 0) o del índice agrupado (1); en una vista no aplican.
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
}
