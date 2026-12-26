namespace MssqlMcp.Application.Tables;

// Type es TABLE o VIEW. En una vista no hay clave primaria, claves foráneas ni índices (salvo una vista indexada).
internal sealed record TableDescriptionDto(
    string Schema,
    string Name,
    string Type,
    IReadOnlyList<ColumnDto> Columns,
    PrimaryKeyDto? PrimaryKey,
    IReadOnlyList<ForeignKeyDto> ForeignKeys,
    IReadOnlyList<IndexDto> Indexes);
