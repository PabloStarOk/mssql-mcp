namespace MssqlMcp.Application.Common.Output;

internal sealed record ResultSet(
    IReadOnlyList<ColumnInfo> Columns,
    IReadOnlyList<IReadOnlyList<FormattedCell>> Rows,
    string Csv,
    bool Truncated)
{
    public int RowCount => Rows.Count;
}
