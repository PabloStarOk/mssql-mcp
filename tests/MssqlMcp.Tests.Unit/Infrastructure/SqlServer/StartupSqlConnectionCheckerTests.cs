using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using MssqlMcp.Application.Databases;
using MssqlMcp.Application.Results;
using MssqlMcp.Application.Security;
using MssqlMcp.Infrastructure.SqlServer;

namespace MssqlMcp.Tests.Unit.Infrastructure.SqlServer;

public class StartupSqlConnectionCheckerTests
{
    [Fact]
    public async Task StartAsync_ConnectionOpens_CompletesAndChecksTheDefaultDatabase()
    {
        // Arrange
        using SqlConnection connection = new SqlConnection();
        Mock<ISqlConnectionFactory> factory = FactoryReturning(Result<SqlConnection>.Success(connection));
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, NullLogger<StartupSqlConnectionChecker>.Instance);

        // Act
        await checker.StartAsync(CancellationToken.None);

        // Assert
        factory.Verify(f => f.OpenAsync(null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StartAsync_ConnectionOpens_LogsTheVerifiedConnectionAsInformation()
    {
        // Arrange
        using SqlConnection connection = new SqlConnection();
        Mock<ISqlConnectionFactory> factory = FactoryReturning(Result<SqlConnection>.Success(connection));
        CapturingLogger<StartupSqlConnectionChecker> logger = new CapturingLogger<StartupSqlConnectionChecker>();
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, logger);

        // Act
        await checker.StartAsync(CancellationToken.None);

        // Assert
        (LogLevel level, string message) = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, level);
        Assert.Contains("Conexión verificada", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StartAsync_LoginCanWrite_ThrowsWithTheForbiddenMessage()
    {
        // Arrange
        Error forbidden = SecurityErrors.LoginCanWrite(["sysadmin", "INSERT"]);
        Mock<ISqlConnectionFactory> factory = FactoryReturning(Result<SqlConnection>.Failure(forbidden));
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, NullLogger<StartupSqlConnectionChecker>.Instance);

        // Act
        InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => checker.StartAsync(CancellationToken.None));

        // Assert
        Assert.Equal(forbidden.Message, exception.Message);
    }

    [Theory]
    [InlineData(18456)] // inicio de sesión fallido
    [InlineData(10061)] // nadie escucha
    public async Task StartAsync_DatabaseUnavailable_DoesNotThrowAndLogsAnError(int number)
    {
        // Arrange
        Error unavailable = DatabaseErrors.Unavailable(number);
        Mock<ISqlConnectionFactory> factory = FactoryReturning(Result<SqlConnection>.Failure(unavailable));
        CapturingLogger<StartupSqlConnectionChecker> logger = new CapturingLogger<StartupSqlConnectionChecker>();
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, logger);

        // Act
        await checker.StartAsync(CancellationToken.None);

        // Assert
        (LogLevel level, string message) = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, level);
        Assert.Contains(unavailable.Message, message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StartAsync_SlowConnection_WaitsForTheCheckBeforeCompleting()
    {
        // Arrange
        // Con IHostedService el arranque espera la comprobación: así el host no atiende nada hasta saber si el login es válido.
        TaskCompletionSource<Result<SqlConnection>> pending = new TaskCompletionSource<Result<SqlConnection>>();
        Mock<ISqlConnectionFactory> factory = new Mock<ISqlConnectionFactory>();
        factory.Setup(f => f.OpenAsync(null, It.IsAny<CancellationToken>())).Returns(pending.Task);
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, NullLogger<StartupSqlConnectionChecker>.Instance);

        // Act
        Task start = checker.StartAsync(CancellationToken.None);

        // Assert
        Assert.False(start.IsCompleted);

        pending.SetResult(Result<SqlConnection>.Failure(DatabaseErrors.Unavailable(-1)));
        await start;
        Assert.True(start.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task StartAsync_CancellationToken_IsPassedToTheFactory()
    {
        // Arrange
        using CancellationTokenSource source = new CancellationTokenSource();
        Mock<ISqlConnectionFactory> factory = new Mock<ISqlConnectionFactory>();
        factory
            .Setup(f => f.OpenAsync(null, source.Token))
            .ReturnsAsync(Result<SqlConnection>.Failure(DatabaseErrors.Unavailable(-1)));
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, NullLogger<StartupSqlConnectionChecker>.Instance);

        // Act
        await checker.StartAsync(source.Token);

        // Assert
        factory.Verify(f => f.OpenAsync(null, source.Token), Times.Once);
    }

    [Fact]
    public async Task StartAsync_CancelledWhileConnecting_PropagatesTheCancellation()
    {
        // Arrange
        Mock<ISqlConnectionFactory> factory = new Mock<ISqlConnectionFactory>();
        factory
            .Setup(f => f.OpenAsync(null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, NullLogger<StartupSqlConnectionChecker>.Instance);

        // Act
        Exception? exception = await Record.ExceptionAsync(() => checker.StartAsync(CancellationToken.None));

        // Assert
        Assert.IsAssignableFrom<OperationCanceledException>(exception);
    }

    [Fact]
    public async Task StopAsync_Always_CompletesWithoutTouchingTheDatabase()
    {
        // Arrange
        Mock<ISqlConnectionFactory> factory = new Mock<ISqlConnectionFactory>(MockBehavior.Strict);
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, NullLogger<StartupSqlConnectionChecker>.Instance);

        // Act
        await checker.StopAsync(CancellationToken.None);

        // Assert
        factory.VerifyNoOtherCalls();
    }

    [Fact]
    public void Constructor_NullArguments_ThrowArgumentNullException()
    {
        // Arrange
        ISqlConnectionFactory factory = new Mock<ISqlConnectionFactory>().Object;

        // Act
        Exception? nullFactory = Record.Exception(() => new StartupSqlConnectionChecker(null!, NullLogger<StartupSqlConnectionChecker>.Instance));
        Exception? nullLogger = Record.Exception(() => new StartupSqlConnectionChecker(factory, null!));

        // Assert
        Assert.IsType<ArgumentNullException>(nullFactory);
        Assert.IsType<ArgumentNullException>(nullLogger);
    }

    #region Helpers

    private static Mock<ISqlConnectionFactory> FactoryReturning(Result<SqlConnection> result)
    {
        Mock<ISqlConnectionFactory> factory = new Mock<ISqlConnectionFactory>();
        factory.Setup(f => f.OpenAsync(null, It.IsAny<CancellationToken>())).ReturnsAsync(result);
        return factory;
    }

    // Guarda lo que se registra para comprobar el nivel y el texto.
    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, formatter(state, exception)));
        }
    }

    #endregion
}
