using System.Net;
using System.Net.Sockets;

namespace TCPServer;

public sealed class XServer
{
    public async Task StartAsync()
    {
        using var listener = new TcpListener(IPAddress.Any, 4910);
        listener.Start();
        Console.WriteLine("Сервер запущен на порту 4910");
        while (true)
        {
            var client = new ConnectedClient(await listener.AcceptTcpClientAsync());
            _ = client.RunAsync();
        }
    }
}
