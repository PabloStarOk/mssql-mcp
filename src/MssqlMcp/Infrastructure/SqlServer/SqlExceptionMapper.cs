using Microsoft.Data.SqlClient;

using MssqlMcp.Application.Common.Results;
using MssqlMcp.Infrastructure.Queries;

namespace MssqlMcp.Infrastructure.SqlServer;

internal sealed class SqlExceptionMapper : IExceptionMapper
{
    public bool TryMap(Exception exception, out Error error)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is SqlException sqlException)
        {
            error = SqlErrorMapper.Map(sqlException);
            return true;
        }

        error = null!;
        return false;
    }
}
