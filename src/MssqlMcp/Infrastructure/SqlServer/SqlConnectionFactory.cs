using System.Collections.Concurrent;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

using MssqlMcp.Application.Common.Options;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Common.Security;
using MssqlMcp.Application.Databases;

namespace MssqlMcp.Infrastructure.SqlServer;

internal sealed class SqlConnectionFactory(IOptions<McpConfiguration> options) : ISqlConnectionFactory
{
    private const int MaxDatabaseNameLength = 128;

    private const string ResolveDatabaseSql =
        "SELECT name FROM sys.databases WHERE name = @name AND state = 0 AND HAS_DBACCESS(name) = 1";

    /// <summary>
    /// Bases de datos cuyo login ya se comprobó. Solo se guardan los aciertos: un fallo se vuelve a sondear en cada intento.
    /// </summary>
    private readonly ConcurrentDictionary<string, bool> _approvedDatabases = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);

    public async Task<Result<SqlConnection>> OpenAsync(string? database, CancellationToken cancellationToken = default)
    {
        SqlConnection connection = new SqlConnection(options.Value.ConnectionString);
        bool handedOver = false;

        try
        {
            await connection.OpenAsync(cancellationToken);

            Result selected = await SelectDatabaseAsync(connection, database, cancellationToken);
            if (selected.IsFailure)
            {
                return selected.Error;
            }

            Result approved = await ApproveLoginAsync(connection, cancellationToken);
            if (approved.IsFailure)
            {
                return approved.Error;
            }

            handedOver = true;
            return connection;
        }
        catch (SqlException exception)
        {
            return SqlErrorMapper.Map(exception);
        }
        finally
        {
            // Cualquier salida que no entregue la conexión (fallo, excepción, cancelación) la libera.
            if (!handedOver)
            {
                await connection.DisposeAsync();
            }
        }
    }

    private static async Task<Result> SelectDatabaseAsync(SqlConnection connection, string? database, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(database))
        {
            return Result.Success;
        }

        if (database.Length > MaxDatabaseNameLength || database.Contains('\0', StringComparison.Ordinal))
        {
            return DatabaseErrors.InvalidName();
        }

        if (string.Equals(database, connection.Database, StringComparison.Ordinal))
        {
            return Result.Success;
        }

        // El nombre solo viaja como parámetro; ChangeDatabase lo entrecomilla por su cuenta.
        await using SqlCommand command = new SqlCommand(ResolveDatabaseSql, connection);
        command.Parameters.Add(new SqlParameter("@name", System.Data.SqlDbType.NVarChar, MaxDatabaseNameLength) { Value = database });

        string? actualName = (string?)await command.ExecuteScalarAsync(cancellationToken);
        if (actualName is null)
        {
            return DatabaseErrors.NotFound(database);
        }

        await connection.ChangeDatabaseAsync(actualName, cancellationToken);
        return Result.Success;
    }

    private async Task<Result> ApproveLoginAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        if (!options.Value.RequireReadOnlyLogin || _approvedDatabases.ContainsKey(connection.Database))
        {
            return Result.Success;
        }

        LoginPermissions permissions = await LoginPermissionProbe.ReadAsync(connection, cancellationToken);
        Result decision = LoginGuard.Evaluate(permissions);
        if (decision.IsSuccess)
        {
            _approvedDatabases[connection.Database] = true;
        }

        return decision;
    }
}
