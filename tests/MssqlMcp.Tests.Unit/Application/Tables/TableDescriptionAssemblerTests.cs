using MssqlMcp.Application.Tables;

namespace MssqlMcp.Tests.Unit.Application.Tables;

public class TableDescriptionAssemblerTests
{
    [Fact]
    public void Assemble_Columns_MapTypeAndFlags()
    {
        // Arrange
        ColumnRow[] columns =
        [
            new ColumnRow("Id", "int", 4, 10, 0, false, null, true, null),
            new ColumnRow("Name", "nvarchar", 200, 0, 0, true, "(N'x')", false, null),
            new ColumnRow("Total", "decimal", 9, 20, 3, true, null, false, "([Price]*[Qty])"),
        ];

        // Act
        TableDescriptionDto description = Assemble(columns: columns);

        // Assert
        Assert.Equal("sales", description.Schema);
        Assert.Equal("Orders", description.Name);
        Assert.Equal("TABLE", description.Type);
        Assert.Equal(new ColumnDto("Id", "int", false, null, true, null), description.Columns[0]);
        Assert.Equal(new ColumnDto("Name", "nvarchar(100)", true, "(N'x')", false, null), description.Columns[1]);
        Assert.Equal(new ColumnDto("Total", "decimal(20,3)", true, null, false, "([Price]*[Qty])"), description.Columns[2]);
    }

    [Fact]
    public void Assemble_NoMetadata_ReturnsEmptyListsAndNoPrimaryKey()
    {
        // Act
        TableDescriptionDto description = Assemble();

        // Assert
        Assert.Empty(description.Columns);
        Assert.Null(description.PrimaryKey);
        Assert.Empty(description.ForeignKeys);
        Assert.Empty(description.Indexes);
    }

    [Fact]
    public void Assemble_CompositePrimaryKey_KeepsTheColumnOrderAndIgnoresTheDirection()
    {
        // Arrange
        IndexColumnRow[] indexColumns =
        [
            new IndexColumnRow(1, "PK_Parent", "CLUSTERED", true, true, null, "A", false, false),
            new IndexColumnRow(1, "PK_Parent", "CLUSTERED", true, true, null, "B", false, true),
        ];

        // Act
        TableDescriptionDto description = Assemble(indexColumns: indexColumns);

        // Assert
        Assert.NotNull(description.PrimaryKey);
        Assert.Equal("PK_Parent", description.PrimaryKey.Name);
        Assert.Equal(["A", "B"], description.PrimaryKey.Columns);
        IndexDto index = Assert.Single(description.Indexes);
        Assert.Equal(["A", "B DESC"], index.Columns);
        Assert.True(index.PrimaryKey);
    }

    [Fact]
    public void Assemble_SeveralIndexes_GroupsTheirColumnsAndSeparatesIncludedOnes()
    {
        // Arrange
        IndexColumnRow[] indexColumns =
        [
            new IndexColumnRow(1, "PK", "CLUSTERED", true, true, null, "Id", false, false),
            new IndexColumnRow(2, "IX_Filtered", "NONCLUSTERED", false, false, "([Qty]>(0))", "Qty", false, true),
            new IndexColumnRow(2, "IX_Filtered", "NONCLUSTERED", false, false, "([Qty]>(0))", "Price", false, false),
            new IndexColumnRow(2, "IX_Filtered", "NONCLUSTERED", false, false, "([Qty]>(0))", "Notes", true, false),
        ];

        // Act
        TableDescriptionDto description = Assemble(indexColumns: indexColumns);

        // Assert
        Assert.Equal(2, description.Indexes.Count);
        IndexDto filtered = description.Indexes[1];
        Assert.Equal("IX_Filtered", filtered.Name);
        Assert.False(filtered.Unique);
        Assert.False(filtered.PrimaryKey);
        Assert.Equal(["Qty DESC", "Price"], filtered.Columns);
        Assert.Equal(["Notes"], filtered.IncludedColumns);
        Assert.Equal("([Qty]>(0))", filtered.Filter);
        Assert.Null(description.Indexes[0].Filter);
    }

    [Fact]
    public void Assemble_IndexWithoutPrimaryKeyFlag_LeavesThePrimaryKeyNull()
    {
        // Arrange
        IndexColumnRow[] indexColumns = [new IndexColumnRow(2, "IX", "NONCLUSTERED", false, false, null, "A", false, false)];

        // Act
        TableDescriptionDto description = Assemble(indexColumns: indexColumns);

        // Assert
        Assert.Null(description.PrimaryKey);
    }

    [Fact]
    public void Assemble_ForeignKeys_GroupTheColumnPairsOfEachKey()
    {
        // Arrange
        ForeignKeyColumnRow[] foreignKeys =
        [
            new ForeignKeyColumnRow(100, "FK_Child_Parent", "A", "dbo", "Parent", "A", "CASCADE", "NO_ACTION"),
            new ForeignKeyColumnRow(100, "FK_Child_Parent", "B", "dbo", "Parent", "B", "CASCADE", "NO_ACTION"),
            new ForeignKeyColumnRow(101, "FK_Child_Other", "OtherId", "ref", "Other", "Id", "SET_NULL", "NO_ACTION"),
        ];

        // Act
        TableDescriptionDto description = Assemble(foreignKeyColumns: foreignKeys);

        // Assert
        Assert.Equal(2, description.ForeignKeys.Count);
        ForeignKeyDto composite = description.ForeignKeys[0];
        Assert.Equal("FK_Child_Parent", composite.Name);
        Assert.Equal(["A", "B"], composite.Columns);
        Assert.Equal("dbo", composite.ReferencedSchema);
        Assert.Equal("Parent", composite.ReferencedTable);
        Assert.Equal(["A", "B"], composite.ReferencedColumns);
        Assert.Equal("CASCADE", composite.OnDelete);
        ForeignKeyDto single = description.ForeignKeys[1];
        Assert.Equal("ref", single.ReferencedSchema);
        Assert.Equal(["OtherId"], single.Columns);
        Assert.Equal("SET_NULL", single.OnDelete);
    }

    private static TableDescriptionDto Assemble(
        ColumnRow[]? columns = null,
        IndexColumnRow[]? indexColumns = null,
        ForeignKeyColumnRow[]? foreignKeyColumns = null)
    {
        return TableDescriptionAssembler.Assemble("sales", "Orders", "TABLE", columns ?? [], indexColumns ?? [], foreignKeyColumns ?? []);
    }
}
