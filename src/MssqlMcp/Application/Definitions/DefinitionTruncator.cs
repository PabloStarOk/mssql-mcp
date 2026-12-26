using System.Text;

namespace MssqlMcp.Application.Definitions;

/// <summary>
/// Recorta el texto de una definición para que ocupe como máximo maxBytes en UTF-8, igual que el límite de las tablas.
/// </summary>
internal static class DefinitionTruncator
{
    public static DefinitionDto Fit(DefinitionDto definition, int maxBytes)
    {
        string text = definition.Definition;
        if (Encoding.UTF8.GetByteCount(text) <= maxBytes)
        {
            return definition;
        }

        // Búsqueda binaria de la mayor longitud que cabe: los bytes nunca disminuyen al agregar caracteres.
        int low = 0;
        int high = text.Length;
        while (low < high)
        {
            int middle = low + ((high - low + 1) / 2);
            if (Encoding.UTF8.GetByteCount(text.AsSpan(0, middle)) <= maxBytes)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        // No partir un par sustituto (emoji): quedaría texto inválido.
        if (low > 0 && char.IsHighSurrogate(text[low - 1]))
        {
            low--;
        }

        return definition with { Definition = text[..low], Truncated = true };
    }
}
