namespace MssqlMcp.Application.Tables;

/// <summary>
/// OnDelete y OnUpdate son la acción referencial de SQL Server: NO_ACTION, CASCADE, SET_NULL o SET_DEFAULT.
/// </summary>
internal sealed record ForeignKeyDto(
    string Name,
    IReadOnlyList<string> Columns,
    string ReferencedSchema,
    string ReferencedTable,
    IReadOnlyList<string> ReferencedColumns,
    string OnDelete,
    string OnUpdate);
