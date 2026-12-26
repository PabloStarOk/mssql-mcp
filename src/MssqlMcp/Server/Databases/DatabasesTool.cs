using System.ComponentModel;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

using MssqlMcp.Application.Common.Options;
using MssqlMcp.Application.Common.Output;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Databases;
using MssqlMcp.Server.Common.Responses;
using MssqlMcp.Server.Definitions;
using MssqlMcp.Server.Queries;
using MssqlMcp.Server.Tables;

namespace MssqlMcp.Server.Databases;

/// <summary>
/// Adaptador delgado: llama a un servicio de Application y convierte su Result en una respuesta MCP.
/// No atrapa excepciones (lo hace ToolExceptionHandler) y no contiene lógica de negocio.
/// </summary>
[McpServerToolType]
internal sealed class DatabasesTool(DatabasesService service, IOptions<McpConfiguration> configuration, TimeProvider timeProvider)
{
    private static readonly ColumnInfo[] Columns =
    [
        new ColumnInfo("name", "nvarchar"),
        new ColumnInfo("state", "nvarchar"),
        new ColumnInfo("collation", "nvarchar"),
    ];

    [McpServerTool(
        Name = "list_databases",
        Title = "Listar bases de datos",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(TabularOutput))]
    [Description("Lista las bases de datos del servidor SQL Server que el login puede ver: nombre, estado y collation. Solo lectura.")]
    public async Task<CallToolResult> ListAsync(CancellationToken cancellationToken)
    {
        long start = timeProvider.GetTimestamp();

        Result<IReadOnlyList<DatabaseDto>> databases = await service.GetAllAsync(cancellationToken);
        if (databases.IsFailure)
        {
            return ToolResponse.Failure(databases.Error);
        }

        ResultSetBuilder builder = new ResultSetBuilder(
            Columns, configuration.Value.MaxResponseBytes, configuration.Value.MaxCellChars);
        foreach (DatabaseDto database in databases.Value)
        {
            RowValues row = new RowValues(database.Name, database.State, database.Collation);

            // Con el límite de bytes alcanzado, el resultado queda marcado como truncado y no se siguen leyendo filas.
            if (!builder.TryAddRow(row))
            {
                break;
            }
        }

        return ToolResponse.Table(builder.Build(), (long)timeProvider.GetElapsedTime(start).TotalMilliseconds);
    }
}
