namespace MssqlMcp.Application.Tables;

// Fila tal como sale de las vistas de catálogo, antes de armar el TableDescriptionDto (ver TableDescriptionAssembler).
// Una fila por columna de un índice. Las filas de un mismo índice vienen seguidas y en el orden de la clave.
internal sealed record IndexColumnRow(
    int IndexId,
    string IndexName,
    string IndexType,
    bool Unique,
    bool PrimaryKey,
    string? Filter,
    string ColumnName,
    bool Included,
    bool Descending);
