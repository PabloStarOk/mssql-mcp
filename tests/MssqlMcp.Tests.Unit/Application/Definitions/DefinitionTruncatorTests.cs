using System.Text;

using MssqlMcp.Application.Definitions;

namespace MssqlMcp.Tests.Unit.Application.Definitions;

public class DefinitionTruncatorTests
{
    [Fact]
    public void Fit_TextWithinTheLimit_ReturnsTheSameDefinition()
    {
        // Arrange
        DefinitionDto definition = Create("SELECT 1");

        // Act
        DefinitionDto result = DefinitionTruncator.Fit(definition, 8);

        // Assert
        Assert.Same(definition, result);
        Assert.False(result.Truncated);
    }

    [Fact]
    public void Fit_AsciiTextOverTheLimit_CutsAtTheLimitAndMarksItTruncated()
    {
        // Act
        DefinitionDto result = DefinitionTruncator.Fit(Create("0123456789"), 4);

        // Assert
        Assert.Equal("0123", result.Definition);
        Assert.True(result.Truncated);
        Assert.Equal(10, result.TotalChars);
    }

    [Fact]
    public void Fit_MultiByteCharacters_NeverExceedsTheByteLimit()
    {
        // Arrange
        // Cada "ñ" son 2 bytes: con 5 bytes caben 2 caracteres (4 bytes) y el tercero se deja fuera.
        DefinitionDto definition = Create("ñññññ");

        // Act
        DefinitionDto result = DefinitionTruncator.Fit(definition, 5);

        // Assert
        Assert.Equal("ññ", result.Definition);
        Assert.True(Encoding.UTF8.GetByteCount(result.Definition) <= 5);
        Assert.True(result.Truncated);
    }

    [Fact]
    public void Fit_LimitFallsInsideASurrogatePair_DropsTheWholeEmoji()
    {
        // Arrange
        // "ab" + 😀 (par sustituto, 4 bytes): con 4 bytes cabría "ab" más medio emoji.
        DefinitionDto definition = Create("ab😀cd");

        // Act
        DefinitionDto result = DefinitionTruncator.Fit(definition, 4);

        // Assert
        Assert.Equal("ab", result.Definition);
        Assert.Equal(2, Encoding.UTF8.GetByteCount(result.Definition));
    }

    [Fact]
    public void Fit_LimitSmallerThanTheFirstCharacter_ReturnsAnEmptyTruncatedText()
    {
        // Act
        DefinitionDto result = DefinitionTruncator.Fit(Create("😀"), 3);

        // Assert
        Assert.Equal(string.Empty, result.Definition);
        Assert.True(result.Truncated);
    }

    [Fact]
    public void Fit_AlreadyTruncatedByTheReader_KeepsTheFlagAndTheTotal()
    {
        // Arrange
        DefinitionDto definition = new DefinitionDto("dbo", "p", "PROCEDURE", "0123", true, 5000);

        // Act
        DefinitionDto result = DefinitionTruncator.Fit(definition, 100);

        // Assert
        Assert.True(result.Truncated);
        Assert.Equal(5000, result.TotalChars);
    }

    private static DefinitionDto Create(string text)
    {
        return new DefinitionDto("dbo", "p", "PROCEDURE", text, false, text.Length);
    }
}
