namespace XProtocol;

public static class XPacketTypeManager
{
    private static readonly Dictionary<XPacketType, Tuple<byte, byte>> _types = new();

    static XPacketTypeManager()
    {
        RegisterType(XPacketType.Handshake, 1, 0);
    }

    public static void RegisterType(XPacketType type, byte typeId, byte subtypeId)
    {
        if (_types.ContainsKey(type))
        {
            throw new Exception($"Packet type {type:G} is already registered.");
        }

        _types.Add(type, Tuple.Create(typeId, subtypeId));
    }

    public static Tuple<byte, byte> GetType(XPacketType type)
    {
        if (!_types.ContainsKey(type))
        {
            throw new Exception($"Packet type {type:G} is not registered.");
        }

        return _types[type];
    }

    public static XPacketType GetTypeFromPacket(XPacket packet)
    {
        var type = packet.PacketType;
        var subtype = packet.PacketSubtype;

        foreach (var tuple in _types)
        {
            var value = tuple.Value;

            if (value.Item1 == type && value.Item2 == subtype) return tuple.Key;
        }

        return XPacketType.Unknown;
    }
}
