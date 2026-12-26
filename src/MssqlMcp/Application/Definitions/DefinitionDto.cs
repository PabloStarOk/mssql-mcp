namespace MssqlMcp.Application.Definitions;

/// <summary>
/// Type es VIEW, PROCEDURE, FUNCTION o TRIGGER. Definition es el texto T-SQL, recortado al límite de la respuesta si
/// Truncated es true; TotalChars es la longitud del texto completo.
/// </summary>
internal sealed record DefinitionDto(string Schema, string Name, string Type, string Definition, bool Truncated, int TotalChars);
