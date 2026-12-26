using System.ComponentModel;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

using MssqlMcp.Application.Common.Options;
using MssqlMcp.Application.Common.Output;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Tables;
using MssqlMcp.Server.Common.Responses;
using MssqlMcp.Server.Databases;
using MssqlMcp.Server.Definitions;
using MssqlMcp.Server.Queries;

namespace MssqlMcp.Server.Tables;

/// <summary>
/// Adaptador delgado, igual que DatabasesTool: no atrapa excepciones ni contiene lógica de negocio.
/// </summary>
[McpServerToolType]
internal sealed class TablesTool(TablesService service, IOptions<McpConfiguration> configuration, TimeProvider timeProvider)
{
    private static readonly ColumnInfo[] Columns =
    [
        new ColumnInfo("schema", "nvarchar"),
        new ColumnInfo("name", "nvarchar"),
        new ColumnInfo("type", "nvarchar"),
        new ColumnInfo("estimatedRows", "bigint"),
    ];

    [McpServerTool(
        Name = "list_tables",
        Title = "Listar tablas",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(TabularOutput))]
    [Description("Lista las tablas (y opcionalmente las vistas) de una base de datos: esquema, nombre, tipo y filas estimadas. "
        + "Las filas son una estimación de los metadatos, no un conteo exacto, y no aplican a las vistas (vacío). Solo lectura.")]
    public async Task<CallToolResult> ListAsync(
        [Description("Base de datos. Si se omite, la de la cadena de conexión. Usa list_databases para ver las disponibles.")]
        string? database = null,
        [Description("Filtra por esquema (nombre exacto, por ejemplo 'dbo'). Si se omite, todos los esquemas.")]
        string? schema = null,
        [Description("Si es true, incluye también las vistas. Por defecto solo tablas.")]
        bool includeViews = false,
        [Description("Filtra por nombre con un patrón LIKE de SQL Server: % es cualquier texto y _ un carácter (por ejemplo 'Order%').")]
        string? nameLike = null,
        CancellationToken cancellationToken = default)
    {
        long start = timeProvider.GetTimestamp();

        Result<IReadOnlyList<TableDto>> tables = await service.GetAllAsync(database, schema, includeViews, nameLike, cancellationToken);
        if (tables.IsFailure)
        {
            return ToolResponse.Failure(tables.Error);
        }

        ResultSetBuilder builder = new ResultSetBuilder(
            Columns, configuration.Value.MaxResponseBytes, configuration.Value.MaxCellChars);
        foreach (TableDto table in tables.Value)
        {
            RowValues row = new RowValues(table.Schema, table.Name, table.Type, table.EstimatedRows);

            // Con el límite de bytes alcanzado, el resultado queda marcado como truncado y no se siguen leyendo filas.
            if (!builder.TryAddRow(row))
            {
                break;
            }
        }

        return ToolResponse.Table(builder.Build(), (long)timeProvider.GetElapsedTime(start).TotalMilliseconds);
    }

    [McpServerTool(
        Name = "describe_table",
        Title = "Describir tabla",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(TableDescriptionDto))]
    [Description("Describe una tabla o vista: columnas (tipo, nulabilidad, valor por defecto, identidad, columna calculada), "
        + "clave primaria, claves foráneas e índices. Solo lectura.")]
    public async Task<CallToolResult> DescribeAsync(
        [Description("Nombre exacto del esquema, por ejemplo 'dbo'. Usa list_tables para verlos.")]
        string schema,
        [Description("Nombre exacto de la tabla o vista.")]
        string table,
        [Description("Base de datos. Si se omite, la de la cadena de conexión.")]
        string? database = null,
        CancellationToken cancellationToken = default)
    {
        Result<TableDescriptionDto> description = await service.DescribeAsync(database, schema, table, cancellationToken);

        return description.IsFailure ? ToolResponse.Failure(description.Error) : ToolResponse.Description(description.Value);
    }
}
