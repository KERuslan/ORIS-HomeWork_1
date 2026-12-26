using System.Net.Sockets;

namespace XProtocol;

public static class PacketStream
{
    public static async Task<XPacket> ReadPacketAsync(this NetworkStream stream)
    {
        using var packet = new MemoryStream();
        var header = new byte[5];
        await stream.ReadExactlyAsync(header);
        packet.Write(header);
        var field = new byte[2];

        for (int i = 0; i <= 256; i++)
        {
            await stream.ReadExactlyAsync(field);
            packet.Write(field);
            if (field[0] == 255 && field[1] == 0)
                return XPacket.Parse(packet.ToArray()) ?? throw new InvalidDataException();

            var data = new byte[field[1]];
            await stream.ReadExactlyAsync(data);
            packet.Write(data);
        }
        throw new InvalidDataException();
    }
}
