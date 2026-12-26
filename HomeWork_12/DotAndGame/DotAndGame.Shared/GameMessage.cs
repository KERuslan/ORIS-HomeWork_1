namespace DotAndGame.Shared;

public sealed class GameMessage
{
    public string Type { get; set; } = "";
    public string? Name { get; set; }
    public string? PlayerId { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public string Color { get; set; } = "";
    public List<Player>? Players { get; set; }
    public List<GamePoint>? Points { get; set; }
}
