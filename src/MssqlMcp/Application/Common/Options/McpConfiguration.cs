using System.Text;

namespace MssqlMcp.Application.Common.Options;

/// <summary>
/// Las propiedades usan set, no init: el binder de configuración ignora en silencio las init-only.
/// </summary>
internal sealed record McpConfiguration
{
    public const string SectionName = "MssqlMcp";

    public string ConnectionString { get; set; } = string.Empty;

    public int MaxResponseBytes { get; set; } = ushort.MaxValue;

    public int MaxCellChars { get; set; } = 4000;

    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Es texto, no el enum: el binder convertiría "Debug,Error" o "3" en silencio a un nivel cualquiera.
    /// </summary>
    public string LogLevel { get; set; } = "Information";

    /// <summary>
    /// Con false no se consulta ni se exige que el login sea de solo lectura; el servidor lo avisa en el log al arrancar.
    /// </summary>
    public bool RequireReadOnlyLogin { get; set; } = true;

    /// <summary>
    /// Con false el arranque no abre ninguna conexión: la primera llamada a una herramienta la abre y comprueba entonces el login.
    /// </summary>
    public bool VerifyConnectionOnStartup { get; set; } = true;

    /// <summary>
    /// El PrintMembers generado imprimiría la cadena de conexión (con la contraseña) en logs y mensajes.
    /// </summary>
    private bool PrintMembers(StringBuilder builder)
    {
        builder
            .Append("ConnectionString = ***, ")
            .Append("MaxResponseBytes = ").Append(MaxResponseBytes).Append(", ")
            .Append("MaxCellChars = ").Append(MaxCellChars).Append(", ")
            .Append("TimeoutSeconds = ").Append(TimeoutSeconds).Append(", ")
            .Append("LogLevel = ").Append(LogLevel).Append(", ")
            .Append("RequireReadOnlyLogin = ").Append(RequireReadOnlyLogin).Append(", ")
            .Append("VerifyConnectionOnStartup = ").Append(VerifyConnectionOnStartup);
        return true;
    }
}
