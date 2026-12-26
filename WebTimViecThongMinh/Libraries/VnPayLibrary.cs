using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace WebTimViecThongMinh.Libraries;

public static class VnPayLibrary
{
    public static string Encode(IEnumerable<KeyValuePair<string, string>> fields) =>
        string.Join("&", fields.Where(p => !string.IsNullOrEmpty(p.Value))
            .OrderBy(p => p.Key, StringComparer.Ordinal)
            .Select(p => $"{WebUtility.UrlEncode(p.Key)}={WebUtility.UrlEncode(p.Value)}"));

    private static byte[] Sign(string data, string secret) =>
        HMACSHA512.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(data));

    public static string Signature(string data, string secret) =>
        Convert.ToHexString(Sign(data, secret)).ToLowerInvariant();

    public static bool Matches(string data, string secret, string? hash) =>
        !string.IsNullOrWhiteSpace(secret) && hash is { Length: 128 } && hash.All(Uri.IsHexDigit) &&
        CryptographicOperations.FixedTimeEquals(Sign(data, secret), Convert.FromHexString(hash));

    public static string CreateRequestUrl(string endpoint, Dictionary<string, string> fields, string secret)
    {
        var data = Encode(fields);
        return $"{endpoint}?{data}&vnp_SecureHash={Signature(data, secret)}";
    }

    public static Dictionary<string, string>? Verify(IQueryCollection query, string secret)
    {
        if (string.IsNullOrWhiteSpace(secret)) return null;
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in query)
        {
            if (!key.StartsWith("vnp_", StringComparison.Ordinal)) continue;
            if (value.Count != 1) return null;
            fields.Add(key, value.ToString());
        }
        fields.Remove("vnp_SecureHashType");
        return fields.Remove("vnp_SecureHash", out var hash) && Matches(Encode(fields), secret, hash)
            ? fields : null;
    }
}
