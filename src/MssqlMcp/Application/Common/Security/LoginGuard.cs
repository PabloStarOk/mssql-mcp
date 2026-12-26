using MssqlMcp.Application.Common.Results;

namespace MssqlMcp.Application.Common.Security;

/// <summary>
/// Falla cerrado: un login con cualquier permiso de escritura no se acepta. Sin opción para saltarse la comprobación.
/// </summary>
internal static class LoginGuard
{
    public static Result Evaluate(LoginPermissions permissions)
    {
        ArgumentNullException.ThrowIfNull(permissions);

        List<string> findings = [];

        if (permissions.IsSysAdmin)
        {
            findings.Add("sysadmin");
        }

        if (permissions.IsDbOwner)
        {
            findings.Add("db_owner");
        }

        findings.AddRange(permissions.WritePermissions.Order(StringComparer.Ordinal));

        return findings.Count == 0 ? Result.Success : SecurityErrors.LoginCanWrite(findings);
    }
}
