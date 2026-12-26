namespace MssqlMcp.Application.Tables;

/// <summary>
/// Type es TABLE o VIEW. EstimatedRows sale de sys.partitions (una estimación, no un COUNT) y es null en las vistas.
/// </summary>
internal sealed record TableDto(string Schema, string Name, string Type, long? EstimatedRows);
