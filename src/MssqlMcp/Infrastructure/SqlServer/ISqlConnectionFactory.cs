using Microsoft.Data.SqlClient;

using MssqlMcp.Application.Results;

namespace MssqlMcp.Infrastructure.SqlServer;

internal interface ISqlConnectionFactory
{
    // Abre una conexión ya comprobada: base de datos validada y login sin permisos de escritura.
    // database = null usa la base de datos de la cadena de conexión. Quien la recibe debe liberarla.
    Task<Result<SqlConnection>> OpenAsync(string? database, CancellationToken cancellationToken = default);
}
