using System.Diagnostics;
using System.Text.Json;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using MssqlMcp.Infrastructure.Logging;

namespace MssqlMcp.Tests.Unit.Infrastructure.Logging;

public class JsonLogFormatterTests
{
    private static readonly DateTimeOffset Now = new DateTimeOffset(2026, 12, 26, 10, 30, 15, 123, TimeSpan.Zero);

    private readonly JsonLogFormatter _formatter = new JsonLogFormatter(new FixedTimeProvider(Now));

    [Fact]
    public void Write_SimpleMessage_WritesTheFixedFields()
    {
        // Act
        JsonElement entry = Write(LogLevel.Information, "arrancando", null, null);

        // Assert
        Assert.Equal("2026-12-26T10:30:15.123Z", entry.GetProperty("timestamp").GetString());
        Assert.Equal("information", entry.GetProperty("level").GetString());
        Assert.Equal("mssql-mcp", entry.GetProperty("service").GetString());
        Assert.Equal("Test.Category", entry.GetProperty("category").GetString());
        Assert.Equal("arrancando", entry.GetProperty("message").GetString());
    }

    [Fact]
    public void Write_OffsetTimeProvider_StillWritesUtc()
    {
        // Arrange
        DateTimeOffset local = new DateTimeOffset(2026, 12, 26, 5, 0, 0, TimeSpan.FromHours(-5));
        JsonLogFormatter formatter = new JsonLogFormatter(new FixedTimeProvider(local));

        // Act
        JsonElement entry = Write(formatter, LogLevel.Information, "x", null, null);

        // Assert
        Assert.Equal("2026-12-26T10:00:00.000Z", entry.GetProperty("timestamp").GetString());
    }

    [Theory]
    [InlineData(LogLevel.Trace, "trace")]
    [InlineData(LogLevel.Debug, "debug")]
    [InlineData(LogLevel.Information, "information")]
    [InlineData(LogLevel.Warning, "warning")]
    [InlineData(LogLevel.Error, "error")]
    [InlineData(LogLevel.Critical, "critical")]
    public void Write_EachLevel_WritesItsLowercaseName(LogLevel level, string expected)
    {
        // Act
        JsonElement entry = Write(level, "x", null, null);

        // Assert
        Assert.Equal(expected, entry.GetProperty("level").GetString());
    }

    [Fact]
    public void Write_Output_IsExactlyOneLine()
    {
        // Act
        string output = WriteRaw(LogLevel.Information, "línea 1\nlínea 2\r\n\"entre comillas\"", null, null);

        // Assert
        string line = Assert.Single(output.Split('\n', StringSplitOptions.RemoveEmptyEntries));
        Assert.DoesNotContain('\r', line.TrimEnd('\r'));
        JsonElement entry = JsonElement.Parse(line);
        Assert.Equal("línea 1\nlínea 2\r\n\"entre comillas\"", entry.GetProperty("message").GetString());
    }

    [Fact]
    public void Write_AccentedText_IsNotEscaped()
    {
        // Act
        string output = WriteRaw(LogLevel.Error, "Conexión rechazada", null, null);

        // Assert
        Assert.Contains("Conexión rechazada", output);
    }

    [Fact]
    public void Write_StructuredState_WritesCamelCasePropertiesWithTypedValues()
    {
        // Arrange
        List<KeyValuePair<string, object?>> state =
        [
            new KeyValuePair<string, object?>("Tool", "run_query"),
            new KeyValuePair<string, object?>("ElapsedMs", 12L),
            new KeyValuePair<string, object?>("RowCount", 500),
            new KeyValuePair<string, object?>("Truncated", true),
            new KeyValuePair<string, object?>("ErrorCode", null),
            new KeyValuePair<string, object?>("Ratio", 0.5d),
            new KeyValuePair<string, object?>("{OriginalFormat}", "Consulta {Tool}"),
        ];

        // Act
        JsonElement entry = Write(LogLevel.Information, "Consulta run_query", state, null);

        // Assert
        Assert.Equal("run_query", entry.GetProperty("tool").GetString());
        Assert.Equal(12, entry.GetProperty("elapsedMs").GetInt64());
        Assert.Equal(500, entry.GetProperty("rowCount").GetInt32());
        Assert.True(entry.GetProperty("truncated").GetBoolean());
        Assert.Equal(JsonValueKind.Null, entry.GetProperty("errorCode").ValueKind);
        Assert.Equal(0.5, entry.GetProperty("ratio").GetDouble());
        Assert.False(entry.TryGetProperty("{OriginalFormat}", out _));
        Assert.False(entry.TryGetProperty("originalFormat", out _));
    }

