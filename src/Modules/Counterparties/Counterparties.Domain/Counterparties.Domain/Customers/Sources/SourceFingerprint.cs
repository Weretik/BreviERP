using System.Security.Cryptography;
using System.Text;

namespace Counterparties.Domain.Customers.Sources;

/// <summary>
/// What the KeepinCRM sync last wrote into a client or a contact (CP-002 R-04): a hash of those values. When the values
/// in Brevi no longer give the same hash, somebody changed them in Brevi.
/// </summary>
public readonly record struct SourceFingerprint(string Value)
{
    public static SourceFingerprint Of(params string?[] parts) =>
        new(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\u001f', parts.Select(x => x ?? ""))))));
}
