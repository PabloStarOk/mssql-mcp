using Microsoft.Extensions.Logging;

using MssqlMcp.Application.Common.Options;

namespace MssqlMcp.Tests.Unit.Application.Common.Options;

public class LogLevelParserTests
{
    [Theory]
    [InlineData("Trace", LogLevel.Trace)]
    [InlineData("warning", LogLevel.Warning)]
    [InlineData("ERROR", LogLevel.Error)]
    [InlineData(" Critical ", LogLevel.Critical)]
    public void TryParse_ValidName_ReturnsTheLevelRegardlessOfCase(string value, LogLevel expected)
    {
        // Act
        bool parsed = LogLevelParser.TryParse(value, out LogLevel level);

        // Assert
        Assert.True(parsed);
        Assert.Equal(expected, level);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("verbose")]
    [InlineData("3")] // Enum.TryParse aceptaría el número
    [InlineData("-1")]
    [InlineData("Debug,Error")] // Enum.TryParse lo interpretaría como Critical
    [InlineData("None")] // apagar el log no está permitido
    public void TryParse_InvalidValue_ReturnsFalse(string? value)
    {
        // Act
        bool parsed = LogLevelParser.TryParse(value, out _);

        // Assert
        Assert.False(parsed);
    }
}
