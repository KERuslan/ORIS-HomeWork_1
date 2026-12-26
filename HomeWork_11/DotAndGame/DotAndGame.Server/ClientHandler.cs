using System.Net.Sockets;
using System.Threading.Channels;

namespace DotAndGame.Server;

public sealed class ClientHandler(TcpClient client, ChatServer server)
{
    private readonly Channel<string> _messages = Channel.CreateUnbounded<string>();
    public string Name { get; set; } = "";

    public void Send(string message) => _messages.Writer.TryWrite(message);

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
            var name = line;
            if (string.IsNullOrWhiteSpace(name)) return;
            server.Add(this, name.Trim());

            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (!string.IsNullOrWhiteSpace(line))
                    server.Send($"{Name}: {line}");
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
