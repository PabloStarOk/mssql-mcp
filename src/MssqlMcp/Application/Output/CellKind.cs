namespace MssqlMcp.Application.Output;

// Cómo se representa la celda en JSON; en CSV siempre se usa su texto.
internal enum CellKind
{
    Null,
    String,
    Number,
    Boolean,
}