    [Fact]
    public void Write_NonFiniteDouble_WritesItAsText()
    {
        // Arrange
        List<KeyValuePair<string, object?>> state = [new KeyValuePair<string, object?>("Ratio", double.NaN)];

        // Act
        JsonElement entry = Write(LogLevel.Information, "x", state, null);

        // Assert
        Assert.Equal(JsonValueKind.String, entry.GetProperty("ratio").ValueKind);
    }

    [Fact]
    public void Write_PropertyNamedLikeAFixedField_DoesNotOverwriteIt()
    {
        // Arrange
        List<KeyValuePair<string, object?>> state = [new KeyValuePair<string, object?>("Level", "hack"), new KeyValuePair<string, object?>("Message", "hack")];

        // Act
        JsonElement entry = Write(LogLevel.Warning, "real", state, null);

        // Assert
        Assert.Equal("warning", entry.GetProperty("level").GetString());
        Assert.Equal("real", entry.GetProperty("message").GetString());
        Assert.Equal("hack", entry.GetProperty("_level").GetString());
        Assert.Equal("hack", entry.GetProperty("_message").GetString());
    }

    [Fact]
    public void Write_Exception_WritesTypeAndMessageWithoutStackTrace()
    {
        // Arrange
        InvalidOperationException exception = ThrowAndCatch();

        // Act
        string output = WriteRaw(LogLevel.Error, "falló", null, exception);

        // Assert
        JsonElement entry = JsonElement.Parse(output);
        JsonElement exceptionElement = entry.GetProperty("exception");
        Assert.Equal("System.InvalidOperationException", exceptionElement.GetProperty("type").GetString());
        Assert.Equal("boom", exceptionElement.GetProperty("message").GetString());
        Assert.Equal("falló", entry.GetProperty("message").GetString());
        Assert.DoesNotContain(nameof(ThrowAndCatch), output);
        Assert.DoesNotContain(" at ", output);
    }

    [Fact]
    public void Write_NoException_OmitsTheExceptionField()
    {
        // Act
        JsonElement entry = Write(LogLevel.Information, "x", null, null);

        // Assert
        Assert.False(entry.TryGetProperty("exception", out _));
    }

    [Fact]
    public void Write_NoMessageAndNoException_WritesNothing()
    {
        // Act
        string output = WriteRaw(LogLevel.Information, null, null, null);

        // Assert
        Assert.Empty(output);
    }

    [Fact]
    public void Write_WithActivity_WritesTheTraceId()
    {
        // Arrange
        using Activity activity = new Activity("test");
        activity.Start();

        // Act
        JsonElement entry = Write(LogLevel.Information, "x", null, null);

        // Assert
        Assert.Equal(activity.TraceId.ToString(), entry.GetProperty("traceId").GetString());
    }

    [Fact]
    public void Write_WithoutActivity_OmitsTheTraceId()
    {
        // Arrange
        Activity.Current = null;

        // Act
        JsonElement entry = Write(LogLevel.Information, "x", null, null);

        // Assert
        Assert.False(entry.TryGetProperty("traceId", out _));
    }

    [Fact]
    public void Constructor_NullTimeProvider_ThrowsArgumentNullException()
    {
        // Act
        Exception? exception = Record.Exception(() => new JsonLogFormatter(null!));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }

    #region Helpers

    private static InvalidOperationException ThrowAndCatch()
    {
        try
        {
            throw new InvalidOperationException("boom");
        }
        catch (InvalidOperationException ex)
        {
            return ex;
        }
    }

    private static string WriteRaw(
        JsonLogFormatter formatter,
        LogLevel level,
        string? message,
        List<KeyValuePair<string, object?>>? state,
        Exception? exception)
    {
        object entryState = state ?? [];
        LogEntry<object> entry = new LogEntry<object>(
            level,
            "Test.Category",
            new EventId(0),
            entryState,
            exception,
            (_, _) => message!);

        using StringWriter writer = new StringWriter();
        formatter.Write(in entry, null, writer);
        return writer.ToString();
    }

    private static JsonElement Write(
        JsonLogFormatter formatter,
        LogLevel level,
        string message,
        List<KeyValuePair<string, object?>>? state,
        Exception? exception)
    {
        return JsonElement.Parse(WriteRaw(formatter, level, message, state, exception));
    }

    private string WriteRaw(LogLevel level, string? message, List<KeyValuePair<string, object?>>? state, Exception? exception)
    {
        return WriteRaw(_formatter, level, message, state, exception);
    }

    private JsonElement Write(LogLevel level, string message, List<KeyValuePair<string, object?>>? state, Exception? exception)
    {
        return Write(_formatter, level, message, state, exception);
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }
    }

    #endregion
}
