using MssqlMcp.Application.Common.Results;

namespace MssqlMcp.Application.Common.Security;

internal static class SecurityErrors
{
    /// <summary>
    /// Nombra los permisos hallados, nunca el login ni la cadena de conexión.
    /// </summary>
    public static Error LoginCanWrite(IReadOnlyList<string> findings)
    {
        string message = $"El login de la conexión puede escribir en la base de datos ({string.Join(", ", findings)}). "
            + "Este servidor solo funciona con un login de solo lectura: db_datareader y VIEW DEFINITION, sin db_owner ni sysadmin.";

        return new Error(ErrorType.Forbidden, $"{nameof(LoginGuard)}.{nameof(LoginCanWrite)}", message);
    }
}
