using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Arkanoid.Wpf;

public sealed class GameBoard : FrameworkElement
{
    private static readonly Brush Background = MakeBrush(0x0C1726);
    private static readonly Brush PaddleFill = MakeBrush(0xA8EFCC);
    private static readonly Brush Light = MakeBrush(0xF5FAFF);
    private static readonly Pen GridLine = MakePen(0x17263A, 1);
    private static readonly Pen WallLine = MakePen(0x4C6484, 1.4);
    private static readonly Pen BottomLine = MakePen(0xBA687B, 1.2);
    private static readonly Pen BrickHighlight = MakePen(0xF0F5FF, 1);
    private static readonly Brush[] BrickColors =
    {
        MakeBrush(0xEF8897), MakeBrush(0xF4B47F), MakeBrush(0xEED082),
        MakeBrush(0x80D4C0), MakeBrush(0x86A9F0)
    };

    private static readonly Brush ExpandBallFill = MakeBrush(0xEED082);
    private static readonly Brush ExtraBallsFill = MakeBrush(0xB8A7F0);
    private static readonly Typeface BonusTypeface = new("Segoe UI Semibold");
    private GameState? state;

    public void Present(GameState gameState)
    {
        state = gameState;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawing)
    {
        base.OnRender(drawing);
        var bounds = new Rect(RenderSize);
        drawing.DrawRoundedRectangle(Background, null, bounds, 7, 7);
        if (state is null || bounds.IsEmpty)
            return;

        double scaleX = bounds.Width / state.FieldWidth;
        double scaleY = bounds.Height / state.FieldHeight;
        double right = (state.FieldWidth - 2) * scaleX;
        double bottom = (state.FieldHeight - 1) * scaleY;

        drawing.PushClip(new RectangleGeometry(bounds, 7, 7));
        for (double x = 5 * scaleX; x < right; x += 5 * scaleX)
            drawing.DrawLine(GridLine, new Point(x, scaleY), new Point(x, bottom));
        for (double y = 2 * scaleY; y < bottom; y += 2 * scaleY)
            drawing.DrawLine(GridLine, new Point(scaleX, y), new Point(right, y));

        drawing.DrawLine(WallLine, new Point(scaleX, scaleY), new Point(right, scaleY));
        drawing.DrawLine(WallLine, new Point(scaleX, scaleY), new Point(scaleX, bottom));
        drawing.DrawLine(WallLine, new Point(right, scaleY), new Point(right, bottom));
        drawing.DrawLine(BottomLine, new Point(scaleX, bottom), new Point(right, bottom));

        foreach (Brick brick in state.Bricks)
        {
            if (brick.IsDestroyed)
                continue;

            int row = Math.Clamp((brick.Y - 3) / 2, 0, BrickColors.Length - 1);
            var rectangle = new Rect(brick.X * scaleX, brick.Y * scaleY, brick.Width * scaleX, scaleY);
            drawing.DrawRoundedRectangle(BrickColors[row], null, rectangle, 4, 4);
            drawing.DrawLine(BrickHighlight, new Point(rectangle.Left + 5, rectangle.Top + 2.5),
                new Point(rectangle.Right - 5, rectangle.Top + 2.5));
        }

        Paddle paddle = state.Paddle;
        var platform = new Rect(paddle.X * scaleX, (paddle.Y - 1) * scaleY, paddle.Width * scaleX, scaleY);
        drawing.DrawRoundedRectangle(PaddleFill, null, platform, 5, 5);

        double wallInset = WallLine.Thickness / 2;
        double insideLeft = scaleX + wallInset;
        double insideRight = right - wallInset;
        double insideTop = scaleY + wallInset;
        double maxBallRadius = (insideRight - insideLeft) / 2;
        foreach (Ball ball in state.Balls)
        {
            double radius = Math.Min(5.0 * ball.Size, maxBallRadius);
            if (!ball.IsActive || radius <= 0)
                continue;

            double centerX = Math.Min(Math.Max(ball.X * scaleX, insideLeft + radius), insideRight - radius);
            double centerY = Math.Max(ball.Y * scaleY, insideTop + radius);
            Brush ballFill = ball.Size > 1 ? ExpandBallFill : Light;
            drawing.DrawEllipse(ballFill, null, new Point(centerX, centerY), radius, radius);
        }

        foreach (Bonus bonus in state.Bonuses)
        {
            if (bonus.IsActive)
                DrawBonus(drawing, bonus, new Point(bonus.X * scaleX, bonus.Y * scaleY));
        }

        drawing.Pop();
    }

    private void DrawBonus(DrawingContext drawing, Bonus bonus, Point center)
    {
        (Brush fill, string label) = bonus.Type switch
        {
            BonusType.ExpandPaddle => (PaddleFill, "↔"),
            BonusType.ExpandBall => (ExpandBallFill, "×2"),
            _ => (ExtraBallsFill, "+2")
        };
        var text = new FormattedText(label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            BonusTypeface, 12, Background, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        drawing.DrawRoundedRectangle(fill, null, new Rect(center.X - 12, center.Y - 9, 24, 18), 5, 5);
        drawing.DrawText(text, new Point(center.X - text.Width / 2, center.Y - text.Height / 2));
    }

    private static Brush MakeBrush(int rgb)
    {
        var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
        brush.Freeze();
        return brush;
    }

    private static Pen MakePen(int rgb, double width)
    {
        var pen = new Pen(MakeBrush(rgb), width);
        pen.Freeze();
        return pen;
    }
}
