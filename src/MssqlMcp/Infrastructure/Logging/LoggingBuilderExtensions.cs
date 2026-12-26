using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;

using MssqlMcp.Application.Common.Options;

namespace MssqlMcp.Infrastructure.Logging;

internal static class LoggingBuilderExtensions
{
    public static ILoggingBuilder AddJsonLogging(this ILoggingBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ClearProviders();
        builder.Services.TryAddSingleton(TimeProvider.System);

        builder.AddConsole(static options =>
        {
            options.FormatterName = JsonLogFormatter.FormatterName;

            // Stdout es el canal del protocolo MCP: los logs van siempre a stderr.
            options.LogToStandardErrorThreshold = LogLevel.Trace;
        });

        // AddConsoleFormatter enlaza sus opciones por reflexión (no es seguro con AOT): el proveedor de consola
        // solo necesita encontrar el ConsoleFormatter registrado.
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<ConsoleFormatter, JsonLogFormatter>());

        builder.Services.AddOptions<LoggerFilterOptions>().Configure<IConfiguration>(ApplyConfiguredLevel);

        return builder;
    }

    private static void ApplyConfiguredLevel(LoggerFilterOptions filter, IConfiguration configuration)
    {
        // Sin valor configurado manda el predeterminado de McpConfiguration, no la sección "Logging" del host.
        string value = configuration[$"{McpConfiguration.SectionName}:{nameof(McpConfiguration.LogLevel)}"]
            ?? new McpConfiguration().LogLevel;

        // Un valor inválido se ignora aquí: el validador de la configuración impide que el servidor arranque.
        if (LogLevelParser.TryParse(value, out LogLevel level))
        {
            // Las reglas por categoría (sección "Logging") ganarían al nivel mínimo: la única fuente es MssqlMcp:LogLevel.
            filter.Rules.Clear();
            filter.MinLevel = level;
        }
    }
}
