using MssqlMcp.Application.Common.Output;
using MssqlMcp.Application.Common.Results;

namespace MssqlMcp.Application.Queries;

/// <summary>
/// Ejecuta una consulta que ya pasó el validador y devuelve su resultado formateado y limitado por la configuración.
/// </summary>
/// <remarks>
/// Los errores de conexión y de permisos llegan como <see cref="Result"/>. El resto de las excepciones de SQL Server
/// se propagan y las convierte el manejador central de las herramientas.
/// </remarks>
internal interface IQueryExecutor
{
    /// <summary>
    /// Ejecuta <paramref name="sql"/> en una transacción que siempre se revierte.
    /// </summary>
    /// <param name="database">Base de datos de la consulta; <see langword="null"/> usa la de la cadena de conexión.</param>
    /// <param name="sql">Una única sentencia SELECT ya validada.</param>
    /// <param name="cancellationToken">Cancela la consulta en el servidor y libera la conexión.</param>
    /// <returns>El resultado, truncado si superó el límite de bytes, o el error de conexión o de permisos.</returns>
    /// <exception cref="OperationCanceledException">La petición se canceló.</exception>
    Task<Result<ResultSet>> ExecuteAsync(string? database, string sql, CancellationToken cancellationToken = default);
}
