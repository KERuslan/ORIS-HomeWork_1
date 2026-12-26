using System.Buffers.Binary;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Catan.Shared;

public sealed record Message(string Type, int Id = 0, string? Text = null, int[]? Give = null,
    int[]? Take = null, State? State = null, string? Token = null);

public sealed class State
{
    public int Me { get; set; }
    public int Turn { get; set; }
    public string Phase { get; set; } = "Lobby";
    public string Info { get; set; } = "Ждём игроков";
    public Player[] Players { get; set; } = [];
    public int[] Terrain { get; set; } = [];
    public int[] Numbers { get; set; } = [];
    public int[] Houses { get; set; } = new int[54];
    public int[] Roads { get; set; } = new int[72];
    public int[] Bank { get; set; } = [19, 19, 19, 19, 19];
    public int[] Dice { get; set; } = [0, 0];
    public int Robber { get; set; }
    public int Longest { get; set; } = -1;
    public int Army { get; set; } = -1;
    public int Roll { get; set; }
    public int Deck { get; set; } = 25;
    public Message? Offer { get; set; }
    public Dictionary<string, int[]> Moves { get; set; } = new();
}

public sealed class Player
{
    public string Name { get; set; } = "";
    public bool Online { get; set; } = true;
    public int Points { get; set; }
    public int Knights { get; set; }
    public int Length { get; set; }
    public int Count { get; set; }
    public int CardCount { get; set; }
    public int Discard { get; set; }
    public int[] Hand { get; set; } = new int[5];
    public int[] Cards { get; set; } = new int[5];
    [JsonIgnore] public int[] Bought { get; set; } = new int[5];
    [JsonIgnore] public string Token { get; } = Guid.NewGuid().ToString("N");
}

public static class Protocol
{
    public static readonly string[] Resources = ["Лес", "Глина", "Шерсть", "Зерно", "Руда"];
    public static readonly string[] Cards = ["Рыцарь", "Дороги", "Изобилие", "Монополия", "Победное очко"];
    private static readonly JsonSerializerOptions Options = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public static byte[] Pack(Message message)
    {
        var data = JsonSerializer.SerializeToUtf8Bytes(message, Options);
        var frame = new byte[data.Length + 4];
        BinaryPrimitives.WriteInt32BigEndian(frame, data.Length);
        data.CopyTo(frame, 4);
        return frame;
    }

    public static async Task<Message> ReadAsync(Stream stream, CancellationToken token = default)
    {
        var header = new byte[4];
        await stream.ReadExactlyAsync(header, token);
        int size = BinaryPrimitives.ReadInt32BigEndian(header);
        if (size is < 1 or > 65536) throw new InvalidDataException();
        var data = new byte[size];
        await stream.ReadExactlyAsync(data, token);
        return JsonSerializer.Deserialize<Message>(data) ?? throw new InvalidDataException();
    }
}
