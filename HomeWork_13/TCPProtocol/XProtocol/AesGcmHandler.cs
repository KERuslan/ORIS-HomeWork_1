using System.Security.Cryptography;

namespace XProtocol;

public static class AesGcmHandler
{
    private static AesGcm Create(string password, byte[] salt)
    {
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100000, HashAlgorithmName.SHA256, 32);
        return new AesGcm(key, 16);
    }

    public static byte[] Encrypt(byte[] data, string passPhrase)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var tag = new byte[16];
        var result = new byte[data.Length];
        using var aes = Create(passPhrase, salt);
        aes.Encrypt(nonce, data, result, tag);
        return [..salt, ..nonce, ..tag, ..result];
    }

    public static byte[] Decrypt(byte[] data, string passPhrase)
    {
        if (data.Length < 44) throw new InvalidDataException();
        using var aes = Create(passPhrase, data[..16]);
        var result = new byte[data.Length - 44];
        aes.Decrypt(data[16..28], data[44..], data[28..44], result);
        return result;
    }
}
