using MssqlMcp.Application.Databases;
using MssqlMcp.Application.Results;

namespace MssqlMcp.Application.Schema;

// Lectura de metadatos del servidor. Los errores de conexión y de permisos llegan como Result; cualquier otra excepción
// se propaga y la convierte el manejador central de las herramientas.
internal interface ISchemaReader
{
    Task<Result<IReadOnlyList<DatabaseDto>>> GetDatabasesAsync(CancellationToken cancellationToken = default);
}
