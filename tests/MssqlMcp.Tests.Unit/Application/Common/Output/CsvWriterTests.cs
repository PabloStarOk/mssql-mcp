using System.Text;

using MssqlMcp.Application.Common.Output;

namespace MssqlMcp.Tests.Unit.Application.Common.Output;

public class CsvWriterTests
{
    [Fact]
    public void AppendRecord_PlainFields_AreSeparatedByCommasAndEndWithCrLf()
    {
        // Act
        string csv = Write(["Id", "Name", "City"]);

        // Assert
        Assert.Equal("Id,Name,City\r\n", csv);
    }

    [Fact]
    public void AppendRecord_NullField_IsEmptyAndUnquoted()
    {
        // Act
        string csv = Write(["1", null, "x"]);

        // Assert
        Assert.Equal("1,,x\r\n", csv);
    }

    [Fact]
    public void AppendRecord_EmptyString_IsTwoQuotesSoItDiffersFromNull()
    {
        // Act
        string csv = Write(["1", string.Empty, null]);

        // Assert
        Assert.Equal("1,\"\",\r\n", csv);
    }

    [Theory]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("\"", "\"\"\"\"")]
    [InlineData("line1\nline2", "\"line1\nline2\"")]
    [InlineData("line1\r\nline2", "\"line1\r\nline2\"")]
    [InlineData("line1\rline2", "\"line1\rline2\"")]
    [InlineData("a,\"b\"\nc", "\"a,\"\"b\"\"\nc\"")]
    public void AppendRecord_FieldWithSpecialCharacters_IsQuotedAndQuotesAreDoubled(string field, string expected)
    {
        // Act
        string csv = Write([field]);

        // Assert
        Assert.Equal(expected + "\r\n", csv);
    }

    [Theory]
    [InlineData(" leading")]
    [InlineData("trailing ")]
    [InlineData("a;b")]
    [InlineData("tab\there")]
    [InlineData("Ñandú ☕")]
    [InlineData("0")]
    [InlineData("=1+1")]
    public void AppendRecord_FieldWithoutSpecialCharacters_IsLeftAsIs(string field)
    {
        // Act
        string csv = Write([field]);

        // Assert
        Assert.Equal(field + "\r\n", csv);
    }

    [Fact]
    public void AppendRecord_CalledTwice_AppendsBothRecords()
    {
        // Arrange
        StringBuilder builder = new StringBuilder();

        // Act
        CsvWriter.AppendRecord(builder, ["a", "b"]);
        CsvWriter.AppendRecord(builder, ["1", "2"]);

        // Assert
        Assert.Equal("a,b\r\n1,2\r\n", builder.ToString());
    }

    [Fact]
    public void AppendRecord_NoFields_WritesOnlyTheLineEnd()
    {
        // Act
        string csv = Write([]);

        // Assert
        Assert.Equal("\r\n", csv);
    }

    [Fact]
    public void AppendRecord_NullArguments_ThrowArgumentNullException()
    {
        // Act
        Exception? nullBuilder = Record.Exception(static () => CsvWriter.AppendRecord(null!, ["a"]));
        Exception? nullFields = Record.Exception(static () => CsvWriter.AppendRecord(new StringBuilder(), null!));

        // Assert
        Assert.IsType<ArgumentNullException>(nullBuilder);
        Assert.IsType<ArgumentNullException>(nullFields);
    }

    #region Helpers

    private static string Write(string?[] fields)
    {
        StringBuilder builder = new StringBuilder();
        CsvWriter.AppendRecord(builder, fields);
        return builder.ToString();
    }

    #endregion
}
