using MssqlMcp.Application.Common.Schema;

namespace MssqlMcp.Tests.Unit.Application.Common.Schema;

public class IdentifiersTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(" sales ", "sales")]
    [InlineData("sales", "sales")]
    public void Normalize_Text_TrimsAndTurnsBlankIntoNull(string? value, string? expected)
    {
        // Act
        string? normalized = Identifiers.Normalize(value);

        // Assert
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("abc", true)]
    [InlineData("abcde", true)]
    [InlineData("abcdef", false)]
    [InlineData("ab\0c", false)]
    public void IsValid_MaxLengthFive_RejectsLongTextAndNullCharacters(string? value, bool expected)
    {
        // Act
        bool valid = Identifiers.IsValid(value, 5);

        // Assert
        Assert.Equal(expected, valid);
    }
}
