namespace MssqlMcp.Application.Tables;

/// <summary>
/// Arma el TableDescriptionDto con las filas planas de las vistas de catálogo: agrupa las columnas de cada índice y de
/// cada clave foránea. No toca la base de datos, por eso se prueba por separado de la consulta.
/// </summary>
internal static class TableDescriptionAssembler
{
    private const string DescendingSuffix = " DESC";

    public static TableDescriptionDto Assemble(
        string schema,
        string name,
        string type,
        IReadOnlyList<ColumnRow> columns,
        IReadOnlyList<IndexColumnRow> indexColumns,
        IReadOnlyList<ForeignKeyColumnRow> foreignKeyColumns)
    {
        List<ColumnDto> columnDtos = columns
            .Select(column => new ColumnDto(
                column.Name,
                SqlTypeName.Format(column.TypeName, column.MaxLength, column.Precision, column.Scale),
                column.Nullable,
                column.Default,
                column.Identity,
                column.Computed))
            .ToList();

        List<IndexDto> indexes = indexColumns
            .GroupBy(row => row.IndexId)
            .Select(CreateIndex)
            .ToList();

        return new TableDescriptionDto(
            schema,
            name,
            type,
            columnDtos,
            CreatePrimaryKey(indexColumns),
            foreignKeyColumns.GroupBy(row => row.ForeignKeyId).Select(CreateForeignKey).ToList(),
            indexes);
    }

    private static IndexDto CreateIndex(IGrouping<int, IndexColumnRow> rows)
    {
        IndexColumnRow first = rows.First();

        return new IndexDto(
            first.IndexName,
            first.IndexType,
            first.Unique,
            first.PrimaryKey,
            rows.Where(row => !row.Included).Select(row => row.Descending ? row.ColumnName + DescendingSuffix : row.ColumnName).ToList(),
            rows.Where(row => row.Included).Select(row => row.ColumnName).ToList(),
            first.Filter);
    }

    /// <summary>
    /// La clave primaria es el índice que la respalda: su nombre es el de la restricción.
    /// </summary>
    private static PrimaryKeyDto? CreatePrimaryKey(IReadOnlyList<IndexColumnRow> indexColumns)
    {
        List<IndexColumnRow> keyRows = indexColumns.Where(row => row.PrimaryKey && !row.Included).ToList();

        return keyRows.Count == 0 ? null : new PrimaryKeyDto(keyRows[0].IndexName, keyRows.Select(row => row.ColumnName).ToList());
    }

    private static ForeignKeyDto CreateForeignKey(IGrouping<int, ForeignKeyColumnRow> rows)
    {
        ForeignKeyColumnRow first = rows.First();

        return new ForeignKeyDto(
            first.Name,
            rows.Select(row => row.ColumnName).ToList(),
            first.ReferencedSchema,
            first.ReferencedTable,
            rows.Select(row => row.ReferencedColumnName).ToList(),
            first.OnDelete,
            first.OnUpdate);
    }
}
