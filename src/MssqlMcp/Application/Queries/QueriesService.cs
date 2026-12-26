using Microsoft.Extensions.Logging;

using MssqlMcp.Application.Logging;
using MssqlMcp.Application.Output;
using MssqlMcp.Application.Results;
using MssqlMcp.Application.Validation;

namespace MssqlMcp.Application.Queries;

// El camino de run_query: validar -> ejecutar (el guard del login lo aplica la fábrica de conexiones) -> resultado formateado.
// Una consulta rechazada nunca llega al ejecutor, y por tanto nunca a SQL Server.
internal sealed partial class QueriesService(ISqlValidator validator, IQueryExecutor executor, ILogger<QueriesService> logger)
{
    public async Task<Result<ResultSet>> ExecuteAsync(string? database, string? sql, CancellationToken cancellationToken = default)
    {
        Result validation = validator.Validate(sql);
        if (validation.IsFailure)
        {
            // Sin el texto SQL: los literales pueden ser datos sensibles. Solo longitud y huella para poder correlacionar.
            SqlStatementDescription rejected = SqlStatementDescription.Describe(sql ?? string.Empty);
            LogRejected(rejected.Length, rejected.Sha256Prefix, validation.Error.Code);
            return validation.Error;
        }

        SqlStatementDescription description = SqlStatementDescription.Describe(sql!);
        LogExecuting(description.Length, description.Sha256Prefix);

        return await executor.ExecuteAsync(database, sql!, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Ejecutando consulta de {Length} caracteres (huella {Hash}).")]
    private partial void LogExecuting(int length, string hash);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Consulta de {Length} caracteres (huella {Hash}) rechazada por el validador: {ErrorCode}.")]
    private partial void LogRejected(int length, string hash, string errorCode);
}
