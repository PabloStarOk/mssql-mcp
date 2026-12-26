using MssqlMcp.Application.Output;

namespace MssqlMcp.Tests.Unit.Application.Output;

public class ResultSetBuilderTests
{
    private static readonly ColumnInfo[] IdAndName = [new ColumnInfo("Id", "int"), new ColumnInfo("Name", "nvarchar")];

    [Fact]
    public void Build_NoRows_HasOnlyTheHeader()
    {
        // Arrange
        ResultSetBuilder builder = new ResultSetBuilder(IdAndName, 1000, 100);

        // Act
        ResultSet result = builder.Build();

        // Assert
        Assert.Equal("Id,Name\r\n", result.Csv);
        Assert.Equal(0, result.RowCount);
        Assert.False(result.Truncated);
        Assert.Equal(IdAndName, result.Columns);
    }

    [Fact]
    public void TryAddRow_RowsThatFit_AreWrittenToTheCsvAndKeptAsTypedCells()
    {
        // Arrange
        ResultSetBuilder builder = new ResultSetBuilder(IdAndName, 1000, 100);

        // Act
        bool first = builder.TryAddRow(new ArrayRow(1, "ab"));
        bool second = builder.TryAddRow(new ArrayRow(2, null));
        ResultSet result = builder.Build();

        // Assert
        Assert.True(first);
        Assert.True(second);
        Assert.Equal("Id,Name\r\n1,ab\r\n2,\r\n", result.Csv);
        Assert.Equal(2, result.RowCount);
        Assert.Equal(new FormattedCell(CellKind.Number, "1"), result.Rows[0][0]);
        Assert.Equal(new FormattedCell(CellKind.String, "ab"), result.Rows[0][1]);
        Assert.Equal(FormattedCell.Null, result.Rows[1][1]);
        Assert.False(result.Truncated);
    }

    [Fact]
    public void TryAddRow_RowsFillingExactlyTheLimit_AreAllAcceptedAndNotTruncated()
    {
        // Arrange
        // Cabecera "Id,Name\r\n" = 9 bytes; cada fila "1,ab\r\n" = 6 bytes: 9 + 6 + 6 = 21.
        ResultSetBuilder builder = new ResultSetBuilder(IdAndName, 21, 100);

        // Act
        bool first = builder.TryAddRow(new ArrayRow(1, "ab"));
        bool second = builder.TryAddRow(new ArrayRow(2, "cd"));
        ResultSet result = builder.Build();

        // Assert
        Assert.True(first);
        Assert.True(second);
        Assert.False(result.Truncated);
        Assert.False(builder.IsFull);
    }

    [Fact]
    public void TryAddRow_RowThatWouldExceedTheLimit_IsRejectedAndTheResultIsTruncated()
    {
        // Arrange
        ResultSetBuilder builder = new ResultSetBuilder(IdAndName, 21, 100);
        builder.TryAddRow(new ArrayRow(1, "ab"));
        builder.TryAddRow(new ArrayRow(2, "cd"));

        // Act
        bool third = builder.TryAddRow(new ArrayRow(3, "ef"));
        ResultSet result = builder.Build();

        // Assert
        Assert.False(third);
        Assert.True(builder.IsFull);
        Assert.True(result.Truncated);
        Assert.Equal(2, result.RowCount);
        Assert.Equal("Id,Name\r\n1,ab\r\n2,cd\r\n", result.Csv);
    }

    [Fact]
    public void TryAddRow_AfterTheLimitWasReached_RejectsEvenASmallerRow()
    {
        // Arrange
        ResultSetBuilder builder = new ResultSetBuilder(IdAndName, 21, 100);
        builder.TryAddRow(new ArrayRow(1, "ab"));
        builder.TryAddRow(new ArrayRow(2, "cd"));
        builder.TryAddRow(new ArrayRow(3, "una fila demasiado larga"));

        // Act
        bool small = builder.TryAddRow(new ArrayRow(4, string.Empty));

        // Assert
        Assert.False(small);
        Assert.Equal(2, builder.Build().RowCount);
    }

    [Fact]
    public void TryAddRow_FirstRowLargerThanTheLimit_ReturnsHeaderOnlyAndTruncated()
    {
        // Arrange
        ResultSetBuilder builder = new ResultSetBuilder(IdAndName, 20, 100);

        // Act
        bool added = builder.TryAddRow(new ArrayRow(1, new string('x', 50)));
        ResultSet result = builder.Build();

        // Assert
        Assert.False(added);
        Assert.Equal(0, result.RowCount);
        Assert.True(result.Truncated);
        Assert.Equal("Id,Name\r\n", result.Csv);
    }

