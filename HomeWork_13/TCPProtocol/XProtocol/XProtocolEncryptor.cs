namespace XProtocol;

public static class XProtocolEncryptor
{
    private const string Key = "2e985f930";

    public static byte[] Encrypt(byte[] data) => AesGcmHandler.Encrypt(data, Key);

    public static byte[] Decrypt(byte[] data) => AesGcmHandler.Decrypt(data, Key);
}
