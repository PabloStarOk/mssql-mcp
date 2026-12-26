using MssqlMcp.Application.Databases;
using MssqlMcp.Application.Definitions;
using MssqlMcp.Application.Results;
using MssqlMcp.Application.Tables;

namespace MssqlMcp.Application.Schema;

// Lectura de metadatos del servidor. Los errores de conexión y de permisos llegan como Result; cualquier otra excepción
// se propaga y la convierte el manejador central de las herramientas.
internal interface ISchemaReader
{
    Task<Result<IReadOnlyList<DatabaseDto>>> GetDatabasesAsync(CancellationToken cancellationToken = default);

    // database null = la base de datos de la cadena de conexión. schema y nameLike null = sin filtro.
    // nameLike es un patrón LIKE de SQL Server (% y _ son comodines).
    Task<Result<IReadOnlyList<TableDto>>> GetTablesAsync(
        string? database,
        string? schema,
        bool includeViews,
        string? nameLike,
        CancellationToken cancellationToken = default);

    // Una tabla o vista inexistente (o que el login no ve) es un NotFound; schema y table son nombres exactos.
    Task<Result<TableDescriptionDto>> GetTableAsync(
        string? database,
        string schema,
        string table,
        CancellationToken cancellationToken = default);

    // Texto T-SQL de una vista, procedimiento, función o trigger. Lee como mucho maxChars caracteres (la definición puede
    // ser enorme); Truncated y TotalChars dicen si hay más. Sin texto (cifrado o sin VIEW DEFINITION) es NotReadable.
    Task<Result<DefinitionDto>> GetDefinitionAsync(
        string? database,
        string schema,
        string name,
        int maxChars,
        CancellationToken cancellationToken = default);
}
