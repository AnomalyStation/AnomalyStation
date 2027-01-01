using System.Collections.Generic;
using System.Linq;
using Godot;
using Anomaly.Client.Shared;
using Tx = Anomaly.Client.Texts.client_Hud_CompassPanel;

namespace Anomaly.Client.Hud;

/// <summary>
/// DEVIATION(DV1765): the navigation compass of the space helmets and of a ship's helm: a ball round the viewer, seen the way they look, so the dot
/// in its middle is where they look. On it lie the four directions, up and down, and where the own body flies: a green ring. While one flies backwards
/// a crossed orange ring shows where one comes from, and a green arrow which way to turn. With the dot in one of the rings one looks along the flight
/// or straight against it, and the compass lights up in that ring's colour. The speed is under it. In cursor mode it is dragged anywhere, as the
/// floating minimap.
/// </summary>
public partial class CompassPanel : Control
{
    private const int RingSteps = 48, GroundSteps = 24;
    private const string PlaceName = "compass";

    // shares of the ball's radius: how far the directions' letters stand from the horizon, so that neither it nor the ring on it runs through them; how
    // far from the middle up and down are written, so that the ring at the rim does not; the flight's ring and the look's dot
    private const float LetterLift = 0.3f, PoleAt = 0.68f, RingSize = 0.13f, DotSize = 0.05f;

    private static readonly Color Line = new(0.70f, 0.90f, 1f), Going = new(0.45f, 1f, 0.45f), Behind = new(1f, 0.55f, 0.30f), North = new(1f, 0.42f, 0.40f),
        Sky = new(0.08f, 0.21f, 0.37f, 0.66f), Ground = new(0.29f, 0.19f, 0.10f, 0.66f), Under = new(0.96f, 0.84f, 0.68f), Rim = new(0f, 0f, 0f, 0.85f);

    private static readonly Color[] GroundColour = [Ground];
    private static readonly Vector2[] Strokes = [Vector2.Up, Vector2.Left, Vector2.Right];
    private static readonly int[] GroundTriangles = Enumerable.Range(0, GroundSteps).SelectMany(i => new[] { 2 * i, 2 * i + 1, 2 * i + 3, 2 * i, 2 * i + 3, 2 * i + 2 }).ToArray();

    private readonly NavCompass _compass = new();
    private readonly Vector2[] _points = new Vector2[RingSteps + 1];
    private readonly Color[] _colours = new Color[RingSteps + 1];
    private readonly Vector2[] _ground = new Vector2[2 * (GroundSteps + 1)];
    private PlayOptions _options;
    private NavCompass.View _view;
    private Vector2 _mark; // where the flight's ring or the crossed one is drawn in this frame
    private readonly List<Vector2> _taken = new(); // where something lies on the ball in this frame: a word steps back there
    private string[] _words = []; // north, east, south, west, up and down in the language
    private string _language;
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
    /// Follows the own body at (<paramref name="x"/>, <paramref name="y"/>), <paramref name="height"/> metres up, and the view; <paramref name="light"/>: its
    /// colour and strength (0 without a helmet that has it). Until the player drags it, its top right corner stands at <paramref name="corner"/>.
    /// </summary>
    public void Follow(long own, float x, float y, float height, float yaw, float pitch, Color light, Vector2 corner, float delta)
    {
        _compass.Observe(own, x, y, height, delta);
        Show(own != 0, NavCompass.View.Of(yaw, pitch), light, corner);
    }

    /// <summary>At a ship's helm: what the pilot's view has to its right, over it and ahead of it in the world, and the ship's velocity (metres a second), all in Godot's ways.</summary>
    public void Follow(Basis view, Vector3 velocity, Vector2 corner)
    {
        static System.Numerics.Vector3 Way(Vector3 way) => new(way.X, -way.Z, way.Y);
        _compass.Take(velocity.X, -velocity.Z, velocity.Y);
        Show(true, new NavCompass.View(Way(view.X), Way(view.Y), Way(-view.Z)), Colors.White, corner);
    }

    private void Show(bool worn, in NavCompass.View view, Color light, Vector2 corner)
    {
        Visible = _options.Compass && worn && light.A > 0f;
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
        _view = view;
        _compass.Look(view);
        QueueRedraw();
    }

