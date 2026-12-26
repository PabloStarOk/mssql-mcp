namespace MssqlMcp.Application.Common.Schema;

/// <summary>
/// Reglas comunes de los nombres que llegan como parámetro (esquema, tabla, objeto).
/// </summary>
internal static class Identifiers
{
    /// <summary>
    /// Límite de un identificador de SQL Server (sysname).
    /// </summary>
    public const int MaxLength = 128;

    /// <summary>
    /// Un texto vacío o en blanco significa "no indicado".
    /// </summary>
    public static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public static bool IsValid(string? value, int maxLength)
    {
        return value is null || (value.Length <= maxLength && !value.Contains('\0', StringComparison.Ordinal));
    }
}
