using Microsoft.Extensions.Logging;

namespace MssqlMcp.Application.Common.Options;

internal static class LogLevelParser
{
    public static bool TryParse(string? value, out LogLevel level)
    {
        level = LogLevel.Information;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        // Enum.TryParse no sirve aquí: acepta números y listas ("Debug,Error" se interpreta como una suma de valores).
        string name = value.Trim();
        foreach (LogLevel candidate in Enum.GetValues<LogLevel>())
        {
            // Apagar el log por completo (None) no está permitido: es el único canal de diagnóstico.
            if (candidate != LogLevel.None && string.Equals(candidate.ToString(), name, StringComparison.OrdinalIgnoreCase))
            {
                level = candidate;
                return true;
            }
        }

        return false;
    }
}
