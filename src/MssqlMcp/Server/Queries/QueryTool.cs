using System.ComponentModel;

using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

using MssqlMcp.Application.Common.Output;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Queries;
using MssqlMcp.Server.Common.Responses;
using MssqlMcp.Server.Databases;
using MssqlMcp.Server.Definitions;
using MssqlMcp.Server.Tables;

namespace MssqlMcp.Server.Queries;

/// <summary>
/// Adaptador delgado, igual que las demás herramientas: no atrapa excepciones ni contiene lógica de negocio.
/// La validación de solo lectura y la ejecución están en QueriesService.
/// </summary>
[McpServerToolType]
internal sealed class QueryTool(QueriesService service, TimeProvider timeProvider)
{
    [McpServerTool(
        Name = "run_query",
        Title = "Ejecutar consulta",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(TabularOutput))]
    [Description("Ejecuta una consulta SELECT de solo lectura (una sola sentencia; se permiten CTE) y devuelve las filas como CSV. "
        + "No hay límite de filas: limítalas tú con TOP, porque si el resultado supera el límite de tamaño de la respuesta "
        + "se corta y se marca truncated: true. Se rechaza todo lo que no sea un SELECT (INSERT, UPDATE, DELETE, EXEC, "
        + "SELECT ... INTO, varias sentencias, OPENROWSET, procedimientos sp_ o xp_). Los valores bigint, decimal y de fecha "
        + "se devuelven como texto para no perder precisión. Usa describe_table para conocer las columnas antes de consultar.")]
    public async Task<CallToolResult> RunAsync(
        [Description("Una única sentencia SELECT de T-SQL. Ejemplo: SELECT TOP 10 * FROM sales.Orders ORDER BY OrderId DESC")]
        string sql,
        [Description("Base de datos. Si se omite, la de la cadena de conexión.")]
        string? database = null,
        CancellationToken cancellationToken = default)
    {
        long start = timeProvider.GetTimestamp();

        Result<ResultSet> result = await service.ExecuteAsync(database, sql, cancellationToken);
        if (result.IsFailure)
        {
            return ToolResponse.Failure(result.Error);
        }

        return ToolResponse.Table(result.Value, (long)timeProvider.GetElapsedTime(start).TotalMilliseconds);
    }
}
