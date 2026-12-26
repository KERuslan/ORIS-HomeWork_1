using System.Net;
using System.Net.Sockets;

namespace DotAndGame.Server;

public sealed class ChatServer
{
    private readonly List<ClientHandler> _clients = new();
    private readonly object _lock = new();

    public async Task StartAsync()
    {
        using var listener = new TcpListener(IPAddress.Any, 8888);
        listener.Start();
        Console.WriteLine("Сервер запущен на порту 8888");

        while (true)
        {
            var client = await listener.AcceptTcpClientAsync();
            var handler = new ClientHandler(client, this);
            _ = handler.RunAsync();
        }
    }

    public void Add(ClientHandler client, string name)
    {
        lock (_lock)
        {
            client.Name = name;
            _clients.Add(client);
            Send($"{name} вошёл в чат");
        }
    }

    public void Remove(ClientHandler client)
    {
        lock (_lock)
        {
            if (!_clients.Remove(client)) return;
            Send($"{client.Name} вышел из чата");
        }
    }

    public void Send(string message)
    {
        lock (_lock)
        {
            foreach (var client in _clients)
                client.Send(message);
        }
    }
}
