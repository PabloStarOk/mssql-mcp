using Microsoft.Extensions.Options;

using ModelContextProtocol.Protocol;

using Moq;

using MssqlMcp.Application.Common.Options;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Common.Schema;
using MssqlMcp.Application.Definitions;
using MssqlMcp.Server.Databases;
using MssqlMcp.Server.Definitions;
using MssqlMcp.Server.Queries;
using MssqlMcp.Server.Tables;

namespace MssqlMcp.Tests.Unit.Server.Definitions;

public class DefinitionsToolTests
{
    private readonly Mock<ISchemaReader> _reader = new Mock<ISchemaReader>();

    [Fact]
    public async Task GetAsync_ModuleFound_ReturnsItsText()
    {
        // Arrange
        DefinitionDto definition = new DefinitionDto("dbo", "fn_Double", "FUNCTION", "CREATE FUNCTION dbo.fn_Double", false, 29);
        _reader.Setup(r => r.GetDefinitionAsync("SpikeDb", "dbo", "fn_Double", 65536, It.IsAny<CancellationToken>())).ReturnsAsync(definition);
        DefinitionsTool tool = CreateTool();

        // Act
        CallToolResult response = await tool.GetAsync("dbo", "fn_Double", "SpikeDb", CancellationToken.None);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.Equal("function: dbo.fn_Double, truncated: false, chars: 29\nCREATE FUNCTION dbo.fn_Double", block.Text);
        Assert.Equal("fn_Double", response.StructuredContent!.Value.GetProperty("name").GetString());
    }

    [Fact]
    public async Task GetAsync_ConfiguredLimit_IsUsedToReadAndToCutTheText()
    {
        // Arrange
        DefinitionDto definition = new DefinitionDto("dbo", "p", "PROCEDURE", "0123456789", false, 10);
        _reader.Setup(r => r.GetDefinitionAsync(null, "dbo", "p", 1024, It.IsAny<CancellationToken>())).ReturnsAsync(definition);
        DefinitionsTool tool = CreateTool(maxResponseBytes: 1024);

        // Act
        CallToolResult response = await tool.GetAsync("dbo", "p", cancellationToken: CancellationToken.None);

        // Assert
        Assert.False(response.StructuredContent!.Value.GetProperty("truncated").GetBoolean());
        _reader.Verify(r => r.GetDefinitionAsync(null, "dbo", "p", 1024, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAsync_ReaderFails_ReturnsTheErrorAsAToolError()
    {
        // Arrange
        _reader.Setup(r => r.GetDefinitionAsync(null, "dbo", "p", 65536, It.IsAny<CancellationToken>())).ReturnsAsync(DefinitionErrors.NotReadable("dbo", "p"));
        DefinitionsTool tool = CreateTool();

        // Act
        CallToolResult response = await tool.GetAsync("dbo", "p", cancellationToken: CancellationToken.None);

        // Assert
        Assert.True(response.IsError);
        Assert.Equal("DefinitionErrors.NotReadable", response.StructuredContent!.Value.GetProperty("code").GetString());
    }

    [Fact]
    public async Task GetAsync_BlankName_ReturnsAValidationErrorWithoutCallingTheReader()
    {
        // Arrange
        DefinitionsTool tool = CreateTool();

        // Act
        CallToolResult response = await tool.GetAsync("dbo", " ", cancellationToken: CancellationToken.None);

        // Assert
        Assert.True(response.IsError);
        Assert.Equal("DefinitionErrors.Required", response.StructuredContent!.Value.GetProperty("code").GetString());
        _reader.VerifyNoOtherCalls();
    }

    private DefinitionsTool CreateTool(int maxResponseBytes = 65536)
    {
        McpConfiguration configuration = new McpConfiguration { MaxResponseBytes = maxResponseBytes };
        return new DefinitionsTool(new DefinitionsService(_reader.Object), Options.Create(configuration));
    }
}
