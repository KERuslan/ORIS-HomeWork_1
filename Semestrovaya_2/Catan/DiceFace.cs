namespace Catan;

public sealed class DiceFace : IDrawable
{
    private int _first;
    private int _second;

    public void Set(int first, int second)
    {
        _first = first;
        _second = second;
    }

    public void Draw(ICanvas canvas, RectF bounds)
    {
        if (_first == 0) return;
        DrawDie(canvas, 5, _first, "#FFE6A5", "#9D5E20", "#4C2516");
        DrawDie(canvas, 57, _second, "#CB3924", "#741D0E", "#FFF2C8");
    }

    private static void DrawDie(ICanvas c, float x, int n, string face, string edge, string dots)
    {
        c.FillColor = Color.FromArgb("#32150F");
        c.FillRoundedRectangle(x + 1, 7, 44, 46, 9);
        c.FillColor = Color.FromArgb(edge);
        c.FillRoundedRectangle(x, 5, 44, 46, 9);
        c.FillColor = Color.FromArgb(face);
        c.FillRoundedRectangle(x, 4, 44, 43, 9);
        c.StrokeColor = Color.FromArgb("#FFCC7D");
        c.StrokeSize = 1;
        c.DrawRoundedRectangle(x + .5f, 4.5f, 43, 42, 9);
        c.FillColor = Color.FromArgb(dots);
        void Pip(float dx, float dy) => c.FillCircle(x + dx, 4 + dy, 3.9f);
        if (n % 2 == 1) Pip(22, 22);
        if (n >= 2) { Pip(10, 10); Pip(34, 34); }
        if (n >= 4) { Pip(10, 34); Pip(34, 10); }
        if (n == 6) { Pip(10, 22); Pip(34, 22); }
    }
}
