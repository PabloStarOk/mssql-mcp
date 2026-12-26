using System.Text;

namespace MssqlMcp.Application.Common.Output;

/// <summary>
/// Acumula filas hasta el límite de bytes. El límite mide el CSV (lo que lee el modelo) en UTF-8;
/// structuredContent lleva las mismas filas, así que un cliente que reenvíe ambos canales duplica ese coste.
/// </summary>
internal sealed class ResultSetBuilder
{
    private readonly IReadOnlyList<ColumnInfo> _columns;
    private readonly int _maxResponseBytes;
    private readonly int _maxCellChars;
    private readonly StringBuilder _csv = new StringBuilder();
    private readonly List<IReadOnlyList<FormattedCell>> _rows = [];
    private int _bytes;
    private bool _truncated;

    public ResultSetBuilder(IReadOnlyList<ColumnInfo> columns, int maxResponseBytes, int maxCellChars)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxResponseBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCellChars);

        _columns = columns;
        _maxResponseBytes = maxResponseBytes;
        _maxCellChars = maxCellChars;

        // La cabecera siempre se escribe: sin ella un resultado vacío no diría qué columnas tenía.
        CsvWriter.AppendRecord(_csv, columns.Select(column => (string?)column.Name));
        _bytes = Encoding.UTF8.GetByteCount(_csv.ToString());
    }

    public bool IsFull => _truncated;

    /// <summary>
    /// false = la fila no cabe: el resultado queda truncado y no se aceptan más filas.
    /// </summary>
    public bool TryAddRow(IColumnValueSource row)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (_truncated)
        {
            return false;
        }

        FormattedCell[] cells = new FormattedCell[_columns.Count];
        for (int ordinal = 0; ordinal < cells.Length; ordinal++)
        {
            cells[ordinal] = CellFormatter.Format(row.GetValue(ordinal), _maxCellChars);
        }

        StringBuilder record = new StringBuilder();
        CsvWriter.AppendRecord(record, cells.Select(cell => cell.Text));
        string text = record.ToString();
        int size = Encoding.UTF8.GetByteCount(text);

        if (_bytes + size > _maxResponseBytes)
        {
            _truncated = true;
            return false;
        }

        _csv.Append(text);
        _bytes += size;
        _rows.Add(cells);
        return true;
    }

    /// <summary>
    /// Se llama cuando el lector tiene más filas que las aceptadas (la lectura se detiene por otro motivo).
    /// </summary>
    public void MarkTruncated()
    {
        _truncated = true;
    }

    public ResultSet Build()
    {
        return new ResultSet(_columns, _rows, _csv.ToString(), _truncated);
    }
}
