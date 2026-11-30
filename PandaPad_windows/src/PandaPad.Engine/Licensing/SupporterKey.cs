using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PandaPad.Engine.Licensing;

/// <summary>Who a supporter key was made for.</summary>
public sealed record SupporterInfo(string Name, DateOnly Issued);

/// <summary>
/// Supporter keys: a thank-you for a donation that unlocks Pro in the official build.
/// A key is "PP1-&lt;data&gt;.&lt;signature&gt;": the data (name and date) signed with the
/// maintainer's private key (ECDSA P-256). The app checks it offline with the public key;
/// without the private key nobody can make a key that passes. The private key is never in the
/// repository (see tools/PandaPad.KeyGen).
/// </summary>
public static class SupporterKey
{
    private const string Prefix = "PP1-";

    /// <summary>The supporter's name and the key's date, or null if the key isn't valid.</summary>
    public static SupporterInfo? Verify(string? key, string publicKeyBase64)
    {
        var text = string.Concat((key ?? "").Where(c => !char.IsWhiteSpace(c)));
        if (!text.StartsWith(Prefix, StringComparison.Ordinal) || text.Length > 1000) return null;
        var parts = text[Prefix.Length..].Split('.');
        if (parts.Length != 2) return null;
        try
        {
            var data = FromBase64Url(parts[0]);
            var signature = FromBase64Url(parts[1]);
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKeyBase64), out _);
            if (!ecdsa.VerifyData(data, signature, HashAlgorithmName.SHA256)) return null;
            var payload = JsonSerializer.Deserialize<Payload>(data);
            return payload is { Name.Length: > 0 } && DateOnly.TryParse(payload.Date, out var issued)
                ? new SupporterInfo(payload.Name, issued)
                : null;
        }
        catch (Exception e) when (e is FormatException or CryptographicException or JsonException)
        {
            return null;
        }
    }

    /// <summary>Makes a key for <paramref name="name"/> (used by the key generator, with the private key).</summary>
    public static string Issue(string name, DateOnly issued, ECDsa privateKey)
    {
        var data = JsonSerializer.SerializeToUtf8Bytes(new Payload { Name = name.Trim(), Date = issued.ToString("yyyy-MM-dd") });
        var signature = privateKey.SignData(data, HashAlgorithmName.SHA256);
        return Prefix + ToBase64Url(data) + "." + ToBase64Url(signature);
    }

    private static string ToBase64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] FromBase64Url(string text)
    {
        var base64 = text.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '='));
    }

    private sealed class Payload
    {
        [JsonPropertyName("n")]
        public string Name { get; set; } = "";

        [JsonPropertyName("d")]
        public string Date { get; set; } = "";
    }
}