    [Fact]
    public void TryAddRow_MultiByteCharacters_AreCountedInUtf8Bytes()
    {
        // Arrange
        // "ñ" son 2 bytes: la fila "1,ññ\r\n" ocupa 8 bytes, no 6. Con límite 9 + 7 = 16 no cabe.
        ResultSetBuilder builder = new ResultSetBuilder(IdAndName, 16, 100);

        // Act
        bool added = builder.TryAddRow(new ArrayRow(1, "ññ"));

        // Assert
        Assert.False(added);
    }

    [Fact]
    public void TryAddRow_CellLongerThanTheCellLimit_IsTruncatedBeforeCountingBytes()
    {
        // Arrange
        ResultSetBuilder builder = new ResultSetBuilder(IdAndName, 1000, 16);

        // Act
        builder.TryAddRow(new ArrayRow(1, new string('z', 100)));
        ResultSet result = builder.Build();

        // Assert
        Assert.Equal(new string('z', 16) + "…[truncado: 100 caracteres en total]", result.Rows[0][1].Text);
        Assert.Contains("…[truncado: 100 caracteres en total]", result.Csv, StringComparison.Ordinal);
    }

    [Fact]
    public void MarkTruncated_WhenTheReaderStillHadRows_SetsTheFlagWithoutDroppingRows()
    {
        // Arrange
        ResultSetBuilder builder = new ResultSetBuilder(IdAndName, 1000, 100);
        builder.TryAddRow(new ArrayRow(1, "ab"));

        // Act
        builder.MarkTruncated();
        ResultSet result = builder.Build();

        // Assert
        Assert.True(result.Truncated);
        Assert.Equal(1, result.RowCount);
    }

    [Fact]
    public void Build_TypeSampleRowFromTheSpike_FormatsEveryCellAndQuotesTheCsv()
    {
        // Arrange
        ColumnInfo[] columns =
        [
            new ColumnInfo("big", "bigint"),
            new ColumnInfo("dec", "decimal"),
            new ColumnInfo("dto", "datetimeoffset"),
            new ColumnInfo("txt", "nvarchar"),
            new ColumnInfo("geo", "geography"),
            new ColumnInfo("bin", "varbinary"),
            new ColumnInfo("nul", "int"),
            new ColumnInfo("emp", "nvarchar"),
        ];
        ResultSetBuilder builder = new ResultSetBuilder(columns, 4096, 4000);

        // Act
        builder.TryAddRow(new ArrayRow(
            long.MaxValue,
            System.Data.SqlTypes.SqlDecimal.Parse("1234567890123456789012345678.1234567890"),
            new DateTimeOffset(2026, 12, 25, 20, 10, 0, TimeSpan.FromHours(-5)),
            "a,b \"c\"\nd",
            new UnsupportedValue("geography"),
            new byte[] { 0xDE, 0xAD },
            null,
            string.Empty));
        ResultSet result = builder.Build();

        // Assert
        Assert.Equal(
            "big,dec,dto,txt,geo,bin,nul,emp\r\n"
            + "9223372036854775807,1234567890123456789012345678.1234567890,2026-12-25T20:10:00.0000000-05:00,"
            + "\"a,b \"\"c\"\"\nd\",<tipo no soportado: geography>,0xDEAD,,\"\"\r\n",
            result.Csv);
        Assert.Equal(CellKind.String, result.Rows[0][0].Kind); // bigint como texto
        Assert.Equal(CellKind.Null, result.Rows[0][6].Kind);
    }

    [Fact]
    public void Constructor_InvalidArguments_Throw()
    {
        // Act
        Exception? nullColumns = Record.Exception(static () => new ResultSetBuilder(null!, 10, 10));
        Exception? zeroBytes = Record.Exception(static () => new ResultSetBuilder(IdAndName, 0, 10));
        Exception? zeroChars = Record.Exception(static () => new ResultSetBuilder(IdAndName, 10, 0));

        // Assert
        Assert.IsType<ArgumentNullException>(nullColumns);
        Assert.IsType<ArgumentOutOfRangeException>(zeroBytes);
        Assert.IsType<ArgumentOutOfRangeException>(zeroChars);
    }

    [Fact]
    public void TryAddRow_NullRow_ThrowsArgumentNullException()
    {
        // Arrange
        ResultSetBuilder builder = new ResultSetBuilder(IdAndName, 1000, 100);

        // Act
        Exception? exception = Record.Exception(() => builder.TryAddRow(null!));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }
}
