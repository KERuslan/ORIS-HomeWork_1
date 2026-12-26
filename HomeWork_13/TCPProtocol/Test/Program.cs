using XProtocol;
using XProtocol.Serializator;

var data = new TestPacket { TestNumber = 12345, TestDouble = 123.45, TestBoolean = true };
var packet = XPacketConverter.Serialize(0, 0, data, true);
var result = XPacketConverter.Deserialize<TestPacket>(XPacket.Parse(packet.ToPacket()), true);
if (!result.TestBoolean || result.TestNumber != 12345 || result.TestDouble != 123.45)
    throw new InvalidDataException();

Console.WriteLine($"Number = {result.TestNumber}");
Console.WriteLine($"Double = {result.TestDouble}");
var decrypted = XPacket.Parse(packet.Encrypt().ToPacket());
if (!decrypted.Protected || decrypted.GetValue<int>(0) != 12345) throw new InvalidDataException();
Console.WriteLine(decrypted.GetValue<int>(0));

internal class TestPacket
{
    [XField(0)] public int TestNumber;
    [XField(1)] public double TestDouble;
    [XField(2)] public bool TestBoolean;
}
