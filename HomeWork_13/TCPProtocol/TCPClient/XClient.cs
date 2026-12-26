using System.Net.Sockets;
using XProtocol;
using XProtocol.Serializator;

namespace TCPClient;

public sealed class XClient
{
    public async Task ConnectAsync(string host, int port)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(host, port);
        var stream = client.GetStream();
        foreach (bool encrypted in new[] { false, true })
        {
            int number = Random.Shared.Next();
            var handshake = new XPacketHandshake { MagicHandshakeNumber = number };
            var packet = XPacketConverter.Serialize(XPacketType.Handshake, handshake);
            if (encrypted) packet = packet.Encrypt();
            await stream.WriteAsync(packet.ToPacket());

            var response = await stream.ReadPacketAsync();
            if (response.Protected != encrypted || XPacketTypeManager.GetTypeFromPacket(response) != XPacketType.Handshake)
                throw new InvalidDataException();

            var answer = XPacketConverter.Deserialize<XPacketHandshake>(response, true);
            if (answer.MagicHandshakeNumber != number - 15) throw new InvalidDataException();
            Console.WriteLine(encrypted ? "Защищённое рукопожатие выполнено" : "Рукопожатие выполнено");
        }
    }
}
