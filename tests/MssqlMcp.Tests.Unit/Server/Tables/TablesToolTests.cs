using System.Text.Json;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Protocol;

using Moq;

using MssqlMcp.Application.Common.Options;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Common.Schema;
using MssqlMcp.Application.Tables;
using MssqlMcp.Server.Databases;
using MssqlMcp.Server.Definitions;
using MssqlMcp.Server.Queries;
using MssqlMcp.Server.Tables;

namespace MssqlMcp.Tests.Unit.Server.Tables;

public class TablesToolTests
{
    private readonly Mock<ISchemaReader> _reader = new Mock<ISchemaReader>();

    [Fact]
    public async Task ListAsync_TablesAndViews_ReturnsCsvWithAnEmptyCellForTheViewRows()
    {
        // Arrange
        SetupReader(Result<IReadOnlyList<TableDto>>.Success(
        [
            new TableDto("sales", "Orders", "TABLE", 42),
            new TableDto("sales", "vOrderTotals", "VIEW", null),
        ]));
        TablesTool tool = CreateTool();

        // Act
        CallToolResult response = await tool.ListAsync(includeViews: true, cancellationToken: CancellationToken.None);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.Equal(
            "rows: 2, truncated: false, elapsedMs: 0\n"
            + "schema,name,type,estimatedRows\r\n"
            + "sales,Orders,TABLE,42\r\n"
            + "sales,vOrderTotals,VIEW,\r\n",
            block.Text);
        JsonElement rows = response.StructuredContent!.Value.GetProperty("rows");
        Assert.Equal("42", rows[0][3].GetString());
        Assert.Equal(JsonValueKind.Null, rows[1][3].ValueKind);
    }

    [Fact]
    public async Task ListAsync_Parameters_ArePassedToTheService()
    {
        // Arrange
        SetupReader(Result<IReadOnlyList<TableDto>>.Success([]));
        TablesTool tool = CreateTool();

        // Act
        await tool.ListAsync("SpikeDb", "hr", true, "Sal%", CancellationToken.None);

        // Assert
        _reader.Verify(r => r.GetTablesAsync("SpikeDb", "hr", true, "Sal%", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ListAsync_NoParameters_UsesTheDefaults()
    {
        // Arrange
        SetupReader(Result<IReadOnlyList<TableDto>>.Success([]));
        TablesTool tool = CreateTool();

        // Act
        await tool.ListAsync(cancellationToken: CancellationToken.None);

        // Assert
        _reader.Verify(r => r.GetTablesAsync(null, null, false, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ListAsync_NoTables_ReturnsOnlyTheHeader()
    {
        // Arrange
        SetupReader(Result<IReadOnlyList<TableDto>>.Success([]));
        TablesTool tool = CreateTool();

        // Act
        CallToolResult response = await tool.ListAsync(cancellationToken: CancellationToken.None);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.Equal("rows: 0, truncated: false, elapsedMs: 0\nschema,name,type,estimatedRows\r\n", block.Text);
    }

    [Fact]
    public async Task ListAsync_ReaderFails_ReturnsTheErrorAsAToolError()
    {
        // Arrange
        Error error = new Error(ErrorType.NotFound, "DatabaseErrors.NotFound", "La base de datos 'x' no existe o el login no tiene acceso a ella.");
        SetupReader(Result<IReadOnlyList<TableDto>>.Failure(error));
        TablesTool tool = CreateTool();

        // Act
        CallToolResult response = await tool.ListAsync("x", cancellationToken: CancellationToken.None);

        // Assert
        Assert.True(response.IsError);
        Assert.Equal("DatabaseErrors.NotFound", response.StructuredContent!.Value.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ListAsync_InvalidFilter_ReturnsAValidationErrorWithoutCallingTheReader()
    {
        // Arrange
        TablesTool tool = CreateTool();

        // Act
        CallToolResult response = await tool.ListAsync(schema: new string('x', 500), cancellationToken: CancellationToken.None);

        // Assert
        Assert.True(response.IsError);
        Assert.Equal("TableErrors.InvalidFilter", response.StructuredContent!.Value.GetProperty("code").GetString());
        _reader.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ListAsync_ResponseLimitReached_StopsAndMarksTheResultAsTruncated()
    {
        // Arrange
        // La cabecera "schema,name,type,estimatedRows\r\n" son 34 bytes: con 40 no cabe ninguna fila.
        SetupReader(Result<IReadOnlyList<TableDto>>.Success([new TableDto("sales", "Orders", "TABLE", 42)]));
        TablesTool tool = CreateTool(maxResponseBytes: 40);

        // Act
        CallToolResult response = await tool.ListAsync(cancellationToken: CancellationToken.None);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.StartsWith("rows: 0, truncated: true, elapsedMs: 0\n", block.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DescribeAsync_TableFound_ReturnsTheTextAndTheStructuredDescription()
    {
        // Arrange
        TableDescriptionDto description = new TableDescriptionDto(
            "sales", "Orders", "TABLE", [new ColumnDto("OrderId", "bigint", false, null, true, null)], null, [], []);
        _reader.Setup(r => r.GetTableAsync("SpikeDb", "sales", "Orders", It.IsAny<CancellationToken>())).ReturnsAsync(description);
        TablesTool tool = CreateTool();

        // Act
        CallToolResult response = await tool.DescribeAsync("sales", "Orders", "SpikeDb", CancellationToken.None);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.StartsWith("table: sales.Orders\ncolumns:\n", block.Text, StringComparison.Ordinal);
        Assert.Equal("OrderId", response.StructuredContent!.Value.GetProperty("columns")[0].GetProperty("name").GetString());
        Assert.NotEqual(true, response.IsError);
    }

    [Fact]
    public async Task DescribeAsync_TableNotFound_ReturnsTheErrorAsAToolError()
    {
        // Arrange
        _reader.Setup(r => r.GetTableAsync(null, "dbo", "Nope", It.IsAny<CancellationToken>())).ReturnsAsync(TableErrors.NotFound("dbo", "Nope"));
        TablesTool tool = CreateTool();

        // Act
        CallToolResult response = await tool.DescribeAsync("dbo", "Nope", cancellationToken: CancellationToken.None);

        // Assert
        Assert.True(response.IsError);
        Assert.Equal("TableErrors.NotFound", response.StructuredContent!.Value.GetProperty("code").GetString());
    }

    [Fact]
    public async Task DescribeAsync_BlankName_ReturnsAValidationErrorWithoutCallingTheReader()
    {
        // Arrange
        TablesTool tool = CreateTool();

        // Act
        CallToolResult response = await tool.DescribeAsync("dbo", " ", cancellationToken: CancellationToken.None);

        // Assert
        Assert.True(response.IsError);
        Assert.Equal("TableErrors.Required", response.StructuredContent!.Value.GetProperty("code").GetString());
        _reader.VerifyNoOtherCalls();
    }

    private void SetupReader(Result<IReadOnlyList<TableDto>> result)
    {
        _reader
            .Setup(r => r.GetTablesAsync(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
    }

    private TablesTool CreateTool(int maxResponseBytes = 65536)
    {
        McpConfiguration configuration = new McpConfiguration { MaxResponseBytes = maxResponseBytes };
        return new TablesTool(new TablesService(_reader.Object), Options.Create(configuration), new FrozenTimeProvider());
    }

    // El tiempo no avanza: elapsedMs es siempre 0.
    private sealed class FrozenTimeProvider : TimeProvider
    {
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp()
        {
            return 0;
        }
    }
}
