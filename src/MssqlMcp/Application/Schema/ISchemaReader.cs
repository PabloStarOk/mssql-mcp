using MssqlMcp.Application.Databases;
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
}
