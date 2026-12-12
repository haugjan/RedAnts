using System.Security.Cryptography;
using System.Text;

namespace RedAnts.Ticketing.Domain.Admission;

public sealed record PartnerTicketCode(string Hash)
{
    public const int HashLength = 64;

    public static PartnerTicketCode From(string? scanned)
    {
        var code = (scanned ?? "").Trim();
        ValidationException.ThrowIfBlank(code, nameof(scanned), "Der gescannte Code");
        return new PartnerTicketCode(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(code))));
    }

    public string Reference => Hash[..8].ToUpperInvariant();
}
