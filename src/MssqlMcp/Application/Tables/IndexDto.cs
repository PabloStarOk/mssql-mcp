namespace MssqlMcp.Application.Tables;

/// <summary>
/// Columns son las columnas de la clave (con " DESC" si el orden es descendente); IncludedColumns, las de INCLUDE.
/// Type es el de SQL Server: CLUSTERED, NONCLUSTERED, CLUSTERED COLUMNSTORE, XML, SPATIAL... Filter es la definición de un índice filtrado.
/// </summary>
internal sealed record IndexDto(
    string Name,
    string Type,
    bool Unique,
    bool PrimaryKey,
    IReadOnlyList<string> Columns,
    IReadOnlyList<string> IncludedColumns,
    string? Filter);
