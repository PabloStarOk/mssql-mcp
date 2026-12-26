namespace MssqlMcp.Application.Common.Output;

/// <summary>
/// Cómo se representa la celda en JSON; en CSV siempre se usa su texto.
/// </summary>
internal enum CellKind
{
    Null,
    String,
    Number,
    Boolean,
}
