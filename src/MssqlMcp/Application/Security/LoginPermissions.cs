namespace MssqlMcp.Application.Security;

// Lo que la sonda de permisos encontró para el login en la base de datos actual.
internal sealed record LoginPermissions(bool IsSysAdmin, bool IsDbOwner, IReadOnlyList<string> WritePermissions);
