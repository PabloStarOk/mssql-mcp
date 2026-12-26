using System.Buffers;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;

namespace MssqlMcp.Infrastructure.Logging;

// Un objeto JSON por línea. La consola lo escribe en stderr: stdout pertenece al protocolo MCP.
internal sealed class JsonLogFormatter : ConsoleFormatter
{
    public const string FormatterName = "mssql-mcp-json";
    public const string ServiceName = "mssql-mcp";

    private const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";
    private const string OriginalFormatKey = "{OriginalFormat}";

    private static readonly HashSet<string> ReservedNames = new HashSet<string>(StringComparer.Ordinal)
    {
        "timestamp",
        "level",
        "service",
        "traceId",
        "category",
        "message",
        "exception",
    };

    private static readonly JsonWriterOptions WriterOptions = new JsonWriterOptions
    {
        // Los mensajes están en español: sin escapar las tildes. La salida no es HTML.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly TimeProvider _timeProvider;

    public JsonLogFormatter(TimeProvider timeProvider)
        : base(FormatterName)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _timeProvider = timeProvider;
    }

    public override void Write<TState>(in LogEntry<TState> logEntry, IExternalScopeProvider? scopeProvider, TextWriter textWriter)
    {
        ArgumentNullException.ThrowIfNull(textWriter);

        string? message = logEntry.Formatter?.Invoke(logEntry.State, logEntry.Exception);
        if (message is null && logEntry.Exception is null)
        {
            return;
        }

        ArrayBufferWriter<byte> buffer = new ArrayBufferWriter<byte>(256);
        using (Utf8JsonWriter writer = new Utf8JsonWriter(buffer, WriterOptions))
        {
            writer.WriteStartObject();
            writer.WriteString("timestamp", _timeProvider.GetUtcNow().UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture));
            writer.WriteString("level", LevelName(logEntry.LogLevel));
            writer.WriteString("service", ServiceName);

            // Sin actividad en curso no hay traceId: se omite en lugar de inventar uno.
            if (Activity.Current is { } activity)
            {
                writer.WriteString("traceId", activity.TraceId.ToString());
            }

            writer.WriteString("category", logEntry.Category);
            writer.WriteString("message", message ?? string.Empty);

            WriteProperties(writer, logEntry.State);
            WriteException(writer, logEntry.Exception);

            writer.WriteEndObject();
        }

        textWriter.WriteLine(Encoding.UTF8.GetString(buffer.WrittenSpan));
    }

    private static string LevelName(LogLevel level)
    {
        return level switch
        {
            LogLevel.Trace => "trace",
            LogLevel.Debug => "debug",
            LogLevel.Information => "information",
            LogLevel.Warning => "warning",
            LogLevel.Error => "error",
            LogLevel.Critical => "critical",
            _ => "none",
        };
    }

    private static void WriteProperties<TState>(Utf8JsonWriter writer, TState state)
    {
        if (state is not IReadOnlyList<KeyValuePair<string, object?>> properties)
        {
            return;
        }

        foreach (KeyValuePair<string, object?> property in properties)
        {
            if (property.Key == OriginalFormatKey)
            {
                continue;
            }

            writer.WritePropertyName(PropertyName(property.Key));
            WriteValue(writer, property.Value);
        }
    }

    private static string PropertyName(string key)
    {
        // Las plantillas usan PascalCase ({ElapsedMs}); el JSON, camelCase.
        string name = key.Length > 0 ? char.ToLowerInvariant(key[0]) + key[1..] : key;

        // Una propiedad no puede pisar un campo fijo del registro.
        return ReservedNames.Contains(name) ? "_" + name : name;
    }

    private static void WriteValue(Utf8JsonWriter writer, object? value)
    {
        switch (value)
        {
            case null:
                writer.WriteNullValue();
                break;
            case string text:
                writer.WriteStringValue(text);
                break;
            case bool flag:
                writer.WriteBooleanValue(flag);
                break;
            case int number:
                writer.WriteNumberValue(number);
                break;
            case long number:
                writer.WriteNumberValue(number);
                break;
            case double number when double.IsFinite(number):
                writer.WriteNumberValue(number);
                break;
            default:
                writer.WriteStringValue(Convert.ToString(value, CultureInfo.InvariantCulture));
                break;
        }
    }

    // Solo tipo y mensaje: la traza de pila no se registra.
    private static void WriteException(Utf8JsonWriter writer, Exception? exception)
    {
        if (exception is null)
        {
            return;
        }

        writer.WriteStartObject("exception");
        writer.WriteString("type", exception.GetType().FullName);
        writer.WriteString("message", exception.Message);
        writer.WriteEndObject();
    }
}
