namespace MssqlMcp.Application.Output;

// Fila formada por valores ya en memoria (resultado de una lectura de metadatos, por ejemplo).
internal sealed class RowValues(params object?[] values) : IColumnValueSource
{
    public object? GetValue(int ordinal)
    {
        return values[ordinal];
    }
}
