using XProtocol.Serializator;

namespace XProtocol;

public sealed class XPacketHandshake
{
    [XField(1)]
    public int MagicHandshakeNumber;
}
