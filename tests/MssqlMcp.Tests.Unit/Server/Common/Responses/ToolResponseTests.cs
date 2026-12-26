using System.Text.Json;

using ModelContextProtocol.Protocol;

using MssqlMcp.Application.Common.Output;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Server;
using MssqlMcp.Server.Common;
using MssqlMcp.Server.Common.Responses;

namespace MssqlMcp.Tests.Unit.Server.Common.Responses;

public class ToolResponseTests
{
    private static readonly ColumnInfo[] Columns =
    [
        new ColumnInfo("id", "int"),
        new ColumnInfo("big", "bigint"),
        new ColumnInfo("name", "nvarchar"),
        new ColumnInfo("flag", "bit"),
    ];

    [Fact]
    public void Table_WithRows_WritesTheSummaryLineAndTheCsvInOneTextBlock()
    {
        // Arrange
        ResultSet result = Build(new RowValues(1, 9L, "ab", true), new RowValues(2, null, "c,d", false));

        // Act
        CallToolResult response = ToolResponse.Table(result, 12);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.Equal(
            "rows: 2, truncated: false, elapsedMs: 12\n"
            + "id,big,name,flag\r\n"
            + "1,9,ab,true\r\n"
            + "2,,\"c,d\",false\r\n",
            block.Text);
        Assert.NotEqual(true, response.IsError);
    }

    [Fact]
    public void Table_WithRows_WritesTypedStructuredContent()
    {
        // Arrange
        ResultSet result = Build(new RowValues(1, 9L, "ab", true), new RowValues(2, null, "c", false));

        // Act
        JsonElement structured = ToolResponse.Table(result, 12).StructuredContent!.Value;

        // Assert
        Assert.Equal(2, structured.GetProperty("rowCount").GetInt32());
        Assert.False(structured.GetProperty("truncated").GetBoolean());
        Assert.Equal(12, structured.GetProperty("elapsedMs").GetInt64());

        JsonElement columns = structured.GetProperty("columns");
        Assert.Equal(4, columns.GetArrayLength());
        Assert.Equal("big", columns[1].GetProperty("name").GetString());
        Assert.Equal("bigint", columns[1].GetProperty("type").GetString());

        JsonElement first = structured.GetProperty("rows")[0];
        Assert.Equal(JsonValueKind.Number, first[0].ValueKind); // int → número
        Assert.Equal(JsonValueKind.String, first[1].ValueKind); // bigint → texto
        Assert.Equal("9", first[1].GetString());
        Assert.Equal("ab", first[2].GetString());
        Assert.Equal(JsonValueKind.True, first[3].ValueKind); // bit → booleano

        JsonElement second = structured.GetProperty("rows")[1];
        Assert.Equal(JsonValueKind.Null, second[1].ValueKind);
        Assert.Equal(JsonValueKind.False, second[3].ValueKind);
    }

    [Fact]
    public void Table_StructuredContent_MatchesThePublishedOutputSchemaType()
    {
        // Arrange
        ResultSet result = Build(new RowValues(1, 9L, "ab", true));

        // Act
        JsonElement structured = ToolResponse.Table(result, 7).StructuredContent!.Value;
        TabularOutput? output = structured.Deserialize(McpJsonContext.Default.TabularOutput);

        // Assert
        // Si el JSON que se escribe a mano se separa del tipo que genera el esquema de tools/list, esto falla.
        Assert.NotNull(output);
        Assert.Equal(4, output.Columns.Count);
        Assert.Single(output.Rows);
        Assert.Equal(4, output.Rows[0].Count);
        Assert.Equal(1, output.RowCount);
        Assert.False(output.Truncated);
        Assert.Equal(7, output.ElapsedMs);
    }

    [Fact]
    public void Table_NoRows_HasTheHeaderAndAnEmptyRowsArray()
    {
        // Arrange
        ResultSet result = Build();

        // Act
        CallToolResult response = ToolResponse.Table(result, 0);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.Equal("rows: 0, truncated: false, elapsedMs: 0\nid,big,name,flag\r\n", block.Text);
        Assert.Equal(0, response.StructuredContent!.Value.GetProperty("rows").GetArrayLength());
    }

