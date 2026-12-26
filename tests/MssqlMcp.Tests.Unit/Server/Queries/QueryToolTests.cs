using System.Text.Json;

using Microsoft.Extensions.Logging.Abstractions;

using ModelContextProtocol.Protocol;

using Moq;

using MssqlMcp.Application.Common.Output;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Queries;
using MssqlMcp.Server.Databases;
using MssqlMcp.Server.Definitions;
using MssqlMcp.Server.Queries;
using MssqlMcp.Server.Tables;

namespace MssqlMcp.Tests.Unit.Server.Queries;

public class QueryToolTests
{
    private readonly Mock<IQueryExecutor> _executor = new Mock<IQueryExecutor>();
    private readonly SqlValidator _validator = new SqlValidator();

    [Fact]
    public async Task RunAsync_SelectQuery_ReturnsTheRowsAsCsvAndStructuredContent()
    {
        // Arrange
        ResultSetBuilder builder = new ResultSetBuilder([new ColumnInfo("id", "int"), new ColumnInfo("name", "nvarchar")], 10000, 100);
        builder.TryAddRow(new RowValues(1, "a, b"));
        _executor.Setup(e => e.ExecuteAsync(null, "SELECT 1", It.IsAny<CancellationToken>())).ReturnsAsync(builder.Build());
        QueryTool tool = CreateTool();

        // Act
        CallToolResult response = await tool.RunAsync("SELECT 1", cancellationToken: CancellationToken.None);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.Equal("rows: 1, truncated: false, elapsedMs: 0\nid,name\r\n1,\"a, b\"\r\n", block.Text);
        JsonElement structured = response.StructuredContent!.Value;
        Assert.Equal(1, structured.GetProperty("rowCount").GetInt32());
        Assert.Equal(1, structured.GetProperty("rows")[0][0].GetInt32());
    }

    [Fact]
    public async Task RunAsync_TruncatedResult_SaysSoInTheSummaryAndTheStructuredContent()
    {
        // Arrange
        ResultSetBuilder builder = new ResultSetBuilder([new ColumnInfo("n", "int")], 6, 100);
        builder.TryAddRow(new RowValues(1));
        builder.TryAddRow(new RowValues(2));
        _executor.Setup(e => e.ExecuteAsync(null, "SELECT n FROM t", It.IsAny<CancellationToken>())).ReturnsAsync(builder.Build());
        QueryTool tool = CreateTool();

        // Act
        CallToolResult response = await tool.RunAsync("SELECT n FROM t", cancellationToken: CancellationToken.None);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.StartsWith("rows: 1, truncated: true, ", block.Text, StringComparison.Ordinal);
        Assert.True(response.StructuredContent!.Value.GetProperty("truncated").GetBoolean());
    }

    [Theory]
    [InlineData("DELETE FROM sales.Orders", "SqlValidator.NotASelect")]
    [InlineData("SELECT 1; DELETE FROM sales.Orders", "SqlValidator.MultipleStatements")]
    [InlineData("SELECT * INTO #copy FROM sales.Orders", "SqlValidator.SelectInto")]
    [InlineData("EXEC sp_who", "SqlValidator.NotASelect")]
    [InlineData("   ", "SqlValidator.EmptyQuery")]
    public async Task RunAsync_NonSelectQuery_ReturnsAValidationErrorAndNeverCallsTheExecutor(string sql, string code)
    {
        // Arrange
        QueryTool tool = CreateTool();

        // Act
        CallToolResult response = await tool.RunAsync(sql, cancellationToken: CancellationToken.None);

        // Assert
        Assert.True(response.IsError);
        Assert.Equal(code, response.StructuredContent!.Value.GetProperty("code").GetString());
        _executor.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RunAsync_ExecutorFails_ReturnsTheErrorAsAToolError()
    {
        // Arrange
        Error error = new Error(ErrorType.NotFound, "DatabaseErrors.NotFound", "La base de datos 'x' no existe o el login no tiene acceso a ella.");
        _executor.Setup(e => e.ExecuteAsync("x", "SELECT 1", It.IsAny<CancellationToken>())).ReturnsAsync(error);
        QueryTool tool = CreateTool();

        // Act
        CallToolResult response = await tool.RunAsync("SELECT 1", "x", CancellationToken.None);

        // Assert
        Assert.True(response.IsError);
        Assert.Equal("DatabaseErrors.NotFound", response.StructuredContent!.Value.GetProperty("code").GetString());
    }

    [Fact]
    public async Task RunAsync_CancelledByTheClient_LetsTheCancellationPropagate()
    {
        // Arrange
        // El manejador central deja pasar la cancelación (ver ToolExceptionHandlerTests): la herramienta no la atrapa.
        using CancellationTokenSource source = new CancellationTokenSource();
        await source.CancelAsync();
        _executor.Setup(e => e.ExecuteAsync(null, "SELECT 1", source.Token)).ThrowsAsync(new OperationCanceledException(source.Token));
        QueryTool tool = CreateTool();

        // Act
        Exception? exception = await Record.ExceptionAsync(async () => await tool.RunAsync("SELECT 1", cancellationToken: source.Token));

        // Assert
        Assert.IsAssignableFrom<OperationCanceledException>(exception);
    }

    private QueryTool CreateTool()
    {
        QueriesService service = new QueriesService(_validator, _executor.Object, NullLogger<QueriesService>.Instance);
        return new QueryTool(service, new FrozenTimeProvider());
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
