namespace Catan.Shared;

public readonly record struct Spot(double X, double Y);
public record Edge(int A, int B)
{
    public bool Has(int v) => A == v || B == v;
    public int Other(int v) => A == v ? B : A;
}

public sealed class Board
{
    public List<Spot> Centers { get; } = new();
    public List<Spot> Nodes { get; } = new();
    public List<Edge> Edges { get; } = new();
    public List<int[]> Tiles { get; } = new();
    public Dictionary<int, int> Ports { get; } = new();

    public Board()
    {
        for (int y = -2; y <= 2; y++)
        for (int x = Math.Max(-2, -2 - y); x <= Math.Min(2, 2 - y); x++)
        {
            var center = new Spot(Math.Sqrt(3) * (x + y * 0.5), 1.5 * y);
            Centers.Add(center);
            var vertices = new int[6];
            for (int k = 0; k < 6; k++)
            {
                double angle = Math.PI * k / 3;
                var point = new Spot(Math.Round(center.X + Math.Sin(angle), 5),
                    Math.Round(center.Y - Math.Cos(angle), 5));
                if (!Nodes.Contains(point)) Nodes.Add(point);
                vertices[k] = Nodes.IndexOf(point);
            }

            Tiles.Add(vertices);
            for (int k = 0; k < 6; k++)
            {
                int a = vertices[k], b = vertices[(k + 1) % 6];
                var edge = new Edge(Math.Min(a, b), Math.Max(a, b));
                if (!Edges.Contains(edge)) Edges.Add(edge);
            }
        }

        var coast = Edges.Where(e => Tiles.Count(t => t.Contains(e.A) && t.Contains(e.B)) == 1)
            .OrderBy(e => Math.Atan2(Nodes[e.A].Y + Nodes[e.B].Y, Nodes[e.A].X + Nodes[e.B].X)).ToArray();
        int[] types = [-1, 0, 3, -1, 2, -1, 4, 1, -1];
        for (int i = 0; i < types.Length; i++)
            Ports.Add(Edges.IndexOf(coast[i * 30 / 9]), types[i]);
    }
}
