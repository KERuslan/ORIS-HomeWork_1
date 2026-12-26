using System.Net.Sockets;
using XProtocol;
using XProtocol.Serializator;

namespace TCPServer;

public sealed class ConnectedClient(TcpClient client)
{
    public async Task RunAsync()
    {
        using var socket = client;
        try
        {
            var stream = client.GetStream();
            while (true)
            {
                var packet = await stream.ReadPacketAsync();
                if (XPacketTypeManager.GetTypeFromPacket(packet) != XPacketType.Handshake) return;

                var handshake = XPacketConverter.Deserialize<XPacketHandshake>(packet, true);
                handshake.MagicHandshakeNumber -= 15;
                var response = XPacketConverter.Serialize(XPacketType.Handshake, handshake);
                if (packet.Protected) response = response.Encrypt();
                await stream.WriteAsync(response.ToPacket());
            }
        }
        catch (EndOfStreamException) { }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
        }
    }
}
