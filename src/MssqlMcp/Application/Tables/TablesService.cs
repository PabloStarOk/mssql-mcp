using MssqlMcp.Application.Results;
using MssqlMcp.Application.Schema;

namespace MssqlMcp.Application.Tables;

internal sealed class TablesService(ISchemaReader schemaReader)
{
    // Límite de un identificador de SQL Server (sysname). Un patrón LIKE puede ser más largo.
    public const int MaxSchemaLength = 128;
    public const int MaxNameLikeLength = 256;

    public async Task<Result<IReadOnlyList<TableDto>>> GetAllAsync(
        string? database,
        string? schema,
        bool includeViews,
        string? nameLike,
        CancellationToken cancellationToken = default)
    {
        // Un texto vacío o en blanco significa "sin filtro".
        string? schemaFilter = NormalizeFilter(schema);
        string? nameLikeFilter = NormalizeFilter(nameLike);

        if (!IsValid(schemaFilter, MaxSchemaLength))
        {
            return TableErrors.InvalidFilter("schema", MaxSchemaLength);
        }

        if (!IsValid(nameLikeFilter, MaxNameLikeLength))
        {
            return TableErrors.InvalidFilter("nameLike", MaxNameLikeLength);
        }

        // El nombre de la base de datos lo valida la fábrica de conexiones contra sys.databases.
        return await schemaReader.GetTablesAsync(database, schemaFilter, includeViews, nameLikeFilter, cancellationToken);
    }

    private static string? NormalizeFilter(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static bool IsValid(string? value, int maxLength)
    {
        return value is null || (value.Length <= maxLength && !value.Contains('\0', StringComparison.Ordinal));
    }
}
