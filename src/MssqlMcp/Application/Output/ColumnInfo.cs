namespace MssqlMcp.Application.Output;

// Type es el nombre del tipo de SQL Server (int, nvarchar, datetimeoffset...).
internal sealed record ColumnInfo(string Name, string Type);
