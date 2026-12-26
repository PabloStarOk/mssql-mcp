using Moq;

using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Common.Schema;
using MssqlMcp.Application.Databases;

namespace MssqlMcp.Tests.Unit.Application.Databases;

public class DatabasesServiceTests
{
    [Fact]
    public async Task GetAllAsync_ReaderSucceeds_ReturnsTheDatabases()
    {
        // Arrange
        IReadOnlyList<DatabaseDto> databases = [new DatabaseDto("master", "ONLINE", "SQL_Latin1_General_CP1_CI_AS")];
        Mock<ISchemaReader> reader = new Mock<ISchemaReader>();
        reader.Setup(r => r.GetDatabasesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Result<IReadOnlyList<DatabaseDto>>.Success(databases));
        DatabasesService service = new DatabasesService(reader.Object);

        // Act
        Result<IReadOnlyList<DatabaseDto>> result = await service.GetAllAsync(CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Same(databases, result.Value);
    }

    [Fact]
    public async Task GetAllAsync_ReaderFails_ReturnsTheSameError()
    {
        // Arrange
        Error error = new Error(ErrorType.Unavailable, "X.Unavailable", "sin conexión");
        Mock<ISchemaReader> reader = new Mock<ISchemaReader>();
        reader.Setup(r => r.GetDatabasesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Result<IReadOnlyList<DatabaseDto>>.Failure(error));
        DatabasesService service = new DatabasesService(reader.Object);

        // Act
        Result<IReadOnlyList<DatabaseDto>> result = await service.GetAllAsync(CancellationToken.None);

        // Assert
        Assert.Equal(error, result.Error);
    }

    [Fact]
    public async Task GetAllAsync_Always_PassesTheCancellationTokenToTheReader()
    {
        // Arrange
        using CancellationTokenSource source = new CancellationTokenSource();
        Mock<ISchemaReader> reader = new Mock<ISchemaReader>();
        reader.Setup(r => r.GetDatabasesAsync(source.Token)).ReturnsAsync(Result<IReadOnlyList<DatabaseDto>>.Success([]));
        DatabasesService service = new DatabasesService(reader.Object);

        // Act
        await service.GetAllAsync(source.Token);

        // Assert
        reader.Verify(r => r.GetDatabasesAsync(source.Token), Times.Once);
    }
}
