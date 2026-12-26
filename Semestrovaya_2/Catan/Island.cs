using Catan.Shared;
using Microsoft.Maui.Graphics.Platform;
using Image = Microsoft.Maui.Graphics.IImage;

namespace Catan;

public sealed class Island : IDrawable
{
    public static readonly Color[] ColorsBySeat = new[] { "#EE6653", "#5CAEFF", "#FFCA44", "#F4F1E1" }.Select(Color.FromArgb).ToArray();
    private readonly Board _board = new();
    private readonly List<Image> _images = new();
    private static readonly Color Ink = Color.FromArgb("#392316");
    private static readonly Color Gold = Color.FromArgb("#FFDB83");
    private static readonly Color Sea = Color.FromArgb("#103D52");
    private float _size;
    private PointF _center;
    public State? Game { get; set; }
    public State? Previous { get; set; }
    public float Progress { get; set; } = 1;
    public string Mode { get; set; } = "";

    public async Task LoadAsync()
    {
        IImageLoadingService loader = new PlatformImageLoadingService();
        foreach (var name in new[] { "tile0", "tile1", "tile2", "tile3", "tile4", "tile5", "robber" })
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync(name + ".jpg");
            _images.Add(loader.FromStream(stream, ImageFormat.Jpeg));
        }
        using var ocean = await FileSystem.OpenAppPackageFileAsync("sea.png");
        _images.Add(loader.FromStream(ocean, ImageFormat.Png));
    }

    private PointF At(Spot p) => new(_center.X + (float)p.X * _size, _center.Y + (float)p.Y * _size);
    private PointF Node(int i) => At(_board.Nodes[i]);
    private PointF Middle(int i)
    {
        var e = _board.Edges[i];
        var a = Node(e.A);
        var b = Node(e.B);
        return new PointF((a.X + b.X) / 2, (a.Y + b.Y) / 2);
    }

    private PointF Target(int id) => Mode switch
    {
        "Road" => Middle(id),
        "Move" => At(_board.Centers[id]),
        _ => Node(id)
    };

    public int Hit(PointF touch)
    {
        if (Game == null || !Game.Moves.TryGetValue(Mode, out var ids)) return -1;
        float limit = _size * (Mode == "Move" ? .82f : .41f);
        return ids.OrderBy(i => Target(i).Distance(touch)).FirstOrDefault(i => Target(i).Distance(touch) < limit, -1);
    }

    private static void Disc(ICanvas c, PointF p, float r, Color color)
    {
        c.FillColor = color;
        c.FillCircle(p.X, p.Y, r);
    }

    private static void Text(ICanvas c, PointF p, string value, float size, Color color)
    {
        c.FontColor = color;
        c.FontSize = size;
        c.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
        c.DrawString(value, p.X - size * 4, p.Y - size, size * 8, size * 2,
            HorizontalAlignment.Center, VerticalAlignment.Center);
    }

    public void Draw(ICanvas c, RectF rect)
    {
        _center = new PointF(rect.Width / 2, rect.Height / 2);
        _size = Math.Min(rect.Width / 10.85f, rect.Height / 10.05f);
        if (_size <= 0) return;
        c.FillColor = Sea;
        c.FillRectangle(rect);
        if (_images.Count < 8 || Game == null) return;
        var sea = _images[7];
        float zoom = Math.Max(rect.Width / sea.Width, rect.Height / sea.Height);
        float w = sea.Width * zoom, height = sea.Height * zoom;
        c.DrawImage(sea, (rect.Width - w) / 2, (rect.Height - height) / 2, w, height);
        var s = Game;
        float r = _size;
        foreach (var (index, type) in _board.Ports)
        {
            var a = Middle(index);
            var b = new PointF(a.X + (a.X - _center.X) * .19f, a.Y + (a.Y - _center.Y) * .19f);
            c.StrokeSize = r * .09f;
            c.StrokeColor = Gold;
            c.DrawLine(a, b);
            Disc(c, b, r * .415f, Gold);
            Disc(c, b, r * .38f, Ink);
            Text(c, b, type == -1 ? "3:1" : Protocol.Resources[type][..2] + " 2:1", .2f * r, Gold);
        }

        for (int i = 0; i < 19; i++)
        {
            var p = At(_board.Centers[i]);
            var path = new PathF();
            var vertices = _board.Tiles[i];
            path.MoveTo(Node(vertices[0]));
            foreach (int v in vertices.Skip(1)) path.LineTo(Node(v));
            path.Close();
            c.SaveState();
            c.ClipPath(path);
            c.DrawImage(_images[s.Terrain[i]], p.X - .89f * r, p.Y - 1.025f * r, 1.78f * r, 2.05f * r);
            c.RestoreState();
            c.StrokeColor = Ink;
            c.StrokeSize = 1.5f;
            c.DrawPath(path);
            if (s.Numbers[i] == 0) continue;
            bool active = s.Roll > 0 && s.Numbers[i] == s.Dice.Sum() && s.Robber != i;
            int n = s.Numbers[i];
            Disc(c, p, r * (active ? .41f : .33f), active ? Colors.White : Ink);
            Disc(c, p, .30f * r, active ? Gold : Color.FromArgb("#FFF2CD"));
            var color = n is 6 or 8 ? Color.FromArgb("#B43422") : Ink;
            Text(c, new PointF(p.X, p.Y - .04f * r), n.ToString(), .31f * r, color);
            int dots = 6 - Math.Abs(7 - n);
            for (int j = 0; j < dots; j++)
                Disc(c, new PointF(p.X + (j - (dots - 1) * .5f) * .067f * r, p.Y + .16f * r), .023f * r, color);
        }

        var robber = At(_board.Centers[s.Robber]);
        if (Previous != null && Progress < 1)
        {
            var old = At(_board.Centers[Previous.Robber]);
            robber = new PointF(old.X + (robber.X - old.X) * Progress, old.Y + (robber.Y - old.Y) * Progress);
        }
        Disc(c, robber, .45f * r, Ink);
        c.SaveState();
        var circle = new PathF();
        circle.AppendCircle(robber.X, robber.Y, .4f * r);
        c.ClipPath(circle);
        c.DrawImage(_images[6], robber.X - .4f * r, robber.Y - .4f * r, .8f * r, .8f * r);
        c.RestoreState();

        c.StrokeLineCap = LineCap.Round;
        for (int i = 0; i < 72; i++)
        {
            if (s.Roads[i] == 0) continue;
            var edge = _board.Edges[i];
            var a = Node(edge.A);
            var b = Node(edge.B);
            if (Previous?.Roads[i] == 0)
                b = new PointF(a.X + (b.X - a.X) * Progress, a.Y + (b.Y - a.Y) * Progress);
            c.StrokeColor = Ink;
            c.StrokeSize = r * .21f;
            c.DrawLine(a, b);
            c.StrokeColor = ColorsBySeat[s.Roads[i] - 1];
            c.StrokeSize = r * .13f;
            c.DrawLine(a, b);
        }

        for (int i = 0; i < 54; i++)
        {
            int value = s.Houses[i];
            if (value == 0) continue;
            var p = Node(i);
            float h = r * (value < 0 ? .31f : .22f);
            if (Previous?.Houses[i] != value) h *= Progress;
            var shape = new PathF();
            shape.MoveTo(p.X - h, p.Y + h);
            shape.LineTo(p.X - h, p.Y - h * .25f);
            shape.LineTo(p.X, p.Y - h * 1.2f);
            shape.LineTo(p.X + h, p.Y - h * .25f);
            shape.LineTo(p.X + h, p.Y + h);
            shape.Close();
            c.FillColor = ColorsBySeat[Math.Abs(value) - 1];
            c.FillPath(shape);
            c.StrokeColor = Ink;
            c.StrokeSize = 2;
            c.DrawPath(shape);
            if (value < 0) Disc(c, p, h * .36f, Ink);
        }

        if (!s.Moves.TryGetValue(Mode, out var targets)) return;
        foreach (int i in targets)
        {
            var p = Target(i);
            c.StrokeColor = Colors.White;
            c.StrokeSize = 2;
            if (Mode != "Move") Disc(c, p, r * .135f, Ink);
            c.DrawCircle(p.X, p.Y, r * (Mode == "Move" ? .51f : .135f));
        }
    }
}
