namespace MssqlMcp.Application.Common.Output;

/// <summary>
/// Fila formada por valores ya en memoria (resultado de una lectura de metadatos, por ejemplo).
/// </summary>
internal sealed class RowValues(params object?[] values) : IColumnValueSource
{
    public object? GetValue(int ordinal)
    {
        return values[ordinal];
    }
}
