using MssqlMcp.Application.Common.Results;

namespace MssqlMcp.Application.Databases;

internal static class DatabaseErrors
{
    public static Error InvalidName()
    {
        return new Error(
            ErrorType.Validation,
            $"{nameof(DatabaseErrors)}.{nameof(InvalidName)}",
            "El nombre de la base de datos no es válido.");
    }

    /// <summary>
    /// El mismo mensaje si no existe o si el login no tiene acceso: no se revela cuál de las dos.
    /// </summary>
    public static Error NotFound(string name)
    {
        return new Error(
            ErrorType.NotFound,
            $"{nameof(DatabaseErrors)}.{nameof(NotFound)}",
            $"La base de datos '{name}' no existe o el login no tiene acceso a ella.");
    }

    /// <summary>
    /// Sin el texto de SQL Server: puede incluir nombres de servidor o de usuario.
    /// </summary>
    public static Error Unavailable(int number)
    {
        return new Error(
            ErrorType.Unavailable,
            $"{nameof(DatabaseErrors)}.{nameof(Unavailable)}",
            $"No se pudo conectar con SQL Server (error {number}). Revisa que el servidor sea accesible y que el login sea válido.");
    }

    public static Error Timeout()
    {
        return new Error(
            ErrorType.Timeout,
            $"{nameof(DatabaseErrors)}.{nameof(Timeout)}",
            "La operación superó el tiempo de espera de SQL Server.");
    }

    public static Error PermissionDenied(int number, string message)
    {
        return new Error(
            ErrorType.Forbidden,
            $"{nameof(DatabaseErrors)}.{nameof(PermissionDenied)}",
            $"SQL Server denegó el permiso (error {number}): {message}");
    }

    public static Error QueryFailed(int number, string message)
    {
        return new Error(
            ErrorType.Validation,
            $"{nameof(DatabaseErrors)}.{nameof(QueryFailed)}",
            $"SQL Server rechazó la consulta (error {number}): {message}");
    }
}
