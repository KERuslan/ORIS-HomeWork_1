using DotAndGame.Shared;

namespace DotAndGame.Graphics;

public sealed class GameFieldDrawable : IDrawable
{
    public List<GamePoint> Points { get; } = new();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        foreach (var point in Points)
        {
            canvas.FillColor = Color.FromArgb(point.Color);
            canvas.FillCircle(point.X * dirtyRect.Width, point.Y * dirtyRect.Height, 6);
        }
    }
}
