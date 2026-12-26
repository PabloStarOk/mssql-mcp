using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

using MssqlMcp.Application.Common.Options;

namespace MssqlMcp.Infrastructure.Configuration;

internal sealed class McpConfigurationValidator : IValidateOptions<McpConfiguration>
{
    private const int MinResponseBytes = 1024;
    private const int MinCellChars = 16;
    private const int MinTimeoutSeconds = 1;
    private const int MaxTimeoutSeconds = 3600;

    public ValidateOptionsResult Validate(string? name, McpConfiguration options)
    {
        ArgumentNullException.ThrowIfNull(options);

        List<string> failures = [];

        ValidateConnectionString(options.ConnectionString, failures);

        if (options.MaxResponseBytes < MinResponseBytes)
        {
            failures.Add($"'{Key(nameof(options.MaxResponseBytes))}' debe ser mayor o igual a {MinResponseBytes}.");
        }

        if (options.MaxCellChars < MinCellChars)
        {
            failures.Add($"'{Key(nameof(options.MaxCellChars))}' debe ser mayor o igual a {MinCellChars}.");
        }

        if (options.TimeoutSeconds is < MinTimeoutSeconds or > MaxTimeoutSeconds)
        {
            failures.Add(
                $"'{Key(nameof(options.TimeoutSeconds))}' debe estar entre {MinTimeoutSeconds} y {MaxTimeoutSeconds}.");
        }

        if (!LogLevelParser.TryParse(options.LogLevel, out _))
        {
            failures.Add(
                $"'{Key(nameof(options.LogLevel))}' debe ser Trace, Debug, Information, Warning, Error o Critical.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static string Key(string property)
    {
        return $"{McpConfiguration.SectionName}:{property}";
    }

    /// <summary>
    /// Los mensajes nunca incluyen el valor: la cadena de conexión contiene credenciales.
    /// </summary>
    private static void ValidateConnectionString(string connectionString, List<string> failures)
    {
        string key = Key(nameof(McpConfiguration.ConnectionString));
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            failures.Add($"Falta la cadena de conexión '{key}'.");
            return;
        }

        try
        {
            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(connectionString);
            if (string.IsNullOrWhiteSpace(builder.DataSource))
            {
                failures.Add($"La cadena de conexión '{key}' no indica el servidor.");
            }
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            failures.Add($"La cadena de conexión '{key}' no es válida: revisa que tenga formato 'clave=valor;'.");
        }
    }
}
