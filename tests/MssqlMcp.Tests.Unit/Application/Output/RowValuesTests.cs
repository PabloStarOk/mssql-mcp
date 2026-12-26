using MssqlMcp.Application.Output;

namespace MssqlMcp.Tests.Unit.Application.Output;

public class RowValuesTests
{
    [Fact]
    public void GetValue_ByOrdinal_ReturnsEachValueIncludingNull()
    {
        // Arrange
        RowValues row = new RowValues("a", 2, null);

        // Act / Assert
        Assert.Equal("a", row.GetValue(0));
        Assert.Equal(2, row.GetValue(1));
        Assert.Null(row.GetValue(2));
    }
}
