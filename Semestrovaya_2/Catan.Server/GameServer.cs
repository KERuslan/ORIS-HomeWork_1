using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Catan.Shared;

namespace Catan.Server;

public sealed class GameServer
{
    private readonly Dictionary<ClientHandler, Player> _clients = new();
    private readonly object _lock = new();
    private GameState _game = new();

    public async Task StartAsync()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=Catan", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var generated = request.CreateSelfSigned(DateTimeOffset.Now.AddMinutes(-5), DateTimeOffset.Now.AddDays(30));
        using var certificate = X509CertificateLoader.LoadPkcs12(generated.Export(X509ContentType.Pfx), null);
        using var listener = new TcpListener(IPAddress.Any, 4910);
        listener.Start();
        Console.WriteLine("Катан · TCP 4910");
        Console.WriteLine("Код сервера: " + certificate.GetCertHashString(HashAlgorithmName.SHA256)[..12]);
        while (true)
        {
            var client = await listener.AcceptTcpClientAsync();
            _ = new ClientHandler(client, this).RunAsync(certificate);
        }
    }

    private void Broadcast()
    {
        foreach (var (client, player) in _clients)
            client.Send(_game.Snapshot(player));
    }

    public void Handle(ClientHandler client, Message message)
    {
        lock (_lock)
        {
            if (!_clients.TryGetValue(client, out var player))
            {
                GameState.Check(message.Type == "Join", "Сначала укажите ник");
                player = _game.Join(message.Text ?? "", message.Token);
                _clients.Add(client, player);
                Console.WriteLine($"+ {player.Name}");
            }
            else if (message.Type == "Chat")
            {
                string text = message.Text?.Trim() ?? "";
                GameState.Check(text.Length is > 0 and <= 200 && !text.Any(char.IsControl), "Допустимо до 200 символов");
                var packet = Protocol.Pack(new Message("Chat", Text: $"{player.Name}: {text}"));
                foreach (var peer in _clients.Keys) peer.Send(packet);
                return;
            }
            else _game.Apply(Array.IndexOf(_game.Data.Players, player), message);
            Broadcast();
        }
    }

    public void Remove(ClientHandler client)
    {
        lock (_lock)
        {
            if (!_clients.Remove(client, out var player)) return;
            Console.WriteLine($"− {player.Name}");
            _game.Leave(player);
            if (_clients.Count == 0) _game = new GameState();
            Broadcast();
        }
    }
}
