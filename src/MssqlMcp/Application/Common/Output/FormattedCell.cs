namespace MssqlMcp.Application.Common.Output;

internal readonly record struct FormattedCell(CellKind Kind, string? Text)
{
    public static readonly FormattedCell Null = new FormattedCell(CellKind.Null, null);

    public static FormattedCell OfString(string text)
    {
        return new FormattedCell(CellKind.String, text);
    }

    public static FormattedCell OfNumber(string text)
    {
        return new FormattedCell(CellKind.Number, text);
    }

    public static FormattedCell OfBoolean(bool value)
    {
        return new FormattedCell(CellKind.Boolean, value ? "true" : "false");
    }
}
