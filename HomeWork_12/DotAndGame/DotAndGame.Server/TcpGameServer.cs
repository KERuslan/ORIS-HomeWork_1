using System.Net;
using System.Net.Sockets;
using DotAndGame.Shared;

namespace DotAndGame.Server;

public sealed class TcpGameServer
{
    private readonly List<ClientHandler> _clients = new();
    private readonly object _lock = new();
    private readonly GameState _state = new();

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
            client.Player = _state.AddPlayer(name);
            client.Send(new GameMessage { Type = "GameState", Players = _state.Players, Points = _state.Points });
            _clients.Add(client);
            SendPlayers();
        }
    }

    public void Remove(ClientHandler client)
    {
        lock (_lock)
        {
            if (!_clients.Remove(client)) return;
            _state.RemovePlayer(client.Player.Id);
            SendPlayers();
        }
    }

    private void SendPlayers()
    {
        var message = new GameMessage { Type = "Players", Players = _state.Players };
        foreach (var client in _clients)
            client.Send(message);
    }

    public void AddPoint(ClientHandler client, float x, float y)
    {
        lock (_lock)
        {
            var point = _state.AddPoint(client.Player.Id, x, y);
            var message = new GameMessage
            {
                Type = "PointAdded", PlayerId = point.PlayerId,
                Color = point.Color, X = x, Y = y
            };

            foreach (var player in _clients)
                player.Send(message);
        }
    }
}
