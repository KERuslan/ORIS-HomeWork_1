using System.Net.Sockets;

namespace DotAndGame.Services;

public sealed class TcpChatClient : IDisposable
{
    private readonly TcpClient _client = new();
    private readonly SemaphoreSlim _lock = new(1);
    private StreamWriter? _writer;
    public event Action<string>? MessageReceived;
    public event Action? Disconnected;

    public async Task ConnectAsync(string host, int port, string name)
    {
        await _client.ConnectAsync(host, port);
        var stream = _client.GetStream();
        _writer = new StreamWriter(stream) { AutoFlush = true };
        await SendMessageAsync(name);
        _ = ReceiveAsync(stream);
    }

    public async Task SendMessageAsync(string message)
    {
        if (_writer == null) throw new InvalidOperationException("Нет соединения");
        await _lock.WaitAsync();
        try
        {
            await _writer.WriteLineAsync(message);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task ReceiveAsync(NetworkStream stream)
    {
        using var reader = new StreamReader(stream);
        try
        {
            while (await reader.ReadLineAsync() is { } line)
            {
                MessageReceived?.Invoke(line);
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException) { }
        finally
        {
            Dispose();
            Disconnected?.Invoke();
        }
    }

    public void Dispose() => _client.Dispose();
}
