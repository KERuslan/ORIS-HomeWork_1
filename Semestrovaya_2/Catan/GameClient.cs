using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using Catan.Shared;

namespace Catan;

public sealed class GameClient : IDisposable
{
    private readonly TcpClient _client = new();
    private readonly SemaphoreSlim _lock = new(1, 1);
    private SslStream? _stream;
    public event Action<Message>? Received;

    public async Task ConnectAsync(string host, string code, string name, string? token)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await _client.ConnectAsync(host, 4910, timeout.Token);
        _stream = new SslStream(_client.GetStream(), false, (_, cert, _, _) =>
            cert != null && cert.GetCertHashString(HashAlgorithmName.SHA256)[..12].Equals(code, StringComparison.OrdinalIgnoreCase));
        await _stream.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = "Catan" }, timeout.Token);
        await SendAsync(new Message("Join", Text: name, Token: token));
        var answer = await Protocol.ReadAsync(_stream, timeout.Token);
        if (answer.Type != "State") throw new InvalidOperationException(answer.Text);
        Received?.Invoke(answer);
        _ = ReceiveAsync();
    }

    public async Task SendAsync(Message message)
    {
        await _lock.WaitAsync();
        try { await _stream!.WriteAsync(Protocol.Pack(message)); }
        finally { _lock.Release(); }
    }

    private async Task ReceiveAsync()
    {
        try
        {
            while (true) Received?.Invoke(await Protocol.ReadAsync(_stream!));
        }
        catch (Exception ex)
        {
            Received?.Invoke(new Message("Closed", Text: ex.Message));
        }
    }

    public void Dispose()
    {
        _client.Dispose();
        _stream?.Dispose();
    }
}
