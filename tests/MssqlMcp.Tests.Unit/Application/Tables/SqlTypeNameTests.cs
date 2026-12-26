using MssqlMcp.Application.Tables;

namespace MssqlMcp.Tests.Unit.Application.Tables;

public class SqlTypeNameTests
{
    [Theory]
    [InlineData("int", 4, 10, 0, "int")]
    [InlineData("bigint", 8, 19, 0, "bigint")]
    [InlineData("bit", 1, 1, 0, "bit")]
    [InlineData("date", 3, 10, 0, "date")]
    [InlineData("uniqueidentifier", 16, 0, 0, "uniqueidentifier")]
    [InlineData("xml", -1, 0, 0, "xml")]
    [InlineData("varchar", 20, 0, 0, "varchar(20)")]
    [InlineData("varchar", -1, 0, 0, "varchar(max)")]
    [InlineData("char", 5, 0, 0, "char(5)")]
    [InlineData("varbinary", -1, 0, 0, "varbinary(max)")]
    [InlineData("binary", 16, 0, 0, "binary(16)")]
    [InlineData("nvarchar", 100, 0, 0, "nvarchar(50)")]
    [InlineData("nvarchar", -1, 0, 0, "nvarchar(max)")]
    [InlineData("nchar", 10, 0, 0, "nchar(5)")]
    [InlineData("decimal", 9, 18, 2, "decimal(18,2)")]
    [InlineData("numeric", 17, 38, 10, "numeric(38,10)")]
    [InlineData("datetime2", 8, 27, 7, "datetime2(7)")]
    [InlineData("datetimeoffset", 10, 34, 3, "datetimeoffset(3)")]
    [InlineData("time", 5, 16, 7, "time(7)")]
    [InlineData("float", 8, 53, 0, "float")]
    [InlineData("float", 4, 24, 0, "float(24)")]
    [InlineData("real", 4, 24, 0, "real")]
    public void Format_ColumnMetadata_WritesTheTypeAsInTSql(string typeName, int maxLength, int precision, int scale, string expected)
    {
        // Act
        string type = SqlTypeName.Format(typeName, maxLength, precision, scale);

        // Assert
        Assert.Equal(expected, type);
    }
}
