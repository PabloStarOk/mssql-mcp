using Microsoft.Data.SqlClient;

using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Databases;
using MssqlMcp.Infrastructure.Queries;

namespace MssqlMcp.Infrastructure.SqlServer;

/// <summary>
/// Reduce un error de SQL Server a número y mensaje. Los errores de conexión no llevan el texto original.
/// </summary>
internal static class SqlErrorMapper
{
    private const int MaxMessageLength = 300;

    private const int TimeoutNumber = -2;

    /// <summary>
    /// Red, servidor ausente, tiempo de conexión agotado, inicio de sesión fallido, base inaccesible para el login.
    /// </summary>
    private static readonly HashSet<int> ConnectionNumbers =
    [
        -1, 2, 20, 40, 53, 64, 233, 258, 926, 4060, 4064, 10053, 10054, 10060, 10061, 11001, 17142, 18452, 18456, 40501, 40613,
    ];

    /// <summary>
    /// Permiso denegado sobre un objeto, columna, base de datos o la propia consulta.
    /// </summary>
    private static readonly HashSet<int> PermissionNumbers = [229, 230, 262, 297, 300, 916];

    public static Error Map(SqlException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return Map(exception.Number, exception.Message);
    }

    public static Error Map(int number, string message)
    {
        if (number == TimeoutNumber)
        {
            return DatabaseErrors.Timeout();
        }

        if (ConnectionNumbers.Contains(number))
        {
            return DatabaseErrors.Unavailable(number);
        }

        string text = Shorten(message);
        return PermissionNumbers.Contains(number)
            ? DatabaseErrors.PermissionDenied(number, text)
            : DatabaseErrors.QueryFailed(number, text);
    }

    /// <summary>
    /// Una sola línea y con tope: el texto de SQL Server puede ser largo y repetir fragmentos de la consulta.
    /// </summary>
    private static string Shorten(string? message)
    {
        string firstLine = (message ?? string.Empty).Split('\n', 2)[0].Trim();
        return firstLine.Length <= MaxMessageLength ? firstLine : firstLine[..MaxMessageLength] + "…";
    }
}
