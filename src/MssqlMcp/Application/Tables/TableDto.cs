namespace MssqlMcp.Application.Tables;

// Type es TABLE o VIEW. EstimatedRows sale de sys.partitions (una estimación, no un COUNT) y es null en las vistas.
internal sealed record TableDto(string Schema, string Name, string Type, long? EstimatedRows);
