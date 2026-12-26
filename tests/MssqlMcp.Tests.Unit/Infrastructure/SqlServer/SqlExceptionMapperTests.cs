using MssqlMcp.Infrastructure.Queries;
using MssqlMcp.Infrastructure.SqlServer;

namespace MssqlMcp.Tests.Unit.Infrastructure.SqlServer;

public class SqlExceptionMapperTests
{
    [Theory]
    [InlineData(typeof(InvalidOperationException))]
    [InlineData(typeof(TimeoutException))]
    [InlineData(typeof(ArgumentException))]
    public void TryMap_NotASqlException_ReturnsFalse(Type exceptionType)
    {
        // Arrange
        Exception exception = Assert.IsAssignableFrom<Exception>(Activator.CreateInstance(exceptionType));
        SqlExceptionMapper mapper = new SqlExceptionMapper();

        // Act
        bool mapped = mapper.TryMap(exception, out _);

        // Assert
        Assert.False(mapped);
    }

    [Fact]
    public void TryMap_NullException_ThrowsArgumentNullException()
    {
        // Arrange
        SqlExceptionMapper mapper = new SqlExceptionMapper();

        // Act
        Exception? exception = Record.Exception(() => mapper.TryMap(null!, out _));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }
}
