namespace MssqlMcp.Application.Schema;

// Reglas comunes de los nombres que llegan como parámetro (esquema, tabla, objeto).
internal static class Identifiers
{
    // Límite de un identificador de SQL Server (sysname).
    public const int MaxLength = 128;

    // Un texto vacío o en blanco significa "no indicado".
    public static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public static bool IsValid(string? value, int maxLength)
    {
        return value is null || (value.Length <= maxLength && !value.Contains('\0', StringComparison.Ordinal));
    }
}
