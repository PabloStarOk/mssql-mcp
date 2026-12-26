using MssqlMcp.Infrastructure.Queries;
using MssqlMcp.Infrastructure.SqlServer;

namespace MssqlMcp.Tests.Unit.Infrastructure.Queries;

public class SqlValueReadersTests
{
    [Theory]
    [InlineData("int", "int")]
    [InlineData("datetimeoffset", "datetimeoffset")]
    [InlineData("SpikeDb.sys.geography", "geography")]
    [InlineData("sys.hierarchyid", "hierarchyid")]
    [InlineData("dbo.MyAliasType", "MyAliasType")]
    public void SimplifyTypeName_QualifiedOrPlainName_KeepsTheLastSegment(string typeName, string expected)
    {
        // Act
        string simplified = SqlValueReaders.SimplifyTypeName(typeName);

        // Assert
        Assert.Equal(expected, simplified);
    }
}
