using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Common.Schema;

namespace MssqlMcp.Application.Tables;

internal sealed class TablesService(ISchemaReader schemaReader)
{
    /// <summary>
    /// Límite de un identificador de SQL Server (sysname). Un patrón LIKE puede ser más largo.
    /// </summary>
    public const int MaxSchemaLength = Identifiers.MaxLength;
    public const int MaxNameLikeLength = 256;

    public async Task<Result<IReadOnlyList<TableDto>>> GetAllAsync(
        string? database,
        string? schema,
        bool includeViews,
        string? nameLike,
        CancellationToken cancellationToken = default)
    {
        // Un texto vacío o en blanco significa "sin filtro".
        string? schemaFilter = Identifiers.Normalize(schema);
        string? nameLikeFilter = Identifiers.Normalize(nameLike);

        if (!Identifiers.IsValid(schemaFilter, MaxSchemaLength))
        {
            return TableErrors.InvalidFilter("schema", MaxSchemaLength);
        }

        if (!Identifiers.IsValid(nameLikeFilter, MaxNameLikeLength))
        {
            return TableErrors.InvalidFilter("nameLike", MaxNameLikeLength);
        }

        // El nombre de la base de datos lo valida la fábrica de conexiones contra sys.databases.
        return await schemaReader.GetTablesAsync(database, schemaFilter, includeViews, nameLikeFilter, cancellationToken);
    }

    public async Task<Result<TableDescriptionDto>> DescribeAsync(
        string? database,
        string? schema,
        string? table,
        CancellationToken cancellationToken = default)
    {
        string? schemaName = Identifiers.Normalize(schema);
        string? tableName = Identifiers.Normalize(table);

        if (schemaName is null)
        {
            return TableErrors.Required("schema");
        }

        if (tableName is null)
        {
            return TableErrors.Required("table");
        }

        if (!Identifiers.IsValid(schemaName, MaxSchemaLength))
        {
            return TableErrors.InvalidFilter("schema", MaxSchemaLength);
        }

        if (!Identifiers.IsValid(tableName, MaxSchemaLength))
        {
            return TableErrors.InvalidFilter("table", MaxSchemaLength);
        }

        return await schemaReader.GetTableAsync(database, schemaName, tableName, cancellationToken);
    }
}
