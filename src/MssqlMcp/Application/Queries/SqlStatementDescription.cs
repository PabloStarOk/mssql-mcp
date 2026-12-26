using System.Security.Cryptography;
using System.Text;

namespace MssqlMcp.Application.Queries;

/// <summary>
/// El texto SQL nunca se registra (los literales pueden ser datos sensibles): solo su longitud y una huella.
/// </summary>
internal readonly record struct SqlStatementDescription(int Length, string Sha256Prefix)
{
    private const int PrefixBytes = 4;

    public static SqlStatementDescription Describe(string sql)
    {
        ArgumentNullException.ThrowIfNull(sql);

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(sql));
        return new SqlStatementDescription(sql.Length, Convert.ToHexStringLower(hash.AsSpan(0, PrefixBytes)));
    }
}
