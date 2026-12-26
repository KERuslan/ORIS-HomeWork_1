using System.Net.Sockets;
using System.Threading.Channels;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Server;

public sealed class ClientHandler(TcpClient client, TcpGameServer server)
{
    private readonly Channel<string> _messages = Channel.CreateUnbounded<string>();
    public Player Player { get; set; } = null!;

    public void Send(GameMessage message) => _messages.Writer.TryWrite(JsonSerializer.Serialize(message));

    public async Task RunAsync()
    {
        using var socket = client;
        using var stream = client.GetStream();
        using var reader = new StreamReader(stream, leaveOpen: true);
        using var writer = new StreamWriter(stream, leaveOpen: true) { AutoFlush = true };
        var sending = WriteAsync(writer);
        try
        {
            var line = await reader.ReadLineAsync();
            if (line == null) return;
            var join = JsonSerializer.Deserialize<GameMessage>(line);
            if (join?.Type != "Join") return;
            var name = join.Name;
            if (string.IsNullOrWhiteSpace(name)) return;
            server.Add(this, name.Trim());

            while ((line = await reader.ReadLineAsync()) != null)
            {
                var message = JsonSerializer.Deserialize<GameMessage>(line);
                if (message?.Type == "PlacePoint" && message.X is >= 0 and <= 1 && message.Y is >= 0 and <= 1)
                    server.AddPoint(this, message.X, message.Y);
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
        }
        finally
        {
            server.Remove(this);
            _messages.Writer.TryComplete();
            await sending;
        }
    }

    private async Task WriteAsync(StreamWriter writer)
    {
        try
        {
            await foreach (var message in _messages.Reader.ReadAllAsync())
                await writer.WriteLineAsync(message);
        }
        catch (IOException)
        {
            client.Dispose();
        }
    }
}
