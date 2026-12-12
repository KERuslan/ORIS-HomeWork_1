using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace Catan.Core;
public sealed record Session(string Token, string Csrf, string? Login, DateTime Expires);
public sealed class Sessions
{
    readonly ConcurrentDictionary<string, Session> items = new();
    public Session Get(string? token)
    {
        if (token != null && items.TryGetValue(token, out var s) && s.Expires > DateTime.UtcNow)
            return s;
        foreach (var pair in items)
            if (pair.Value.Expires < DateTime.UtcNow)
                items.TryRemove(pair.Key, out _);
        var n = new Session(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)), Convert.ToHexString(RandomNumberGenerator.GetBytes(32)), null, DateTime.UtcNow.AddHours(8));
        items[n.Token] = n;
        return n;
    }

    public Session Login(Session old, string login)
    {
        items.TryRemove(old.Token, out _);
        var n = Get(null)with
        {
            Login = login
        };
        items[n.Token] = n;
        return n;
    }

    public void Remove(string token) => items.TryRemove(token, out _);
    // derive a salted password hash
    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 210000, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
    }

    public static bool Verify(string password, string encoded)
    {
        try
        {
            var p = encoded.Split(':');
            return CryptographicOperations.FixedTimeEquals(Convert.FromBase64String(p[1]), Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(p[0]), 210000, HashAlgorithmName.SHA256, 32));
        }
        catch
        {
            return false;
        }
    }
}
