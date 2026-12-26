using System.Text.Json;

using MssqlMcp.Application.Common.Output;

namespace MssqlMcp.Server.Common.Responses;

/// <summary>
/// Forma del structuredContent de las herramientas que devuelven una tabla. Solo describe el esquema que se publica en
/// tools/list: el JSON real lo escribe ToolResponse celda a celda, con el tipo de cada una (número, booleano, texto, null).
/// </summary>
internal sealed record TabularOutput(
    IReadOnlyList<ColumnInfo> Columns,
    IReadOnlyList<IReadOnlyList<JsonElement>> Rows,
    int RowCount,
    bool Truncated,
    long ElapsedMs);
