namespace MssqlMcp.Application.Common.Output;

/// <summary>
/// La infraestructura lo entrega en lugar del valor cuando el tipo no se puede leer (geography, geometry, hierarchyid).
/// </summary>
internal sealed record UnsupportedValue(string TypeName);
