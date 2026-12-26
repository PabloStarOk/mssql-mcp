namespace MssqlMcp.Application.Common.Security;

/// <summary>
/// Lo que la sonda de permisos encontró para el login en la base de datos actual.
/// </summary>
internal sealed record LoginPermissions(bool IsSysAdmin, bool IsDbOwner, IReadOnlyList<string> WritePermissions);
