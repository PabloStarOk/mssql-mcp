using System.Text.Json;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Protocol;

using Moq;

using MssqlMcp.Application.Common.Options;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Common.Schema;
using MssqlMcp.Application.Databases;
using MssqlMcp.Server.Databases;
using MssqlMcp.Server.Definitions;
using MssqlMcp.Server.Queries;
using MssqlMcp.Server.Tables;

namespace MssqlMcp.Tests.Unit.Server.Databases;

public class DatabasesToolTests
{
    private static readonly DatabaseDto[] Databases =
    [
        new DatabaseDto("master", "ONLINE", "SQL_Latin1_General_CP1_CI_AS"),
        new DatabaseDto("SpikeDb", "ONLINE", "Latin1_General_CI_AS"),
    ];

    [Fact]
    public async Task ListAsync_DatabasesFound_ReturnsThemAsCsvAndStructuredRows()
    {
        // Arrange
        DatabasesTool tool = CreateTool(Result<IReadOnlyList<DatabaseDto>>.Success(Databases));

        // Act
        CallToolResult response = await tool.ListAsync(CancellationToken.None);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.Equal(
            "rows: 2, truncated: false, elapsedMs: 0\n"
            + "name,state,collation\r\n"
            + "master,ONLINE,SQL_Latin1_General_CP1_CI_AS\r\n"
            + "SpikeDb,ONLINE,Latin1_General_CI_AS\r\n",
            block.Text);
        JsonElement rows = response.StructuredContent!.Value.GetProperty("rows");
        Assert.Equal(2, rows.GetArrayLength());
        Assert.Equal("SpikeDb", rows[1][0].GetString());
        Assert.NotEqual(true, response.IsError);
    }

    [Fact]
    public async Task ListAsync_NoDatabases_ReturnsOnlyTheHeader()
    {
        // Arrange
        DatabasesTool tool = CreateTool(Result<IReadOnlyList<DatabaseDto>>.Success([]));

        // Act
        CallToolResult response = await tool.ListAsync(CancellationToken.None);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.Equal("rows: 0, truncated: false, elapsedMs: 0\nname,state,collation\r\n", block.Text);
    }

    [Fact]
    public async Task ListAsync_ServiceFails_ReturnsTheErrorAsAToolError()
    {
        // Arrange
        Error error = new Error(ErrorType.Unavailable, "DatabaseErrors.Unavailable", "No se pudo conectar con SQL Server (error 53).");
        DatabasesTool tool = CreateTool(Result<IReadOnlyList<DatabaseDto>>.Failure(error));

        // Act
        CallToolResult response = await tool.ListAsync(CancellationToken.None);

        // Assert
        Assert.True(response.IsError);
        Assert.Equal("DatabaseErrors.Unavailable", response.StructuredContent!.Value.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ListAsync_ResponseLimitReached_StopsAndMarksTheResultAsTruncated()
    {
        // Arrange
        // La cabecera "name,state,collation\r\n" son 22 bytes y la fila de master 45: con 60 solo cabe la cabecera.
        DatabasesTool tool = CreateTool(Result<IReadOnlyList<DatabaseDto>>.Success(Databases), maxResponseBytes: 60);

        // Act
        CallToolResult response = await tool.ListAsync(CancellationToken.None);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.StartsWith("rows: 0, truncated: true, elapsedMs: 0\n", block.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ListAsync_ElapsedTimeComesFromTheTimeProvider()
    {
        // Arrange
        SteppingTimeProvider time = new SteppingTimeProvider(TimeSpan.FromMilliseconds(250));
        DatabasesTool tool = CreateTool(Result<IReadOnlyList<DatabaseDto>>.Success(Databases), timeProvider: time);

        // Act
        CallToolResult response = await tool.ListAsync(CancellationToken.None);

        // Assert
        Assert.Equal(250, response.StructuredContent!.Value.GetProperty("elapsedMs").GetInt64());
    }

    [Fact]
    public async Task ListAsync_Always_PassesTheCancellationTokenDown()
    {
        // Arrange
        using CancellationTokenSource source = new CancellationTokenSource();
        Mock<ISchemaReader> reader = new Mock<ISchemaReader>();
        reader.Setup(r => r.GetDatabasesAsync(source.Token)).ReturnsAsync(Result<IReadOnlyList<DatabaseDto>>.Success([]));
        DatabasesTool tool = new DatabasesTool(new DatabasesService(reader.Object), Options.Create(new McpConfiguration()), TimeProvider.System);

        // Act
        await tool.ListAsync(source.Token);

        // Assert
        reader.Verify(r => r.GetDatabasesAsync(source.Token), Times.Once);
    }

    #region Helpers

    private static DatabasesTool CreateTool(
        Result<IReadOnlyList<DatabaseDto>> readerResult,
        int maxResponseBytes = 65536,
        TimeProvider? timeProvider = null)
    {
        Mock<ISchemaReader> reader = new Mock<ISchemaReader>();
        reader.Setup(r => r.GetDatabasesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(readerResult);
        McpConfiguration configuration = new McpConfiguration { MaxResponseBytes = maxResponseBytes };
        return new DatabasesTool(new DatabasesService(reader.Object), Options.Create(configuration), timeProvider ?? new SteppingTimeProvider(TimeSpan.Zero));
    }

    // Cada vez que se le pide la hora avanza una cantidad fija: la primera lectura y la segunda difieren en exactamente "step".
    private sealed class SteppingTimeProvider : TimeProvider
    {
        private readonly TimeSpan _step;
        private long _ticks;

        public SteppingTimeProvider(TimeSpan step)
        {
            _step = step;
        }

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp()
        {
            long current = _ticks;
            _ticks += _step.Ticks;
            return current;
        }
    }

    #endregion
}
