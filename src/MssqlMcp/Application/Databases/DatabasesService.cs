using MssqlMcp.Application.Results;
using MssqlMcp.Application.Schema;

namespace MssqlMcp.Application.Databases;

internal sealed class DatabasesService(ISchemaReader schemaReader)
{
    public Task<Result<IReadOnlyList<DatabaseDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return schemaReader.GetDatabasesAsync(cancellationToken);
    }
}
