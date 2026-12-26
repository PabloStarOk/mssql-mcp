namespace MssqlMcp.Application.Tables;

/// <summary>
/// Type es TABLE o VIEW. En una vista no hay clave primaria, claves foráneas ni índices (salvo una vista indexada).
/// </summary>
internal sealed record TableDescriptionDto(
    string Schema,
    string Name,
    string Type,
    IReadOnlyList<ColumnDto> Columns,
    PrimaryKeyDto? PrimaryKey,
    IReadOnlyList<ForeignKeyDto> ForeignKeys,
    IReadOnlyList<IndexDto> Indexes);
