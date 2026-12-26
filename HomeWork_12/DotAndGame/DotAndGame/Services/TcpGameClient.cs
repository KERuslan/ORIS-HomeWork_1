using System.Net.Sockets;
using DotAndGame.Shared;
using System.Text.Json;

namespace DotAndGame.Services;

public sealed class TcpGameClient : IDisposable
{
    private readonly TcpClient _client = new();
    private readonly SemaphoreSlim _lock = new(1);
    private StreamWriter? _writer;
    public event Action<GameMessage>? MessageReceived;
    public event Action? Disconnected;

    public async Task ConnectAsync(string host, int port, string name)
    {
        await _client.ConnectAsync(host, port);
        var stream = _client.GetStream();
        _writer = new StreamWriter(stream) { AutoFlush = true };
        await SendMessageAsync(new GameMessage { Type = "Join", Name = name });
        _ = ReceiveAsync(stream);
    }

    public Task SendPointAsync(float x, float y) =>
        SendMessageAsync(new GameMessage { Type = "PlacePoint", X = x, Y = y });

    private async Task SendMessageAsync(GameMessage message)
    {
        if (_writer == null) throw new InvalidOperationException("Нет соединения");
        await _lock.WaitAsync();
        try
        {
            await _writer.WriteLineAsync(JsonSerializer.Serialize(message));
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
                var message = JsonSerializer.Deserialize<GameMessage>(line);
                if (message != null) MessageReceived?.Invoke(message);
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or JsonException) { }
        finally
        {
            Dispose();
            Disconnected?.Invoke();
        }
    }

    public void Dispose() => _client.Dispose();
}
