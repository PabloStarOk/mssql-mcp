using Microsoft.Data.SqlClient;

using MssqlMcp.Application.Common.Security;
using MssqlMcp.Infrastructure.Queries;

namespace MssqlMcp.Infrastructure.SqlServer;

/// <summary>
/// Lee los permisos efectivos del login en la base de datos de la conexión (verificada en el spike:
/// spike_reader no devuelve ninguno, sa devuelve nueve). Es una red de seguridad, no un sustituto de un login correcto:
/// los permisos concedidos sobre un objeto concreto (GRANT INSERT ON sales.Orders) no aparecen en el nivel de base de datos.
/// </summary>
internal static class LoginPermissionProbe
{
    private const string Sql = """
        SELECT
            ISNULL(CAST(IS_SRVROLEMEMBER('sysadmin') AS int), 0) AS IsSysAdmin,
            ISNULL(CAST(IS_MEMBER('db_owner') AS int), 0) AS IsDbOwner;

        SELECT permission_name
        FROM fn_my_permissions(NULL, 'DATABASE')
        WHERE permission_name IN (
            'INSERT', 'UPDATE', 'DELETE', 'ALTER', 'CONTROL', 'EXECUTE',
            'CREATE TABLE', 'ALTER ANY SCHEMA', 'TAKE OWNERSHIP');
        """;

    public static async Task<LoginPermissions> ReadAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);

        await using SqlCommand command = new SqlCommand(Sql, connection);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        bool isSysAdmin = false;
        bool isDbOwner = false;
        if (await reader.ReadAsync(cancellationToken))
        {
            isSysAdmin = reader.GetInt32(0) == 1;
            isDbOwner = reader.GetInt32(1) == 1;
        }

        List<string> permissions = [];
        if (await reader.NextResultAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                permissions.Add(reader.GetString(0));
            }
        }

        return new LoginPermissions(isSysAdmin, isDbOwner, permissions);
    }
}
