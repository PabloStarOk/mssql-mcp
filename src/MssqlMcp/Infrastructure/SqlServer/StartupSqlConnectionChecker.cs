using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using MssqlMcp.Application.Common.Results;
using MssqlMcp.Infrastructure.Queries;

namespace MssqlMcp.Infrastructure.SqlServer;

internal sealed partial class StartupSqlConnectionChecker(
    ISqlConnectionFactory connectionFactory,
    ILogger<StartupSqlConnectionChecker> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        Result<SqlConnection> opened = await connectionFactory.OpenAsync(null, cancellationToken);

        if (opened.IsSuccess)
        {
            await using SqlConnection connection = opened.Value;
            LogConnected(connection.DataSource, connection.Database);
            return;
        }

        if (opened.Error.Type == ErrorType.Forbidden)
        {
            throw new InvalidOperationException(opened.Error.Message);
        }

        LogUnavailable(opened.Error.Code, opened.Error.Message);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Conexión verificada con {DataSource}: login de solo lectura en la base {Database}.")]
    private partial void LogConnected(string dataSource, string database);

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo verificar la conexión al arrancar; las herramientas reintentarán. [{ErrorCode}] {ErrorMessage}")]
    private partial void LogUnavailable(string errorCode, string errorMessage);
}
