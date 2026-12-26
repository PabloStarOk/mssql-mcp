using System.Text.Json;

using ModelContextProtocol.Protocol;

using MssqlMcp.Application.Definitions;
using MssqlMcp.Server;
using MssqlMcp.Server.Common;
using MssqlMcp.Server.Common.Responses;

namespace MssqlMcp.Tests.Unit.Server.Common.Responses;

public class ToolResponseDefinitionTests
{
    [Fact]
    public void Definition_CompleteText_WritesASummaryLineAndTheTextAsIs()
    {
        // Arrange
        DefinitionDto definition = new DefinitionDto("dbo", "usp_Hello", "PROCEDURE", "CREATE PROCEDURE dbo.usp_Hello AS SELECT 1;", false, 41);

        // Act
        CallToolResult response = ToolResponse.Definition(definition);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.Equal("procedure: dbo.usp_Hello, truncated: false, chars: 41\nCREATE PROCEDURE dbo.usp_Hello AS SELECT 1;", block.Text);
        Assert.NotEqual(true, response.IsError);
    }

    [Fact]
    public void Definition_TruncatedText_AddsAVisibleNotice()
    {
        // Arrange
        DefinitionDto definition = new DefinitionDto("sales", "vBig", "VIEW", "CREATE VIEW", true, 5000);

        // Act
        CallToolResult response = ToolResponse.Definition(definition);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.StartsWith("view: sales.vBig, truncated: true, chars: 5000\n", block.Text, StringComparison.Ordinal);
        Assert.EndsWith("\n…[truncado: se muestran 11 de 5000 caracteres]", block.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Definition_StructuredContent_IsTheTypedDtoAndRoundTrips()
    {
        // Arrange
        DefinitionDto definition = new DefinitionDto("dbo", "fn", "FUNCTION", "texto con \"comillas\" y\nsaltos", false, 28);

        // Act
        CallToolResult response = ToolResponse.Definition(definition);

        // Assert
        JsonElement content = response.StructuredContent!.Value;
        Assert.Equal("fn", content.GetProperty("name").GetString());
        Assert.Equal(28, content.GetProperty("totalChars").GetInt32());
        Assert.False(content.GetProperty("truncated").GetBoolean());
        Assert.Equal(definition, content.Deserialize(McpJsonContext.Default.DefinitionDto));
    }

    [Fact]
    public void Definition_NullDefinition_ThrowsArgumentNullException()
    {
        // Act
        Exception? exception = Record.Exception(() => ToolResponse.Definition(null!));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }
}
