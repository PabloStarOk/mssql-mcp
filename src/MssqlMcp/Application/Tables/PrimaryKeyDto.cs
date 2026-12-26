namespace MssqlMcp.Application.Tables;

internal sealed record PrimaryKeyDto(string Name, IReadOnlyList<string> Columns);
