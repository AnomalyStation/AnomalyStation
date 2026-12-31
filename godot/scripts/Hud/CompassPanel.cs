using Godot;
using Anomaly.Client.Shared;
using Tx = Anomaly.Client.Texts.client_Hud_CompassPanel;

namespace Anomaly.Client.Hud;

/// <summary>
/// DEVIATION(DV1765): the helmets' navigation compass: a ball with the four directions that turns with the view, a mark where the own body moves
/// to and one where it comes from, and the speed under it. What is on the ball's far side is dim. In cursor mode it is dragged anywhere, as the
/// floating minimap.
/// </summary>
public partial class CompassPanel : Control
{
    private const int RingSteps = 48;
    private const string PlaceName = "compass";
    private const float Tilt = 0.42f; // the ball is seen from a little above, so that the horizon is an oval and its far side shows over the near one

    private static readonly Color Line = new(0.70f, 0.90f, 1f), Ahead = new(0.45f, 1f, 0.45f), Behind = new(1f, 0.55f, 0.30f), Back = new(0.02f, 0.05f, 0.08f, 0.45f);

    private readonly NavCompass _compass = new();
    private readonly Vector2[] _points = new Vector2[RingSteps + 1];
    private readonly Color[] _colours = new Color[RingSteps + 1];
    private PlayOptions _options;
    private float _yaw, _pitch;
    private Vector2 _placed = new(float.NaN, float.NaN); // the first place it was last put at

    public void Bind(PlayOptions options, WindowChrome chrome)
    {
        _options = options;
        Name = "Compass";
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.Move;
        chrome.DragBy(this);
        chrome.Place(Vector2.Zero, Vector2.One * NavCompass.BaseSide);
    }

    /// <summary>
    /// Follows the own body at (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>) and the view; <paramref name="light"/>: its
    /// colour and strength (0 without a helmet that has it). Until the player drags it, its top right corner stands at <paramref name="corner"/>.
    /// </summary>
    public void Follow(long own, float x, float y, int z, float yaw, float pitch, Color light, Vector2 corner, float delta)
    {
        _compass.Observe(own, x, y, z, delta);
        Visible = _options.Compass && own != 0 && light.A > 0f;
        if (!Visible)
            return;
        Modulate = light;
        Vector2 screen = GetViewportRect().Size;
        HudMetrics metrics = _options.HudMetricsAt(screen.X, screen.Y);
        float unit = UiTokens.HudUnit(metrics);
        float side = MathF.Round(Math.Min(NavCompass.BaseSide * _options.CompassSizePercent / 100f * unit, Math.Min(screen.X, screen.Y)));
        Size = new Vector2(side, side);
        if (!_options.WindowPositions.ContainsKey(PlaceName))
        {
            Vector2 first = (corner - new Vector2(side, 0f)).Round();
            if (first != _placed)
                Position = _placed = first; // only when it changed: a drag under way is not undone
        }
        Position = Position.Clamp(Vector2.Zero, (screen - Size).Max(Vector2.Zero));
        (_yaw, _pitch) = (yaw, pitch + Tilt);
        QueueRedraw();
    }

