using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

using MssqlMcp.Application.Common.Options;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Common.Security;
using MssqlMcp.Application.Databases;
using MssqlMcp.Infrastructure.Queries;
using MssqlMcp.Infrastructure.SqlServer;
using MssqlMcp.Tests.Unit.TestDoubles;

namespace MssqlMcp.Tests.Unit.Infrastructure.SqlServer;

public class StartupSqlConnectionCheckerTests
{
    private static readonly IOptions<McpConfiguration> DefaultOptions = Options.Create(new McpConfiguration());

    [Fact]
    public async Task StartAsync_ConnectionOpens_CompletesAndChecksTheDefaultDatabase()
    {
        // Arrange
        using SqlConnection connection = new SqlConnection();
        Mock<ISqlConnectionFactory> factory = FactoryReturning(Result<SqlConnection>.Success(connection));
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, DefaultOptions, NullLogger<StartupSqlConnectionChecker>.Instance);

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
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, DefaultOptions, logger);

        // Act
        await checker.StartAsync(CancellationToken.None);

        // Assert
        LogEntry entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Contains("Conexión verificada", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StartAsync_ReadOnlyCheckDisabled_LogsAWarningThenTheUncheckedConnection()
    {
        // Arrange
        using SqlConnection connection = new SqlConnection();
        Mock<ISqlConnectionFactory> factory = FactoryReturning(Result<SqlConnection>.Success(connection));
        CapturingLogger<StartupSqlConnectionChecker> logger = new CapturingLogger<StartupSqlConnectionChecker>();
        IOptions<McpConfiguration> options = Options.Create(new McpConfiguration { RequireReadOnlyLogin = false });
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, options, logger);

        // Act
        await checker.StartAsync(CancellationToken.None);

        // Assert
        Assert.Collection(
            logger.Entries,
            warning =>
            {
                Assert.Equal(LogLevel.Warning, warning.Level);
                Assert.Contains("RequireReadOnlyLogin=false", warning.Message, StringComparison.Ordinal);
            },
            connected =>
            {
                Assert.Equal(LogLevel.Information, connected.Level);
                Assert.Contains("sin comprobar", connected.Message, StringComparison.Ordinal);
            });
    }

    [Fact]
    public async Task StartAsync_ReadOnlyCheckEnabled_DoesNotLogTheDisabledWarning()
    {
        // Arrange
        using SqlConnection connection = new SqlConnection();
        Mock<ISqlConnectionFactory> factory = FactoryReturning(Result<SqlConnection>.Success(connection));
        CapturingLogger<StartupSqlConnectionChecker> logger = new CapturingLogger<StartupSqlConnectionChecker>();
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, DefaultOptions, logger);

        // Act
        await checker.StartAsync(CancellationToken.None);

        // Assert
        Assert.DoesNotContain(logger.Entries, entry => entry.Level == LogLevel.Warning);
    }

    [Fact]
    public async Task StartAsync_VerificationDisabled_DoesNotOpenAnyConnectionAndLogsIt()
    {
        // Arrange
        Mock<ISqlConnectionFactory> factory = new Mock<ISqlConnectionFactory>(MockBehavior.Strict);
        CapturingLogger<StartupSqlConnectionChecker> logger = new CapturingLogger<StartupSqlConnectionChecker>();
        IOptions<McpConfiguration> options = Options.Create(new McpConfiguration { VerifyConnectionOnStartup = false });
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, options, logger);

        // Act
        await checker.StartAsync(CancellationToken.None);

        // Assert
        factory.VerifyNoOtherCalls();
        LogEntry entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Contains("VerifyConnectionOnStartup=false", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StartAsync_VerificationAndReadOnlyCheckDisabled_LogsTheWarningAndDoesNotConnect()
    {
        // Arrange
        Mock<ISqlConnectionFactory> factory = new Mock<ISqlConnectionFactory>(MockBehavior.Strict);
        CapturingLogger<StartupSqlConnectionChecker> logger = new CapturingLogger<StartupSqlConnectionChecker>();
        IOptions<McpConfiguration> options = Options.Create(
            new McpConfiguration { RequireReadOnlyLogin = false, VerifyConnectionOnStartup = false });
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, options, logger);

        // Act
        await checker.StartAsync(CancellationToken.None);

        // Assert
        factory.VerifyNoOtherCalls();
        Assert.Collection(
            logger.Entries,
            warning => Assert.Equal(LogLevel.Warning, warning.Level),
            information => Assert.Equal(LogLevel.Information, information.Level));
    }

    [Fact]
    public async Task StartAsync_LoginCanWrite_ThrowsWithTheForbiddenMessage()
    {
        // Arrange
        Error forbidden = SecurityErrors.LoginCanWrite(["sysadmin", "INSERT"]);
        Mock<ISqlConnectionFactory> factory = FactoryReturning(Result<SqlConnection>.Failure(forbidden));
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, DefaultOptions, NullLogger<StartupSqlConnectionChecker>.Instance);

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
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, DefaultOptions, logger);

        // Act
        await checker.StartAsync(CancellationToken.None);

        // Assert
        LogEntry entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains(unavailable.Message, entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StartAsync_SlowConnection_WaitsForTheCheckBeforeCompleting()
    {
        // Arrange
        // Con IHostedService el arranque espera la comprobación: así el host no atiende nada hasta saber si el login es válido.
        TaskCompletionSource<Result<SqlConnection>> pending = new TaskCompletionSource<Result<SqlConnection>>();
        Mock<ISqlConnectionFactory> factory = new Mock<ISqlConnectionFactory>();
        factory.Setup(f => f.OpenAsync(null, It.IsAny<CancellationToken>())).Returns(pending.Task);
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, DefaultOptions, NullLogger<StartupSqlConnectionChecker>.Instance);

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
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, DefaultOptions, NullLogger<StartupSqlConnectionChecker>.Instance);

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
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, DefaultOptions, NullLogger<StartupSqlConnectionChecker>.Instance);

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
        StartupSqlConnectionChecker checker = new StartupSqlConnectionChecker(factory.Object, DefaultOptions, NullLogger<StartupSqlConnectionChecker>.Instance);

        // Act
        await checker.StopAsync(CancellationToken.None);

        // Assert
        factory.VerifyNoOtherCalls();
    }

    #region Helpers

    private static Mock<ISqlConnectionFactory> FactoryReturning(Result<SqlConnection> result)
    {
        Mock<ISqlConnectionFactory> factory = new Mock<ISqlConnectionFactory>();
        factory.Setup(f => f.OpenAsync(null, It.IsAny<CancellationToken>())).ReturnsAsync(result);
        return factory;
    }

    #endregion
}
