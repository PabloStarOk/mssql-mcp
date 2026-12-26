namespace MssqlMcp.Application.Tables;

/// <summary>
/// Fila tal como sale de las vistas de catálogo, antes de armar el TableDescriptionDto (ver TableDescriptionAssembler).
/// MaxLength está en bytes (como sys.columns.max_length): -1 es MAX y en nchar/nvarchar son 2 bytes por carácter.
/// </summary>
internal sealed record ColumnRow(
    string Name,
    string TypeName,
    int MaxLength,
    int Precision,
    int Scale,
    bool Nullable,
    string? Default,
    bool Identity,
    string? Computed);
