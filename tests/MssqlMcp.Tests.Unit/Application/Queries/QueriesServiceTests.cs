using Microsoft.Extensions.Logging;

using Moq;

using MssqlMcp.Application.Output;
using MssqlMcp.Application.Queries;
using MssqlMcp.Application.Results;
using MssqlMcp.Application.Validation;
using MssqlMcp.Tests.Unit.TestDoubles;

namespace MssqlMcp.Tests.Unit.Application.Queries;

public class QueriesServiceTests
{
    private const string Sql = "SELECT secret_value FROM vault WHERE token = 'abc123'";

    private readonly Mock<ISqlValidator> _validator = new Mock<ISqlValidator>();
    private readonly Mock<IQueryExecutor> _executor = new Mock<IQueryExecutor>();
    private readonly CapturingLogger<QueriesService> _logger = new CapturingLogger<QueriesService>();

    [Fact]
    public async Task ExecuteAsync_ValidQuery_ReturnsTheExecutorsResult()
    {
        // Arrange
        ResultSet resultSet = new ResultSet([new ColumnInfo("one", "int")], [], "one\r\n", false);
        _validator.Setup(v => v.Validate(Sql)).Returns(Result.Success);
        _executor.Setup(e => e.ExecuteAsync("SpikeDb", Sql, It.IsAny<CancellationToken>())).ReturnsAsync(resultSet);
        QueriesService service = CreateService();

        // Act
        Result<ResultSet> result = await service.ExecuteAsync("SpikeDb", Sql, CancellationToken.None);

        // Assert
        Assert.Same(resultSet, result.Value);
    }

    [Theory]
    [InlineData("DELETE FROM sales.Orders")]
    [InlineData("SELECT 1; DELETE FROM sales.Orders")]
    [InlineData("")]
    [InlineData(null)]
    public async Task ExecuteAsync_RejectedQuery_NeverReachesTheExecutor(string? sql)
    {
        // Arrange
        _validator.Setup(v => v.Validate(sql)).Returns(SqlValidationErrors.NotASelect);
        QueriesService service = CreateService();

        // Act
        Result<ResultSet> result = await service.ExecuteAsync(null, sql, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(SqlValidationErrors.NotASelect, result.Error);
        _executor.Verify(
            e => e.ExecuteAsync(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_ValidQuery_ValidatesBeforeExecuting()
    {
        // Arrange
        List<string> calls = [];
        _validator.Setup(v => v.Validate(Sql)).Callback(() => calls.Add("validate")).Returns(Result.Success);
        _executor
            .Setup(e => e.ExecuteAsync(It.IsAny<string?>(), Sql, It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("execute"))
            .ReturnsAsync(new ResultSet([], [], string.Empty, false));
        QueriesService service = CreateService();

        // Act
        await service.ExecuteAsync(null, Sql, CancellationToken.None);

        // Assert
        Assert.Equal(["validate", "execute"], calls);
    }

    [Fact]
    public async Task ExecuteAsync_ExecutorFails_ReturnsTheSameError()
    {
        // Arrange
        Error error = new Error(ErrorType.Unavailable, "DatabaseErrors.Unavailable", "sin conexión");
        _validator.Setup(v => v.Validate(Sql)).Returns(Result.Success);
        _executor.Setup(e => e.ExecuteAsync(null, Sql, It.IsAny<CancellationToken>())).ReturnsAsync(error);
        QueriesService service = CreateService();

        // Act
        Result<ResultSet> result = await service.ExecuteAsync(null, Sql, CancellationToken.None);

        // Assert
        Assert.Equal(error, result.Error);
    }

    [Fact]
    public async Task ExecuteAsync_Always_PassesTheCancellationTokenToTheExecutor()
    {
        // Arrange
        using CancellationTokenSource source = new CancellationTokenSource();
        _validator.Setup(v => v.Validate(Sql)).Returns(Result.Success);
        _executor.Setup(e => e.ExecuteAsync(null, Sql, source.Token)).ReturnsAsync(new ResultSet([], [], string.Empty, false));
        QueriesService service = CreateService();

        // Act
        await service.ExecuteAsync(null, Sql, source.Token);

        // Assert
        _executor.Verify(e => e.ExecuteAsync(null, Sql, source.Token), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_ValidQuery_LogsLengthAndFingerprintButNeverTheSqlText()
    {
        // Arrange
        _validator.Setup(v => v.Validate(Sql)).Returns(Result.Success);
        _executor.Setup(e => e.ExecuteAsync(null, Sql, It.IsAny<CancellationToken>())).ReturnsAsync(new ResultSet([], [], string.Empty, false));
        QueriesService service = CreateService();

        // Act
        await service.ExecuteAsync(null, Sql, CancellationToken.None);

        // Assert
        LogEntry entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Contains($"{Sql.Length} caracteres", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("abc123", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("secret_value", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_RejectedQuery_LogsAWarningWithTheErrorCodeButNeverTheSqlText()
    {
        // Arrange
        _validator.Setup(v => v.Validate(Sql)).Returns(SqlValidationErrors.SelectInto);
        QueriesService service = CreateService();

        // Act
        await service.ExecuteAsync(null, Sql, CancellationToken.None);

        // Assert
        LogEntry entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains(SqlValidationErrors.SelectInto.Code, entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("abc123", entry.Message, StringComparison.Ordinal);
    }

    private QueriesService CreateService()
    {
        return new QueriesService(_validator.Object, _executor.Object, _logger);
    }
}
