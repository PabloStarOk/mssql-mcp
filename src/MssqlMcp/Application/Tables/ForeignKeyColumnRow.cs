namespace MssqlMcp.Application.Tables;

/// <summary>
/// Fila tal como sale de las vistas de catálogo, antes de armar el TableDescriptionDto (ver TableDescriptionAssembler).
/// Una fila por pareja de columnas de una clave foránea; las de una misma clave vienen seguidas y en orden.
/// </summary>
internal sealed record ForeignKeyColumnRow(
    int ForeignKeyId,
    string Name,
    string ColumnName,
    string ReferencedSchema,
    string ReferencedTable,
    string ReferencedColumnName,
    string OnDelete,
    string OnUpdate);
