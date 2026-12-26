using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using MssqlMcp.Application.Common.Options;
using MssqlMcp.Application.Common.Results;

namespace MssqlMcp.Infrastructure.SqlServer;

internal sealed partial class StartupSqlConnectionChecker(
    ISqlConnectionFactory connectionFactory,
    IOptions<McpConfiguration> options,
    ILogger<StartupSqlConnectionChecker> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        bool requireReadOnlyLogin = options.Value.RequireReadOnlyLogin;
        if (!requireReadOnlyLogin)
        {
            LogReadOnlyCheckDisabled();
        }

        if (!options.Value.VerifyConnectionOnStartup)
        {
            LogStartupVerificationDisabled();
            return;
        }

        Result<SqlConnection> opened = await connectionFactory.OpenAsync(null, cancellationToken);

        if (opened.IsSuccess)
        {
            await using SqlConnection connection = opened.Value;
            if (requireReadOnlyLogin)
            {
                LogConnected(connection.DataSource, connection.Database);
            }
            else
            {
                LogConnectedUnchecked(connection.DataSource, connection.Database);
            }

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

    [LoggerMessage(Level = LogLevel.Warning, Message = "La comprobación de login de solo lectura está desactivada (MssqlMcp:RequireReadOnlyLogin=false): el servidor no verifica los permisos del login; la protección depende del validador de consultas y de los permisos que tenga.")]
    private partial void LogReadOnlyCheckDisabled();

    [LoggerMessage(Level = LogLevel.Information, Message = "No se verificó la conexión al arrancar (MssqlMcp:VerifyConnectionOnStartup=false): se abrirá y se comprobará al usar la primera herramienta.")]
    private partial void LogStartupVerificationDisabled();

    [LoggerMessage(Level = LogLevel.Information, Message = "Conexión verificada con {DataSource} en la base {Database} (sin comprobar los permisos del login).")]
    private partial void LogConnectedUnchecked(string dataSource, string database);

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo verificar la conexión al arrancar; las herramientas reintentarán. [{ErrorCode}] {ErrorMessage}")]
    private partial void LogUnavailable(string errorCode, string errorMessage);
}