    public override void _Draw()
    {
        // the speed's line is at the bottom, and over the ball there is room for the ring of who flies straight up
        float text = MathF.Round(Size.Y * 0.12f), bottom = Size.Y - text * 1.4f - 1f, radius = (bottom - 1f) / (2f + RingSize), thin = Math.Max(1f, radius / 60f);
        var middle = new Vector2(Size.X / 2f, bottom - radius);
        Color? lit = _compass.OnCourse ? Going : _compass.AgainstCourse ? Behind : null;
        DrawCircle(middle, radius, Sky, true, -1f, true);
        DrawGround(middle, radius);

        // the two upright rings through north and through east, and the horizon
        Ring(middle, radius, thin, 0.25f, (c, s) => (0f, c, s));
        Ring(middle, radius, thin, 0.25f, (c, s) => (c, 0f, s));
        Ring(middle, radius, thin * 1.5f, 0.9f, (c, s) => (s, c, 0f));
        DrawCircle(middle, radius, lit ?? Line with { A = 0.6f }, false, lit != null ? thin * 3f : thin * 1.5f, true);

        NavCompass.Spot? flight = _compass.Flight;
        _taken.Clear();
        if (flight is { } way)
        {
            _taken.Add(_mark = On(middle, radius, _compass.Backwards ? new NavCompass.Spot(-way.Right, -way.Up, -way.Ahead) : way));
            DrawLead(middle, radius, thin * 2f, way);
        }

        if (_language != Loc.Code)
            (_language, _words) = (Loc.Code, [Loc.T(Tx.north), Loc.T(Tx.east), Loc.T(Tx.south), Loc.T(Tx.west), Loc.T(Tx.up), Loc.T(Tx.down)]);
        Font font = MenuStyle.FontOf(FontRole.Minimap);
        // The letters stand over the horizon or hang under it: where they are in the way of neither the look's dot nor the words for up and down.
        float pitch = Mathf.RadToDeg(MathF.Asin(Math.Clamp(_view.Ahead.Z, -1f, 1f)));
        float over = Mathf.SmoothStep(-30f, -24f, pitch) * (1f - Mathf.SmoothStep(0.5f, 4.5f, pitch)) + Mathf.SmoothStep(24f, 30f, pitch);
        for (int i = 0; i < 4; i++)
        {
            (float sin, float cos) = MathF.SinCos(i * MathF.PI / 2f);
            Color colour = i == 0 ? North : Colors.White;
            Letter(font, text, middle, radius, _words[i], sin, cos, LetterLift, colour with { A = over });
            Letter(font, text, middle, radius, _words[i], sin, cos, -LetterLift, colour with { A = 1f - over });
        }
        Pole(font, text * 0.7f, middle, radius, _words[4], 1f, Line);
        Pole(font, text * 0.7f, middle, radius, _words[5], -1f, Under);

        if (flight != null)
            DrawMark(radius * RingSize, thin * 2f);
        float dot = Math.Max(2f, radius * DotSize);
        DrawCircle(middle, dot + thin, Rim, true, -1f, true);
        DrawCircle(middle, dot, lit ?? Colors.White, true, -1f, true);

        float speed = flight == null ? 0f : _compass.Speed;
        Write(font, text, new Vector2(middle.X, Size.Y - text * 0.6f), Loc.T(Tx.speed, speed.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)), lit ?? Colors.White);
    }

    private static Vector2 On(Vector2 middle, float radius, NavCompass.Spot at) => middle + new Vector2(at.Right, -at.Up) * radius;

    // The side of the ball that is under the horizon, as far as it faces the viewer: between the near half of the horizon and the rim.
    private void DrawGround(Vector2 middle, float radius)
    {
        NavCompass.Spot up = NavCompass.Project(0f, 0f, 1f, _view);
        var over = new Vector2(up.Right, -up.Up);
        if (over.Length() < 0.02f)
        {
            if (up.Ahead < 0f) // straight down there is nothing else
                DrawCircle(middle, radius, Ground, true, -1f, true);
            return;
        }
        over = over.Normalized();
        Vector2 along = over.Orthogonal();
        for (int i = 0; i <= GroundSteps; i++)
        {
            (float sin, float cos) = MathF.SinCos(i * MathF.PI / GroundSteps);
            _ground[2 * i] = middle + (along * cos - over * (up.Ahead * sin)) * radius;
            _ground[2 * i + 1] = middle + (along * cos - over * sin) * radius;
        }
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), GroundTriangles, _ground, GroundColour);
    }

    // the half of a ring round the ball that faces the viewer
    private void Ring(Vector2 middle, float radius, float width, float alpha, Func<float, float, (float East, float North, float Up)> at)
    {
        for (int i = 0; i <= RingSteps; i++)
        {
            (float sin, float cos) = MathF.SinCos(i * MathF.Tau / RingSteps);
            (float east, float north, float up) = at(cos, sin);
            NavCompass.Spot spot = NavCompass.Project(east, north, up, _view);
            _points[i] = On(middle, radius, spot);
            _colours[i] = Line with { A = alpha * Mathf.SmoothStep(-0.1f, 0.05f, spot.Ahead) };
        }
        DrawPolylineColors(_points, _colours, width, true);
    }

    private void Letter(Font font, float size, Vector2 middle, float radius, string text, float east, float north, float lift, Color colour)
    {
        float level = MathF.Sqrt(1f - lift * lift);
        NavCompass.Spot at = NavCompass.Project(east * level, north * level, lift, _view);
        WriteBeside(font, size, On(middle, radius, at), text, colour with { A = colour.A * Mathf.SmoothStep(0.05f, 0.4f, at.Ahead) }, radius);
    }

    // Up and down are always in sight: the one on the far side is faint, at the rim where it is nearest.
    private void Pole(Font font, float size, Vector2 middle, float radius, string text, float up, Color colour)
    {
        NavCompass.Spot at = NavCompass.Project(0f, 0f, up, _view);
        (float right, float above, float plain) = NavCompass.Edge(at);
        Vector2 way = right == 0f && above == 0f ? Vector2.Up : new Vector2(right, -above);
        float off = PoleAt * radius, behind = Mathf.SmoothStep(0f, 0.5f, -at.Ahead);
        if (at.Ahead >= 0f) // beside the look's dot, not on it
            off = Math.Clamp(radius * MathF.Sqrt(Math.Max(0f, 1f - at.Ahead * at.Ahead)), radius * 0.34f, off);
        else
        {
            Vector2 half = Extent(font, size, text) / 2f;
            off = Mathf.Lerp(off, Math.Max(off, radius * 0.95f - Math.Abs(way.X) * half.X - Math.Abs(way.Y) * half.Y), behind);
            colour.A = plain * Mathf.Lerp(1f, 0.45f, behind);
        }
        WriteBeside(font, size, middle + way * off, text, colour, radius);
    }

    private static int Pixels(float size) => Math.Max(6, (int)size);

    // (the interface font's capitals are about half as high as its size)
    private static Vector2 Extent(Font font, float size, string text) => new(font.GetStringSize(text, HorizontalAlignment.Left, -1, Pixels(size)).X, size * 0.5f);

    // a word on the ball, fainter where something else lies
    private void WriteBeside(Font font, float size, Vector2 centre, string text, Color colour, float radius)
    {
        if (colour.A <= 0f)
            return;
        Vector2 half = Extent(font, size, text) / 2f;
        float apart = float.PositiveInfinity;
        foreach (Vector2 other in _taken)
            apart = Math.Min(apart, ((other - centre).Abs() - half).Max(Vector2.Zero).Length());
        colour.A *= Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0.4f, 1.3f, apart / (radius * RingSize)));
        Write(font, size, centre, text, colour);
        if (colour.A > 0.3f)
            _taken.Add(centre);
    }

    private void Write(Font font, float size, Vector2 centre, string text, Color colour)
    {
        if (colour.A <= 0f)
            return;
        int pixels = Pixels(size);
        Vector2 at = (centre + new Vector2(-Extent(font, size, text).X / 2f, (font.GetAscent(pixels) - font.GetDescent(pixels)) / 2f)).Round();
        DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, pixels, Math.Max(2, pixels / 5), Rim with { A = Rim.A * colour.A });
        DrawString(font, at, text, HorizontalAlignment.Left, -1, pixels, colour);
    }

    // The line from the look's dot to where the body flies: to its ring or, when one flies backwards, to an arrow at the rim that says which way to turn.
    private void DrawLead(Vector2 middle, float radius, float width, NavCompass.Spot flight)
    {
        float r = radius * RingSize;
        Vector2 to = _mark;
        float room = r, plain = 1f;
        if (_compass.Backwards)
        {
            (float right, float up, plain) = NavCompass.Edge(flight);
            if (plain <= 0f)
                return;
            var outward = new Vector2(right, -up);
            Vector2 tip = middle + outward * radius, side = outward.Orthogonal() * r * 0.9f;
            to = tip - outward * r * 1.4f;
            room = 0f;
            _taken.Add((tip + to) / 2f);
            DrawColoredPolygon([tip, to + side, to - side], Going with { A = plain });
        }
        float length = middle.DistanceTo(to);
        if (length <= r * 1.3f + room)
            return;
        Vector2 way = (to - middle) / length;
        DrawLine(middle + way * r * 1.3f, to - way * room, Going with { A = 0.7f * plain }, width, true);
    }

    // where the body flies: a ring with three strokes; where it comes from while one flies backwards: a crossed ring
    private void DrawMark(float r, float width)
    {
        Color colour = _compass.Backwards ? Behind : Going;
        DrawCircle(_mark, r, colour, false, width, true);
        if (!_compass.Backwards)
        {
            foreach (Vector2 way in Strokes)
                DrawLine(_mark + way * r, _mark + way * r * 1.7f, colour, width, true);
            return;
        }
        Vector2 a = new Vector2(0.707f, 0.707f) * r, b = new Vector2(0.707f, -0.707f) * r;
        DrawLine(_mark - a, _mark + a, colour, width, true);
        DrawLine(_mark - b, _mark + b, colour, width, true);
    }
}