    public override void _Draw()
    {
        float text = MathF.Round(Size.Y * 0.12f), radius = (Size.Y - text * 1.4f) / 2f - 1f, thin = Math.Max(1f, radius / 60f);
        var middle = new Vector2(Size.X / 2f, radius + 1f);
        DrawCircle(middle, radius, Back, true, -1f, true);
        DrawCircle(middle, radius, Line with { A = 0.6f }, false, thin * 1.5f, true);

        // the horizon, and the two upright rings through north and through east
        Ring(middle, radius, thin * 1.5f, 0.8f, (c, s) => (s, c, 0f));
        Ring(middle, radius, thin, 0.3f, (c, s) => (0f, c, s));
        Ring(middle, radius, thin, 0.3f, (c, s) => (c, 0f, s));

        Font font = MenuStyle.FontOf(FontRole.Minimap);
        Letter(font, text, middle, radius, Tx.north.Text, 0f, 1f, Behind);
        Letter(font, text, middle, radius, Tx.east.Text, 1f, 0f, Colors.White);
        Letter(font, text, middle, radius, Tx.south.Text, 0f, -1f, Colors.White);
        Letter(font, text, middle, radius, Tx.west.Text, -1f, 0f, Colors.White);

        // where the view looks: a fixed notch under the ball's near side
        var look = new Vector2(middle.X, middle.Y + MathF.Sin(Tilt) * radius + text * 0.75f);
        DrawColoredPolygon([look, look + new Vector2(-text * 0.3f, text * 0.45f), look + new Vector2(text * 0.3f, text * 0.45f)], Colors.White);

        float speed = _compass.Speed;
        bool still = speed < NavCompass.StillBelow;
        if (!still)
        {
            (float east, float north, float up) = _compass.Velocity;
            Mark(middle, radius, thin, NavCompass.Project(-east / speed, -north / speed, -up / speed, _yaw, _pitch), Behind, false);
            Mark(middle, radius, thin, NavCompass.Project(east / speed, north / speed, up / speed, _yaw, _pitch), Ahead, true);
        }
        Write(font, text, new Vector2(middle.X, Size.Y - text * 0.6f), Loc.T(Tx.speed, (still ? 0f : speed).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)), Colors.White);
    }

    // from 1 for what faces the viewer to a quarter for the far side
    private static float Near(NavCompass.Spot at) => Mathf.Lerp(0.25f, 1f, Mathf.SmoothStep(-0.25f, 0.25f, at.Ahead));

    private static Vector2 On(Vector2 middle, float radius, NavCompass.Spot at) => middle + new Vector2(at.Right, -at.Up) * radius;

    private void Ring(Vector2 middle, float radius, float width, float alpha, Func<float, float, (float East, float North, float Up)> at)
    {
        for (int i = 0; i <= RingSteps; i++)
        {
            (float sin, float cos) = MathF.SinCos(i * MathF.Tau / RingSteps);
            (float east, float north, float up) = at(cos, sin);
            NavCompass.Spot spot = NavCompass.Project(east, north, up, _yaw, _pitch);
            _points[i] = On(middle, radius, spot);
            _colours[i] = Line with { A = alpha * Near(spot) };
        }
        DrawPolylineColors(_points, _colours, width, true);
    }

    private void Letter(Font font, float size, Vector2 middle, float radius, string text, float east, float north, Color colour)
    {
        NavCompass.Spot at = NavCompass.Project(east, north, 0f, _yaw, _pitch);
        Write(font, size, On(middle, radius * 0.86f, at), text, colour with { A = Near(at) });
    }

    private void Write(Font font, float size, Vector2 centre, string text, Color colour)
    {
        int pixels = Math.Max(6, (int)size);
        float width = font.GetStringSize(text, HorizontalAlignment.Left, -1, pixels).X;
        Vector2 at = (centre + new Vector2(-width / 2f, (font.GetAscent(pixels) - font.GetDescent(pixels)) / 2f)).Round();
        DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, pixels, Math.Max(2, pixels / 5), new Color(0f, 0f, 0f, 0.85f * colour.A));
        DrawString(font, at, text, HorizontalAlignment.Left, -1, pixels, colour);
    }

    // where the body moves to: a ring with three strokes; where it comes from: a crossed ring
    private void Mark(Vector2 middle, float radius, float thin, NavCompass.Spot spot, Color colour, bool ahead)
    {
        colour.A = Near(spot);
        Vector2 at = On(middle, radius, spot);
        float r = radius * 0.11f, width = thin * 2f;
        DrawCircle(at, r, colour, false, width, true);
        if (ahead)
        {
            DrawCircle(at, width * 0.8f, colour, true, -1f, true);
            foreach (Vector2 way in new[] { Vector2.Up, Vector2.Left, Vector2.Right })
                DrawLine(at + way * r, at + way * r * 1.9f, colour, width, true);
        }
        else
        {
            Vector2 a = new Vector2(0.707f, 0.707f) * r, b = new Vector2(0.707f, -0.707f) * r;
            DrawLine(at - a, at + a, colour, width, true);
            DrawLine(at - b, at + b, colour, width, true);
        }
    }
}
