using System.Globalization;
using Godot;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Shapes;

namespace Anomaly.Client.Dev;

/// <summary>
/// The collision shapes around the player, drawn as wire boxes (docs/ai/specs/real-3d.md, stage 1; the console's <c>shapes hit|walk|both|ways|off</c>): orange is what the
/// crosshair, a shot and a hand meet, as the picker has it; blue is what stops every body and violet what stops things only, as the server lists it (<c>shapelist</c>).
/// With <c>ways</c> also the creatures' ways (<c>waylist</c>): green from point to point, yellow straight to what one is after, red where it does not get there.
/// </summary>
public partial class ShapesView : MeshInstance3D
{
    /// <summary>The ServerText type of a <c>shapelist</c> or <c>waylist</c> answer (the server's <c>ServerHost.ShapesTextType</c>).</summary>
    public const string TextType = "dev_shapes";

    private const int Reach = 5; // tiles around the player whose hit shapes are drawn
    private const double Every = 0.25, AskEvery = 1.0, AskWaysEvery = 0.25; // seconds
    private const float WayHeight = 0.15f; // metres over the floor
    private const float Clear = 0.004f; // metres a line stands off the surface it follows
    private static readonly Color HitColour = new(1f, 0.55f, 0.1f), WalkColour = new(0.2f, 0.7f, 1f), ThingsColour = new(0.85f, 0.4f, 1f);
    private static readonly Color WayColour = new(0.2f, 1f, 0.3f), StraightColour = new(1f, 0.95f, 0.2f), NoWayColour = new(1f, 0.2f, 0.2f);

    private readonly List<PickShape> _shapes = new();
    private readonly List<(Vector3 Min, Vector3 Max, Color Colour)> _walk = new();
    private readonly List<(Vector3 From, Vector3 To, Color Colour)> _ways = new();
    private readonly List<Vector3> _ends = new();
    private readonly List<Color> _colours = new();
    private bool _hit, _walks, _wayLines;
    private double _drawAt, _askAt, _askWaysAt;

    /// <summary>True while the server's answer belongs to the view and not to the console.</summary>
    public bool TakesAnswers => _walks;

