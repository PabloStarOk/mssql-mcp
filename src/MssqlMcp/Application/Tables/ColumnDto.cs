namespace MssqlMcp.Application.Tables;

/// <summary>
/// Type es el tipo completo como se escribe en T-SQL (nvarchar(100), decimal(18,2), varchar(max)).
/// Default es la definición de la restricción DEFAULT y Computed la fórmula de una columna calculada (null si no aplica).
/// </summary>
internal sealed record ColumnDto(string Name, string Type, bool Nullable, string? Default, bool Identity, string? Computed);
