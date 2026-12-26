using Microsoft.Data.SqlClient;

using MssqlMcp.Application.Common.Results;
using MssqlMcp.Infrastructure.Queries;

namespace MssqlMcp.Infrastructure.SqlServer;

internal interface ISqlConnectionFactory
{
    /// <summary>
    /// Abre una conexión ya comprobada: base de datos validada y login sin permisos de escritura.
    /// database = null usa la base de datos de la cadena de conexión. Quien la recibe debe liberarla.
    /// </summary>
    Task<Result<SqlConnection>> OpenAsync(string? database, CancellationToken cancellationToken = default);
}
