namespace MssqlMcp.Application.Output;

// La infraestructura lo entrega en lugar del valor cuando el tipo no se puede leer (geography, geometry, hierarchyid).
internal sealed record UnsupportedValue(string TypeName);
