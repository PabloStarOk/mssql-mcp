using MssqlMcp.Application.Output;

namespace MssqlMcp.Tests.Unit.Application.Output;

// Fila en memoria para probar el formato sin SqlDataReader.
internal sealed class ArrayRow : IColumnValueSource
{
    private readonly object?[] _values;

    public ArrayRow(params object?[] values)
    {
        _values = values;
    }

    public object? GetValue(int ordinal)
    {
        return _values[ordinal];
    }
}
