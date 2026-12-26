using System.Text;

namespace MssqlMcp.Application.Options;

// Las propiedades usan set, no init: el binder de configuración ignora en silencio las init-only.
internal sealed record McpConfiguration
{
    public const string SectionName = "MssqlMcp";

    public string ConnectionString { get; set; } = string.Empty;

    public int MaxResponseBytes { get; set; } = ushort.MaxValue;

    public int MaxCellChars { get; set; } = 4000;

    public int TimeoutSeconds { get; set; } = 30;

    // Es texto, no el enum: el binder convertiría "Debug,Error" o "3" en silencio a un nivel cualquiera.
    public string LogLevel { get; set; } = "Information";

    // El PrintMembers generado imprimiría la cadena de conexión (con la contraseña) en logs y mensajes.
    private bool PrintMembers(StringBuilder builder)
    {
        builder
            .Append("ConnectionString = ***, ")
            .Append("MaxResponseBytes = ").Append(MaxResponseBytes).Append(", ")
            .Append("MaxCellChars = ").Append(MaxCellChars).Append(", ")
            .Append("TimeoutSeconds = ").Append(TimeoutSeconds).Append(", ")
            .Append("LogLevel = ").Append(LogLevel);
        return true;
    }
}
