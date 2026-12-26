using DotAndGame.Shared;

namespace DotAndGame.Server;

public sealed class GameState
{
    private readonly string[] _colors = ["#E74C3C", "#3498DB", "#2ECC71", "#9B59B6", "#F39C12", "#1ABC9C"];
    public List<Player> Players { get; } = new();
    public List<GamePoint> Points { get; } = new();

    public Player AddPlayer(string name)
    {
        var color = _colors.FirstOrDefault(c => Players.All(p => p.Color != c));
        while (color == null)
        {
            var value = $"#{Random.Shared.Next(0x100000, 0xDFFFFF):X6}";
            if (Players.All(p => p.Color != value)) color = value;
        }

        var player = new Player { Id = Guid.NewGuid().ToString(), Name = name, Color = color };
        Players.Add(player);
        return player;
    }

    public GamePoint AddPoint(string id, float x, float y)
    {
        var player = Players.First(p => p.Id == id);
        var point = new GamePoint { PlayerId = id, Color = player.Color, X = x, Y = y };
        Points.Add(point);
        return point;
    }

    public void RemovePlayer(string id)
    {
        Players.RemoveAll(p => p.Id == id);
        if (Players.Count == 0) Points.Clear();
    }
}
