using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

using MssqlMcp.Application.Databases;
using MssqlMcp.Application.Options;
using MssqlMcp.Application.Results;
using MssqlMcp.Application.Schema;

namespace MssqlMcp.Infrastructure.SqlServer;

// Consultas fijas sobre sys.*: ningún texto del usuario se concatena en ellas.
internal sealed class SchemaReader(ISqlConnectionFactory connectionFactory, IOptions<McpConfiguration> options) : ISchemaReader
{
    private const string DatabasesSql = "SELECT name, state_desc, collation_name FROM sys.databases ORDER BY name";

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
}