    public override void _Ready()
    {
        CastShadow = ShadowCastingSetting.Off;
        MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, DisableFog = true };
    }

    /// <summary>The console's switch: the mode in, the answer for its log out.</summary>
    public string Command(string mode)
    {
        if (mode == "toggle")
            mode = _hit || _walks ? "off" : "both";
        if (mode is not ("hit" or "walk" or "both" or "ways" or "off"))
            return "usage: shapes hit|walk|both|ways|off";
        (_hit, _walks, _wayLines, _drawAt, _askAt, _askWaysAt) = (mode is "hit" or "both", mode is "walk" or "both" or "ways", mode == "ways", 0, 0, 0);
        _walk.Clear();
        _ways.Clear();
        return "shapes: " + mode + (mode == "off" ? "" : " (orange: aimed at and hit; blue: stops everybody; violet: stops things only)")
            + (_wayLines ? " (creatures' ways: green; straight to what they are after: yellow; no way: red)" : "");
    }

    /// <summary>The server's list (<c>DevCommands.Shapes</c>, <c>DevCommands.Ways</c>): a line per thing, its walk boxes last; or a line per creature, its points last.</summary>
    public void Take(string list)
    {
        _drawAt = 0;
        if (list.StartsWith("ways", StringComparison.Ordinal))
        {
            _ways.Clear();
            foreach (string line in list.Split('\n'))
                if (line.Split(" | ") is { Length: 3 } way)
                {
                    Vector3[] points = Array.ConvertAll(way[2].Split("; "), PointOf);
                    for (int i = 1; i < points.Length; i++)
                        _ways.Add((points[i - 1], points[i], i < points.Length - 1 ? WayColour : way[1].StartsWith("no way", StringComparison.Ordinal) ? NoWayColour : StraightColour));
                }
            return;
        }
        _walk.Clear();
        foreach (string line in list.Split('\n'))
        {
            string[] parts = line.Split(" | ");
            if (parts.Length != 3 || !parts[2].Contains(": "))
                continue;
            float floor = TileSpace.WorldY(int.Parse(parts[0].Split(' ')[^1], CultureInfo.InvariantCulture));
            string[] walk = parts[2].Split(": ");
            foreach (string box in walk[1].Split("; "))
            {
                float[] n = Array.ConvertAll(box.Split(' '), v => float.Parse(v, CultureInfo.InvariantCulture));
                _walk.Add((new Vector3(n[0], n[1] + floor, n[2]), new Vector3(n[3], n[4] + floor, n[5]), walk[0] == nameof(Stops.Things) ? ThingsColour : WalkColour));
            }
        }

        static Vector3 PointOf(string text)
        {
            float[] n = Array.ConvertAll(text.Split(' '), v => float.Parse(v, CultureInfo.InvariantCulture));
            return new Vector3(n[0], TileSpace.WorldY((int)n[1]) + WayHeight, n[2]);
        }
    }

    /// <summary>Once a frame: draws anew a few times a second, and asks the server for the walk shapes once a second (<paramref name="ask"/> sends a dev command).</summary>
    public void Update(double now, IPickWorld world, float x, float y, int z, Action<string> ask)
    {
        Visible = (_hit || _walks) && world != null;
        if (!Visible)
            return;
        if (_walks && now >= _askAt)
        {
            _askAt = now + AskEvery;
            ask("shapelist me");
        }
        if (_wayLines && now >= _askWaysAt)
        {
            _askWaysAt = now + AskWaysEvery;
            ask("waylist me");
        }
        if (now < _drawAt)
            return;
        _drawAt = now + Every;
        _ends.Clear();
        _colours.Clear();
        if (_hit)
            for (int level = Math.Max(1, z - 1); level <= Math.Min(world.Levels, z + 1); level++)
                for (int cx = (int)MathF.Round(x) - Reach; cx <= (int)MathF.Round(x) + Reach; cx++)
                    for (int cy = (int)MathF.Round(y) - Reach; cy <= (int)MathF.Round(y) + Reach; cy++)
                    {
                        _shapes.Clear();
                        world.CollectStatic(cx, cy, level, _shapes);
                        foreach (PickShape shape in _shapes)
                            Hit(shape, TileSpace.WorldY(level));
                    }
        foreach ((Vector3 min, Vector3 max, Color colour) in _walk)
            Box(Transform3D.Identity, min, max, colour);
        foreach ((Vector3 from, Vector3 to, Color colour) in _ways)
        {
            _ends.Add(from);
            _ends.Add(to);
            _colours.Add(colour);
            _colours.Add(colour);
        }
        var lines = new ArrayMesh();
        if (_ends.Count > 0)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _ends.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = _colours.ToArray();
            lines.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines, arrays);
        }
        Mesh = lines;
    }

    private void Hit(PickShape shape, float floor)
    {
        if (shape.Parts != null)
            foreach (ShapePart part in shape.Parts)
            {
                System.Numerics.Matrix4x4 m = part.Place;
                var place = new Transform3D(new Vector3(m.M11, m.M12, m.M13), new Vector3(m.M21, m.M22, m.M23), new Vector3(m.M31, m.M32, m.M33), new Vector3(m.M41, m.M42 + floor, m.M43));
                foreach (ShapeBox box in part.Boxes.Boxes)
                    Box(place, new Vector3(box.Min.X, box.Min.Y, box.Min.Z), new Vector3(box.Max.X, box.Max.Y, box.Max.Z), HitColour);
            }
        else if (shape.Kind == PickShapeKind.Box)
            Box(Transform3D.Identity, new Vector3((float)shape.MinEast, (float)shape.MinUp + floor, -(float)shape.MaxNorth),
                new Vector3((float)shape.MaxEast, (float)shape.MaxUp + floor, -(float)shape.MinNorth), HitColour);
    }

    private void Box(in Transform3D place, Vector3 min, Vector3 max, Color colour)
    {
        min -= Vector3.One * Clear;
        max += Vector3.One * Clear;
        for (int i = 0; i < 8; i++)
            for (int axis = 1; axis <= 4; axis <<= 1)
                if ((i & axis) == 0)
                {
                    _ends.Add(place * Corner(i));
                    _ends.Add(place * Corner(i | axis));
                    _colours.Add(colour);
                    _colours.Add(colour);
                }
        Vector3 Corner(int i) => new((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z);
    }
}
