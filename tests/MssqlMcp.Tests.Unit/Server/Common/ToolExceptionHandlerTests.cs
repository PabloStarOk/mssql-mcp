using System.Text.Json;

using Microsoft.Extensions.Logging;

using ModelContextProtocol;
using ModelContextProtocol.Protocol;

using Moq;

using MssqlMcp.Application.Common.Results;
using MssqlMcp.Server;
using MssqlMcp.Server.Common;
using MssqlMcp.Tests.Unit.TestDoubles;

namespace MssqlMcp.Tests.Unit.Server.Common;

public class ToolExceptionHandlerTests
{
    private readonly CapturingLogger<ToolExceptionHandler> _logger = new CapturingLogger<ToolExceptionHandler>();

    [Fact]
    public async Task RunAsync_ToolSucceeds_ReturnsItsResultUntouched()
    {
        // Arrange
        CallToolResult expected = new CallToolResult();
        ToolExceptionHandler handler = CreateHandler();

        // Act
        CallToolResult result = await handler.RunAsync(() => ValueTask.FromResult(expected), "list_databases", CancellationToken.None);

        // Assert
        Assert.Same(expected, result);
        Assert.Empty(_logger.Entries);
    }

    [Fact]
    public async Task RunAsync_MappedException_ReturnsTheMappedErrorAndLogsAWarning()
    {
        // Arrange
        InvalidOperationException exception = new InvalidOperationException("detalle técnico");
        Error mapped = new Error(ErrorType.Forbidden, "X.Mapped", "mensaje mapeado");
        ToolExceptionHandler handler = CreateHandler(MapperThatHandles(exception, mapped));

        // Act
        CallToolResult result = await handler.RunAsync(() => throw exception, "run_query", CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal("X.Mapped", result.StructuredContent!.Value.GetProperty("code").GetString());
        LogEntry entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("run_query", entry.Message, StringComparison.Ordinal);
        Assert.Same(exception, entry.Exception);
    }

    [Fact]
    public async Task RunAsync_SeveralMappers_UsesTheFirstThatRecognisesTheException()
    {
        // Arrange
        InvalidOperationException exception = new InvalidOperationException("x");
        Mock<IExceptionMapper> ignores = new Mock<IExceptionMapper>();
        Error ignoredError = null!;
        ignores.Setup(m => m.TryMap(exception, out ignoredError)).Returns(false);
        Error first = new Error(ErrorType.Validation, "X.First", "primero");
        Error second = new Error(ErrorType.Validation, "X.Second", "segundo");
        ToolExceptionHandler handler = CreateHandler(ignores.Object, MapperThatHandles(exception, first), MapperThatHandles(exception, second));

        // Act
        CallToolResult result = await handler.RunAsync(() => throw exception, "t", CancellationToken.None);

        // Assert
        Assert.Equal("X.First", result.StructuredContent!.Value.GetProperty("code").GetString());
    }

    [Fact]
    public async Task RunAsync_UnexpectedException_ReturnsAGenericErrorWithoutTheExceptionText()
    {
        // Arrange
        InvalidOperationException exception = new InvalidOperationException("Server=10.0.0.5;Password=s3cret");
        ToolExceptionHandler handler = CreateHandler();

        // Act
        CallToolResult result = await handler.RunAsync(() => throw exception, "run_query", CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(result.Content));
        Assert.Contains(ToolErrors.Unexpected.Message, block.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("s3cret", block.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("10.0.0.5", block.Text, StringComparison.Ordinal);
        LogEntry entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Same(exception, entry.Exception);
    }

    [Fact]
    public async Task RunAsync_ArgumentsOfTheWrongType_ReturnsAValidationErrorWithoutTheExceptionText()
    {
        // Arrange
        JsonException exception = new JsonException("The JSON value could not be converted to System.Boolean. Path: $.includeViews");
        ToolExceptionHandler handler = CreateHandler();

        // Act
        CallToolResult result = await handler.RunAsync(() => throw exception, "list_tables", CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(ToolErrors.InvalidArguments.Code, result.StructuredContent!.Value.GetProperty("code").GetString());
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(result.Content));
        Assert.DoesNotContain("System.Boolean", block.Text, StringComparison.Ordinal);
        LogEntry entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Same(exception, entry.Exception);
    }

    [Fact]
    public async Task RunAsync_RequiredArgumentMissing_ReturnsTheSameValidationError()
    {
        // Arrange
        // El SDK lanza esto cuando falta un argumento obligatorio.
#pragma warning disable S3928 // Se imita al SDK: el nombre del parámetro que informa no existe en este método.
        ArgumentException exception = new ArgumentException(
            "The arguments dictionary is missing a value for the required parameter 'table'.", "arguments");
#pragma warning restore S3928
        ToolExceptionHandler handler = CreateHandler();

        // Act
        CallToolResult result = await handler.RunAsync(() => throw exception, "describe_table", CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(ToolErrors.InvalidArguments.Code, result.StructuredContent!.Value.GetProperty("code").GetString());
        Assert.Equal(LogLevel.Warning, Assert.Single(_logger.Entries).Level);
    }

    [Fact]
    public async Task RunAsync_ArgumentExceptionFromOurOwnCode_RemainsUnexpected()
    {
        // Arrange
        ToolExceptionHandler handler = CreateHandler();

        // Act
        CallToolResult result = await handler.RunAsync(() => throw new ArgumentException("error propio"), "t", CancellationToken.None);

        // Assert
        Assert.Equal(ToolErrors.Unexpected.Code, result.StructuredContent!.Value.GetProperty("code").GetString());
        Assert.Equal(LogLevel.Error, Assert.Single(_logger.Entries).Level);
    }

    [Fact]
    public async Task RunAsync_ClientCancelledTheRequest_RethrowsSoTheSdkClosesIt()
    {
        // Arrange
        using CancellationTokenSource source = new CancellationTokenSource();
        await source.CancelAsync();
        ToolExceptionHandler handler = CreateHandler();

        // Act
        Exception? exception = await Record.ExceptionAsync(async () =>
            await handler.RunAsync(() => throw new OperationCanceledException(source.Token), "run_query", source.Token));

        // Assert
        Assert.IsAssignableFrom<OperationCanceledException>(exception);
        LogEntry entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Debug, entry.Level);
    }

    [Fact]
    public async Task RunAsync_TaskCanceledExceptionWhenCancelled_IsAlsoRethrown()
    {
        // Arrange
        // SqlClient cancela con TaskCanceledException (subclase de OperationCanceledException): se comprobó en el paso 8.
        using CancellationTokenSource source = new CancellationTokenSource();
        await source.CancelAsync();
        ToolExceptionHandler handler = CreateHandler();

        // Act
        Exception? exception = await Record.ExceptionAsync(async () =>
            await handler.RunAsync(() => throw new TaskCanceledException(), "run_query", source.Token));

        // Assert
        Assert.IsType<TaskCanceledException>(exception);
    }

    [Fact]
    public async Task RunAsync_CancellationNotRequestedByTheClient_ReturnsATimeoutError()
    {
        // Arrange
        ToolExceptionHandler handler = CreateHandler();

        // Act
        CallToolResult result = await handler.RunAsync(() => throw new OperationCanceledException(), "run_query", CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(ToolErrors.TimedOut.Code, result.StructuredContent!.Value.GetProperty("code").GetString());
    }

    [Theory]
    [InlineData(McpErrorCode.InvalidParams)]
    [InlineData(McpErrorCode.MethodNotFound)]
    public async Task RunAsync_ProtocolException_PassesThroughForTheSdkToAnswer(McpErrorCode code)
    {
        // Arrange
        // Por ejemplo "Unknown tool": es un error JSON-RPC del protocolo, no un fallo de la herramienta.
        McpProtocolException exception = new McpProtocolException("Unknown tool: 'nope'", code);
        ToolExceptionHandler handler = CreateHandler(MapperThatHandles(exception, ToolErrors.Unexpected));

        // Act
        Exception? thrown = await Record.ExceptionAsync(async () => await handler.RunAsync(() => throw exception, "nope", CancellationToken.None));

        // Assert
        Assert.Same(exception, thrown);
        Assert.Empty(_logger.Entries);
    }

    [Fact]
    public async Task RunAsync_NoToolName_StillHandlesTheFailure()
    {
        // Arrange
        ToolExceptionHandler handler = CreateHandler();

        // Act
        CallToolResult result = await handler.RunAsync(() => throw new InvalidOperationException("x"), null, CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Contains("(desconocida)", Assert.Single(_logger.Entries).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RunAsync_NullCall_ThrowsArgumentNullException()
    {
        // Arrange
        ToolExceptionHandler handler = CreateHandler();

        // Act
        Exception? exception = await Record.ExceptionAsync(async () => await handler.RunAsync(null!, "t", CancellationToken.None));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }

    #region Helpers

    private static IExceptionMapper MapperThatHandles(Exception exception, Error error)
    {
        Mock<IExceptionMapper> mapper = new Mock<IExceptionMapper>();
        Error mapped = error;
        mapper.Setup(m => m.TryMap(exception, out mapped)).Returns(true);
        return mapper.Object;
    }

    private ToolExceptionHandler CreateHandler(params IExceptionMapper[] mappers)
    {
        return new ToolExceptionHandler(mappers, _logger);
    }

    #endregion
}
