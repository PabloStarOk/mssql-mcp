namespace MssqlMcp.Application.Common.Output;

/// <summary>
/// Type es el nombre del tipo de SQL Server (int, nvarchar, datetimeoffset...).
/// </summary>
internal sealed record ColumnInfo(string Name, string Type);