    [Fact]
    public void Table_Truncated_SaysSoInBothChannels()
    {
        // Arrange
        ResultSetBuilder builder = new ResultSetBuilder(Columns, 1000, 100);
        builder.TryAddRow(new RowValues(1, 1L, "a", true));
        builder.MarkTruncated();

        // Act
        CallToolResult response = ToolResponse.Table(builder.Build(), 3);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.StartsWith("rows: 1, truncated: true, elapsedMs: 3\n", block.Text, StringComparison.Ordinal);
        Assert.True(response.StructuredContent!.Value.GetProperty("truncated").GetBoolean());
    }

    [Theory]
    [InlineData(1.5d, "1.5")]
    [InlineData(1e20d, "1E+20")]
    [InlineData(-0.25d, "-0.25")]
    public void Table_FloatingPointCell_IsAValidJsonNumber(double value, string expectedRaw)
    {
        // Arrange
        ResultSetBuilder builder = new ResultSetBuilder([new ColumnInfo("f", "float")], 1000, 100);
        builder.TryAddRow(new RowValues(value));

        // Act
        JsonElement cell = ToolResponse.Table(builder.Build(), 0).StructuredContent!.Value.GetProperty("rows")[0][0];

        // Assert
        Assert.Equal(JsonValueKind.Number, cell.ValueKind);
        Assert.Equal(expectedRaw, cell.GetRawText());
    }

    [Fact]
    public void Table_TextWithQuotesAndNewlines_IsEscapedInTheJson()
    {
        // Arrange
        ResultSetBuilder builder = new ResultSetBuilder([new ColumnInfo("t", "nvarchar")], 1000, 100);
        builder.TryAddRow(new RowValues("a \"b\"\nñ"));

        // Act
        JsonElement cell = ToolResponse.Table(builder.Build(), 0).StructuredContent!.Value.GetProperty("rows")[0][0];

        // Assert
        Assert.Equal("a \"b\"\nñ", cell.GetString());
    }

    [Fact]
    public void Failure_WritesIsErrorWithCodeAndMessageInBothChannels()
    {
        // Arrange
        Error error = new Error(ErrorType.NotFound, "DatabaseErrors.NotFound", "La base de datos 'x' no existe.");

        // Act
        CallToolResult response = ToolResponse.Failure(error);

        // Assert
        Assert.True(response.IsError);
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.Equal("DatabaseErrors.NotFound: La base de datos 'x' no existe.", block.Text);
        Assert.Equal("DatabaseErrors.NotFound", response.StructuredContent!.Value.GetProperty("code").GetString());
        Assert.Equal("La base de datos 'x' no existe.", response.StructuredContent.Value.GetProperty("message").GetString());
    }

    [Fact]
    public void Failure_StructuredContent_MatchesTheErrorOutputType()
    {
        // Act
        JsonElement structured = ToolResponse.Failure(new Error(ErrorType.Timeout, "A.B", "msg")).StructuredContent!.Value;
        ErrorOutput? output = structured.Deserialize(McpJsonContext.Default.ErrorOutput);

        // Assert
        Assert.Equal(new ErrorOutput("A.B", "msg"), output);
    }

    [Fact]
    public void Failure_NullError_ThrowsArgumentNullException()
    {
        // Act
        Exception? exception = Record.Exception(() => ToolResponse.Failure(null!));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }

    [Fact]
    public void Table_NullResult_ThrowsArgumentNullException()
    {
        // Act
        Exception? exception = Record.Exception(() => ToolResponse.Table(null!, 0));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }

    #region Helpers

    private static ResultSet Build(params RowValues[] rows)
    {
        ResultSetBuilder builder = new ResultSetBuilder(Columns, 10000, 100);
        foreach (RowValues row in rows)
        {
            builder.TryAddRow(row);
        }

        return builder.Build();
    }

    #endregion
}
