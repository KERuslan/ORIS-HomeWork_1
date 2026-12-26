using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Channels;
using Catan.Shared;

namespace Catan.Server;

public sealed class ClientHandler(TcpClient client, GameServer server)
{
    private readonly Channel<byte[]> _queue = Channel.CreateBounded<byte[]>(64);

    public void Send(byte[] packet)
    {
        if (!_queue.Writer.TryWrite(packet)) client.Dispose();
    }

    public async Task RunAsync(X509Certificate2 certificate)
    {
        using var socket = client;
        using var stream = new SslStream(client.GetStream());
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            await stream.AuthenticateAsServerAsync(new SslServerAuthenticationOptions
            {
                ServerCertificate = certificate
            }, timeout.Token);
            var sending = WriteAsync(stream);
            try
            {
                var join = await Protocol.ReadAsync(stream, timeout.Token);
                try { server.Handle(this, join); }
                catch (InvalidOperationException e)
                {
                    Send(Protocol.Pack(new Message("Denied", Text: e.Message)));
                    return;
                }

                while (true)
                {
                    var message = await Protocol.ReadAsync(stream);
                    try { server.Handle(this, message); }
                    catch (InvalidOperationException e)
                    {
                        Send(Protocol.Pack(new Message("Error", Text: e.Message)));
                    }
                }
            }
            finally
            {
                server.Remove(this);
                _queue.Writer.TryComplete();
                await sending;
            }
        }
        catch (EndOfStreamException) { }
        catch (Exception e) { Console.WriteLine(e.Message); }
    }

    private async Task WriteAsync(Stream stream)
    {
        try
        {
            await foreach (var packet in _queue.Reader.ReadAllAsync())
                await stream.WriteAsync(packet);
        }
        catch (Exception)
        {
            client.Dispose();
            throw;
        }
    }
}
