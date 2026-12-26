using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Common.Schema;

namespace MssqlMcp.Application.Databases;

internal sealed class DatabasesService(ISchemaReader schemaReader)
{
    public Task<Result<IReadOnlyList<DatabaseDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return schemaReader.GetDatabasesAsync(cancellationToken);
    }
}
