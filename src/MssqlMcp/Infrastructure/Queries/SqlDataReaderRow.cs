using Microsoft.Data.SqlClient;

using MssqlMcp.Application.Common.Output;
using MssqlMcp.Infrastructure.SqlServer;

namespace MssqlMcp.Infrastructure.Queries;

/// <summary>
/// La fila actual de un SqlDataReader vista como IColumnValueSource. Un NULL de SQL Server es null.
/// </summary>
internal sealed class SqlDataReaderRow(SqlDataReader reader, IReadOnlyList<Func<SqlDataReader, int, object?>> readers)
    : IColumnValueSource
{
    public object? GetValue(int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : readers[ordinal](reader, ordinal);
    }
}
