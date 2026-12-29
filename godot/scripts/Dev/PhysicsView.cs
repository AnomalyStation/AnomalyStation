using System.Globalization;
using System.Runtime.InteropServices;
using Godot;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Dev;
using Anomaly.Client.Shared.Icons;
using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Anomaly.Shapes;

namespace Anomaly.Client.Dev;

/// <summary>
/// What the game's physics go by, drawn as lines in the world (the dev menu's Physics tab and the console's <c>shapes</c>; docs/ai/specs/apps.md 2.17): the collision
/// shapes, the bodies, how far a hand gets, the paths of what moves, the creatures' ways and the corrections of the own prediction. All but the ways is what the client
/// itself has, drawn anew every frame, so a line that does not fit the picture shows a fault; the ways are the server's (<c>waylist</c>).
/// </summary>
public partial class PhysicsView : MeshInstance3D
{
    /// <summary>The ServerText type of a <c>shapelist</c> or <c>waylist</c> answer (the server's <c>ServerHost.ShapesTextType</c>).</summary>
    public const string TextType = "dev_shapes";

    public const int MinRadius = 2, MaxRadius = 12;

    private const double AskWaysEvery = 0.25, PathSeconds = 3, MarkSeconds = 20, SpeedSeconds = 0.1;
    private const int FlightTicks = 40; // how much is drawn of an announced flight that has no end
    private const int MarkLabels = 6; // the newest corrections say how large they were
    private const float WayHeight = 0.15f; // metres over the floor
    private const float Clear = 0.004f; // metres a line stands off the surface it follows

    private static readonly Color HitColour = new(1f, 0.55f, 0.1f), WalkColour = new(0.2f, 0.7f, 1f), WallColour = new(0.1f, 0.3f, 0.5f), ThingsColour = new(0.85f, 0.4f, 1f), ClimbColour = new(0.2f, 1f, 0.8f);
    private static readonly Color OwnColour = new(0.3f, 1f, 0.3f), ServerColour = new(1f, 1f, 1f), BodyColour = new(1f, 0.9f, 0.3f), ForetoldColour = new(1f, 0.35f, 0.7f), RopeColour = new(0.75f, 0.75f, 0.75f);
    private static readonly Color HandColour = new(0.3f, 1f, 0.3f), LongColour = new(1f, 0.9f, 0.2f), WindowColour = new(1f, 0.5f, 0.2f), SightColour = new(0.6f, 0.6f, 1f), FarColour = new(1f, 0.25f, 0.2f);
    private static readonly Color PathColour = new(1f, 0.6f, 0.85f), FlightColour = new(0.4f, 0.9f, 1f);
    private static readonly Color WayColour = new(0.2f, 1f, 0.3f), StraightColour = new(1f, 0.95f, 0.2f), NoWayColour = new(1f, 0.2f, 0.2f);

    /// <summary>The layers as the tab lists them, with what their colours mean.</summary>
    public static readonly (PhysicsLayers Layer, string Title, (Color Colour, string What)[] Colours)[] Legend =
    [
        (PhysicsLayers.Hit, "Shapes that the crosshair, a shot and a hand meet", [(HitColour, "a box; of a picture only the drawn pixels count")]),
        (PhysicsLayers.Walk, "Shapes that bodies and loose things stop at",
            [(WalkColour, "stops everybody (walls darker)"), (ThingsColour, "stops only things that are pushed, dragged or thrown"), (ClimbColour, "can be climbed or stepped onto")]),
        (PhysicsLayers.Bodies, "Bodies, where your client meets them",
            [(OwnColour, "you, with your speed"), (ServerColour, "you, by the server's last word"), (BodyColour, "others, with a line to where they are drawn"),
                (ForetoldColour, "things your client foretells: pushed, dragged, sliding"), (RopeColour, "the rope of what you drag (red: taut)")]),
        (PhysicsLayers.Reach, "Distances from your eye, and to what you look at", // (each with its metres before it: DistancesOf)
            [(HandColour, "a hand; a window can be used"), (LongColour, "a long weapon; a window still shows"), (WindowColour, "a window closes"), (SightColour, "speech is heard, creatures notice")]),
        (PhysicsLayers.Paths, "Paths of what moves, the last 3 seconds", [(PathColour, "where it was drawn, a tick for each frame"), (FlightColour, "the flight the server announced")]),
        (PhysicsLayers.Ways, "Ways of the creatures", [(WayColour, "from point to point"), (StraightColour, "straight to what it is after"), (NoWayColour, "it does not get there")]),
        (PhysicsLayers.Corrections, "Corrections of your movement, the last 20 seconds", [(FarColour, "where your client had you"), (OwnColour, "where the server had you")]),
    ];

    /// <summary>What a frame is drawn from.</summary>
    /// <param name="Look">The camera's view: a picture that faces the camera is outlined as it is drawn.</param>
    /// <param name="Middle">The tile around which the shapes are drawn.</param>
    /// <param name="Eye">The own eye; null without a body.</param>
    /// <param name="Aimed">The point nearest to the eye of what the crosshair is on, and how far off it is, metres; null when it is on nothing.</param>
    public readonly record struct Frame(double Now, PlaySession Session, IPickWorld World, MapRenderer Map, EntityLayer Entities, PickRay Look, (int X, int Y, int Z) Middle, Vector3? Eye,
        (Vector3 At, double Metres)? Aimed);

    private sealed class Trail
    {
        public Vector3 Last;
        public double SeenAt;
        public readonly List<(double At, Vector3 Point)> Points = new();
    }

    private readonly ArrayMesh _lines = new();
    private readonly List<Vector3> _ends = new();
    private readonly List<Color> _colours = new();
    private readonly List<Label3D> _labels = new();
    private readonly List<PickShape> _shapes = new();
    private readonly List<CapsuleObstacle> _bodies = new();
    private readonly List<(Vector3 From, Vector3 To, Color Colour)> _ways = new();
    private readonly List<(long Id, Vector3 At)> _places = new();
    private readonly Dictionary<long, Trail> _trails = new();
    private readonly List<long> _ended = new();
    private readonly List<(double At, Vector3 Foretold, Vector3 Server, float Metres)> _marks = new();
    private readonly Queue<(double At, Vector3 Feet)> _steps = new();
    private StandardMaterial3D _material;
    private ShaderMaterial _ringMaterial;
    private MeshInstance3D _rings;
    private int _labelsUsed, _waysAsked;
    private double _now, _askWaysAt;

    /// <summary>What is drawn.</summary>
    public PhysicsLayers Shown { get; set; }

    /// <summary>How many tiles around the player the shapes and the bodies are drawn.</summary>
    public int Radius { get; set; } = 5;

    public bool ThroughWalls
    {
        get => _material.NoDepthTest;
        set => _material.NoDepthTest = value;
    }

    /// <summary>How fast the own body goes as it is drawn, metres a second each way.</summary>
    public Vector3 OwnSpeed { get; private set; }

    public PhysicsView()
    {
        _material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, DisableFog = true };
        (Mesh, MaterialOverride, CastShadow, Layers) = (_lines, _material, ShadowCastingSetting.Off, Light.LightLayer.MainViewLayer); // (not in a mirror)
    }

    public override void _Ready()
    {
        _ringMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/reach_rings.gdshader"), RenderPriority = (int)Material.RenderPriorityMax };
        _ringMaterial.SetShaderParameter("colour_0", HandColour);
        _ringMaterial.SetShaderParameter("colour_1", LongColour);
        _ringMaterial.SetShaderParameter("colour_2", WindowColour);
        _ringMaterial.SetShaderParameter("colour_3", SightColour);
        _rings = new MeshInstance3D
        {
            Name = "ReachRings", Mesh = new QuadMesh { Size = new Vector2(2f, 2f) }, MaterialOverride = _ringMaterial, ExtraCullMargin = 16384f, // the shader places it, not its transform
            Layers = Light.LightLayer.MainViewLayer, CastShadow = ShadowCastingSetting.Off, GIMode = GIModeEnum.Disabled, Visible = false,
        };
        AddChild(_rings);
    }

    /// <summary>The console's <c>shapes</c>: the layers' names, several at once, or <c>toggle</c>; the answer for its log.</summary>
    public string Command(string words)
    {
        if (words == "toggle")
            Shown = Shown == PhysicsLayers.Off ? PhysicsLayers.Both : PhysicsLayers.Off;
        else if (PhysicsLayerWords.TryParse(words, out PhysicsLayers layers))
            Shown = layers;
        else
            return "usage: shapes hit|walk|both|bodies|reach|paths|ways|corrections|all|off (several at once)";
        return "shapes: " + PhysicsLayerWords.Text(Shown) + (Shown == PhysicsLayers.Off ? "" : " (the colours: the dev menu's Physics tab)");
    }

    /// <summary>Takes a <c>waylist</c> answer that this view asked for: a line per creature, its points last. False for one that was typed into the console.</summary>
    public bool Take(string list)
    {
        if (_waysAsked == 0 || !list.StartsWith("ways", StringComparison.Ordinal))
            return false;
        _waysAsked--;
        _ways.Clear();
        foreach (string line in list.Split('\n'))
            if (line.Split(" | ") is { Length: 3 } way)
            {
                Vector3[] points = Array.ConvertAll(way[2].Split("; "), PointOf);
                for (int i = 1; i < points.Length; i++)
                    _ways.Add((points[i - 1], points[i], i < points.Length - 1 ? WayColour : way[1].StartsWith("no way", StringComparison.Ordinal) ? NoWayColour : StraightColour));
            }
        return true;

        static Vector3 PointOf(string text)
        {
            float[] n = Array.ConvertAll(text.Split(' '), v => float.Parse(v, CultureInfo.InvariantCulture));
            return new Vector3(n[0], TileSpace.WorldY((int)n[1]) + WayHeight, n[2]);
        }
    }

    /// <summary>Notes a correction of the own body (<c>OwnPrediction.Mispredicted</c>).</summary>
    public void Mark(MotionState foretold, MotionState server, float tiles)
    {
        _marks.RemoveAll(m => m.At < _now - MarkSeconds);
        _marks.Add((_now, At(in foretold), At(in server), tiles * TileSpace.TileSize));
    }

    /// <summary>Once a frame, after the world is drawn. Nothing shows when it is not <paramref name="allowed"/>: the lines give away what a player does not see.</summary>
    public void Update(in Frame f, bool allowed)
    {
        _now = f.Now;
        Visible = allowed && Shown != PhysicsLayers.Off && f.World != null;
        OwnSpeed = SpeedOf(in f);
        if (!Shown.HasFlag(PhysicsLayers.Paths))
            _trails.Clear();
        if (!Visible)
            return;
        _ends.Clear();
        _colours.Clear();
        _labelsUsed = 0;
        if ((Shown & PhysicsLayers.Both) != 0)
            DrawShapes(in f);
        if (Shown.HasFlag(PhysicsLayers.Bodies))
            DrawBodies(in f);
        DrawReach(in f);
        if (Shown.HasFlag(PhysicsLayers.Paths))
            DrawPaths(in f);
        if (Shown.HasFlag(PhysicsLayers.Ways))
            DrawWays(in f);
        if (Shown.HasFlag(PhysicsLayers.Corrections))
            DrawMarks();
        for (int i = _labelsUsed; i < _labels.Count; i++)
            _labels[i].Visible = false;
        _lines.ClearSurfaces();
        if (_ends.Count == 0)
            return;
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = Variant.CreateFrom(CollectionsMarshal.AsSpan(_ends));
        arrays[(int)Mesh.ArrayType.Color] = Variant.CreateFrom(CollectionsMarshal.AsSpan(_colours));
        _lines.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines, arrays);
    }

    // ---- the shapes ----

    private void DrawShapes(in Frame f)
    {
        (int mx, int my, int mz) = f.Middle;
        (int low, int high) = LevelsAround(in f);
        ReplicaWorld replica = f.Session.Replica;
        for (int z = low; z <= high; z++)
            for (int x = Math.Max(1, mx - Radius); x <= Math.Min(f.World.Width, mx + Radius); x++)
                for (int y = Math.Max(1, my - Radius); y <= Math.Min(f.World.Height, my + Radius); y++)
                {
                    if (Shown.HasFlag(PhysicsLayers.Walk))
                        DrawWalk(replica, x, y, z);
                    if (!Shown.HasFlag(PhysicsLayers.Hit))
                        continue;
                    _shapes.Clear();
                    f.World.CollectStatic(x, y, z, _shapes);
                    foreach (PickShape shape in _shapes)
                        DrawHit(shape, f.Look, TileSpace.WorldY(z));
                }
        if (!Shown.HasFlag(PhysicsLayers.Hit))
            return;
        _shapes.Clear();
        f.World.CollectMoving(f.Look, _shapes);
        foreach (PickShape shape in _shapes)
            if (Math.Abs(shape.TileX - mx) <= Radius && Math.Abs(shape.TileY - my) <= Radius && shape.TileZ >= low && shape.TileZ <= high)
                DrawHit(shape, f.Look, TileSpace.WorldY(shape.TileZ));
    }

    // The levels one can see from here: this one, and those over and under it that belong to the same building.
    private static (int Low, int High) LevelsAround(in Frame f)
    {
        ReplicaWorld replica = f.Session.Replica;
        int z = f.Middle.Z;
        return (z > 1 && replica.IsLinkedBelow(z) ? z - 1 : z, z < f.World.Levels && replica.IsLinkedBelow(z + 1) ? z + 1 : z);
    }

    private void DrawWalk(ReplicaWorld replica, int x, int y, int z)
    {
        if (replica.IsOutsideMap(x, y, z))
            return;
        bool wall = IsWall(replica, x, y, z);
        if (wall && IsWall(replica, x - 1, y, z) && IsWall(replica, x + 1, y, z) && IsWall(replica, x, y - 1, z) && IsWall(replica, x, y + 1, z))
            return; // nobody gets to it
        var middle = new Vector3(TileSpace.WorldX(x), TileSpace.WorldY(z), TileSpace.WorldZ(y));
        foreach (WalkBox box in replica.ShapeAt(x, y, z).All)
            Box(middle, in box, (box.Kind & BoxKind.Things) != 0 ? ThingsColour : (box.Kind & (BoxKind.Climbed | BoxKind.Low)) != 0 ? ClimbColour : wall && box.Thing == 0 ? WallColour : WalkColour);
    }

    private static bool IsWall(ReplicaWorld replica, int x, int y, int z) => replica.TurfTypeAt(x, y, z)?.StartsWith("/turf/closed", StringComparison.Ordinal) == true;

    private void DrawHit(PickShape shape, in PickRay look, float floor)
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
        else if (shape.TryAxes(in look, out Vec3 right, out Vec3 up, out _))
        {
            Vector3 middle = new((float)shape.East, (float)shape.Up + floor, -(float)shape.North), r = ToGodot(right), u = ToGodot(up);
            SpriteRect rect = shape.Rect;
            Vector3 a = middle + r * (float)rect.Left + u * (float)rect.Bottom, b = middle + r * (float)rect.Right + u * (float)rect.Bottom;
            Vector3 c = middle + r * (float)rect.Right + u * (float)rect.Top, d = middle + r * (float)rect.Left + u * (float)rect.Top;
            Line(a, b, HitColour);
            Line(b, c, HitColour);
            Line(c, d, HitColour);
            Line(d, a, HitColour);
        }

        static Vector3 ToGodot(Vec3 v) => new((float)v.X, (float)v.Y, (float)v.Z);
    }

    // ---- the bodies ----

    private void DrawBodies(in Frame f)
    {
        ReplicaWorld replica = f.Session.Replica;
        (int low, int high) = LevelsAround(in f);
        long me = replica.OwnEntity;
        for (int z = low; z <= high; z++)
        {
            _bodies.Clear();
            replica.CollisionView.GatherCapsules(f.Middle.X * MotionMath.SubunitsPerTile, f.Middle.Y * MotionMath.SubunitsPerTile, z, Radius * MotionMath.SubunitsPerTile, 0, _bodies);
            foreach (CapsuleObstacle body in _bodies)
            {
                if (body.Id == me)
                    continue;
                Vector3 feet = At(body.X, body.Y, z, body.Height);
                Body(feet, body.Radius * TileSpace.TileSize, BodyColour);
                if (replica.TryGet(body.Id, out ReplicaEntity entity) && f.Session.Poses.TryGetPose(entity, out RenderPose drawn))
                    Line(feet, new Vector3(TileSpace.WorldX(drawn.X), TileSpace.WorldY(drawn.Z) + drawn.Rise + Clear, TileSpace.WorldZ(drawn.Y)), BodyColour);
            }
        }
        foreach (long id in replica.Taken)
            if (replica.CollisionView.TryGetThing(id, out MotionState at, out MotionParams thing) && thing.Cargo.Id != 0)
            {
                WalkBox box = thing.Cargo.Box;
                Box(At(in at), in box, ForetoldColour, stand: 5 * Clear);
            }
        OwnPrediction own = f.Session.Prediction;
        if (!own.Active)
            return;
        MotionParams mine = own.Params;
        float radius = mine.Radius * TileSpace.TileSize;
        Vector3 here = OwnFeet(own);
        if (replica.Own.HasMotion)
        {
            MotionState word = replica.Own.Motion;
            Body(At(in word), radius, ServerColour, posts: false);
        }
        Body(here, radius, OwnColour, posts: false); // (in the first person one looks out from between them)
        Vector3 chest = here + Vector3.Up * 0.9f;
        Line(chest, chest + OwnSpeed * 0.25f, OwnColour);
        if (mine.Pulling != 0 && replica.CollisionView.TryGetThing(mine.Pulling, out MotionState held, out MotionParams dragged))
        {
            Vector3 middle = At(in held) + Vector3.Up * 0.4f, way = middle - here;
            float length = MotionStep.RopeLength(in dragged, in mine) / (float)MotionMath.SubunitsPerTile * TileSpace.TileSize, away = new Vector2(way.X, way.Z).Length();
            Line(here + Vector3.Up * 0.7f, middle, away < length ? RopeColour : FarColour);
            Label(middle, string.Create(CultureInfo.InvariantCulture, $"{away:0.00} of {length:0.00} m"), RopeColour);
        }
    }

    private static Vector3 OwnFeet(OwnPrediction own)
    {
        (float x, float y, int z) = own.RenderPosition(out float height);
        return new Vector3(TileSpace.WorldX(x), TileSpace.WorldY(z) + height, TileSpace.WorldZ(y));
    }

    // From where the own body was drawn a tenth of a second ago: walking, falling, blown and dragged alike.
    private Vector3 SpeedOf(in Frame f)
    {
        if (f.Session?.Prediction is not { Active: true } own)
        {
            _steps.Clear();
            return Vector3.Zero;
        }
        Vector3 feet = OwnFeet(own);
        _steps.Enqueue((f.Now, feet));
        while (_steps.Count > 2 && _steps.Peek().At < f.Now - SpeedSeconds)
            _steps.Dequeue();
        (double at, Vector3 from) = _steps.Peek();
        return f.Now > at ? (feet - from) / (float)(f.Now - at) : Vector3.Zero;
    }

    // ---- the distances ----

    /// <summary>The distances of the layer <see cref="PhysicsLayers.Reach"/> in the legend's order, metres, where a hand reaches so far.</summary>
    public static Vector4 DistancesOf(float hand) => new(hand, Anomaly.Core.Tg.Reach.Metres(hand, 2), Anomaly.Core.Tg.Reach.Metres(hand, 5), Anomaly.Core.Tg.Reach.Screen);

    private void DrawReach(in Frame f)
    {
        bool on = Shown.HasFlag(PhysicsLayers.Reach) && f.Eye != null;
        _rings.Visible = on;
        if (!on)
            return;
        Vector4 distances = DistancesOf(f.Session.Replica.Own.HandReach);
        _ringMaterial.SetShaderParameter("eye", f.Eye.Value);
        _ringMaterial.SetShaderParameter("reaches", distances);
        if (f.Aimed is not var (at, metres))
            return;
        Color colour = metres <= distances.X ? HandColour : metres <= distances.Y ? LongColour : FarColour;
        Cross(at, 0.05f, colour);
        Label(at, string.Create(CultureInfo.InvariantCulture, $"{metres:0.00} m"), colour);
    }

    // ---- the paths ----

    private void DrawPaths(in Frame f)
    {
        _places.Clear();
        f.Entities.CollectPlaces(_places);
        f.Map.CollectCarried(_places);
        foreach ((long id, Vector3 at) in _places)
        {
            if (!_trails.TryGetValue(id, out Trail trail))
                _trails[id] = trail = new Trail { Last = at };
            trail.SeenAt = f.Now;
            if (at.DistanceSquaredTo(trail.Last) > 1e-4f)
            {
                trail.Points.Add((f.Now, at));
                trail.Last = at;
            }
            if (f.Session.Replica.TryGet(id, out ReplicaEntity entity) && entity.State.Flight is { IsMoving: true } flight)
                DrawFlight(in flight, f.Session.RenderTick);
        }
        _ended.Clear();
        foreach ((long id, Trail trail) in _trails)
        {
            int old = 0;
            while (old < trail.Points.Count && trail.Points[old].At < f.Now - PathSeconds)
                old++;
            trail.Points.RemoveRange(0, old);
            if (trail.Points.Count == 0 && trail.SeenAt < f.Now)
                _ended.Add(id);
            for (int i = 0; i < trail.Points.Count; i++)
            {
                Vector3 point = trail.Points[i].Point;
                Line(point, point + Vector3.Up * 0.05f, PathColour);
                if (i > 0)
                    Line(trail.Points[i - 1].Point, point, PathColour);
            }
        }
        foreach (long id in _ended)
            _trails.Remove(id);
    }

    private void DrawFlight(in FlightArc flight, double from)
    {
        double end = Math.Min(flight.StartTick + flight.StopTicks, from + FlightTicks);
        Vector3 last = PointOf(in flight, from);
        for (double tick = from + 1; tick <= end; tick++)
        {
            Vector3 next = PointOf(in flight, tick);
            Line(last, next, FlightColour);
            last = next;
        }

        static Vector3 PointOf(in FlightArc flight, double tick)
        {
            (double x, double y, double lift) = flight.At(tick);
            return new Vector3(TileSpace.WorldX((float)x), TileSpace.WorldY(flight.Z) + (float)lift * TileSpace.LevelHeight / FlightArc.PixelsPerTile, TileSpace.WorldZ((float)y));
        }
    }

    // ---- the creatures' ways, the corrections ----

    private void DrawWays(in Frame f)
    {
        if (f.Now >= _askWaysAt)
        {
            _askWaysAt = f.Now + AskWaysEvery;
            _waysAsked++;
            f.Session.DevCommand("waylist me");
        }
        foreach ((Vector3 from, Vector3 to, Color colour) in _ways)
            Line(from, to, colour);
    }

    private void DrawMarks()
    {
        for (int i = 0; i < _marks.Count; i++)
        {
            (double at, Vector3 foretold, Vector3 server, float metres) = _marks[i];
            if (at < _now - MarkSeconds)
                continue;
            Cross(foretold, 0.08f, FarColour);
            Cross(server, 0.08f, OwnColour);
            Line(foretold, server, FarColour);
            if (i >= _marks.Count - MarkLabels)
                Label(server + Vector3.Up * 0.15f, string.Create(CultureInfo.InvariantCulture, $"{metres:0.00} m"), FarColour);
        }
    }

    // ---- lines and labels ----

    private static Vector3 At(in MotionState s) => At(s.X, s.Y, s.Z, s.Height);

    // A place in 1/256 tile, a little over what it stands on.
    private static Vector3 At(int x, int y, int z, int height) => new(TileSpace.WorldX(MotionMath.ToTiles(x)), TileSpace.WorldY(z) + MotionMath.ToTiles(height) * TileSpace.TileSize + Clear, TileSpace.WorldZ(MotionMath.ToTiles(y)));

    private void Line(Vector3 from, Vector3 to, Color colour)
    {
        _ends.Add(from);
        _ends.Add(to);
        _colours.Add(colour);
        _colours.Add(colour);
    }

    private void Cross(Vector3 at, float half, Color colour)
    {
        Line(at - Vector3.Right * half, at + Vector3.Right * half, colour);
        Line(at - Vector3.Up * half, at + Vector3.Up * half, colour);
        Line(at - Vector3.Back * half, at + Vector3.Back * half, colour);
    }

    private void Body(Vector3 feet, float radius, Color colour, bool posts = true)
    {
        const int sides = 16;
        Vector3 up = Vector3.Up * (MotionStep.BodyHeight / (float)MotionMath.SubunitsPerTile * TileSpace.TileSize), last = feet + Vector3.Right * radius;
        for (int i = 1; i <= sides; i++)
        {
            (float sin, float cos) = MathF.SinCos(i * MathF.Tau / sides);
            Vector3 next = feet + new Vector3(cos * radius, 0f, sin * radius);
            Line(last, next, colour);
            Line(last + up, next + up, colour);
            if (posts && i % 4 == 0)
                Line(next, next + up, colour);
            last = next;
        }
    }

    // A box of a tile or a thing, around its middle on the floor.
    private void Box(Vector3 middle, in WalkBox box, Color colour, float stand = Clear)
    {
        const float unit = TileSpace.TileSize / MotionMath.SubunitsPerTile;
        Box(new Transform3D(Basis.Identity, middle), new Vector3(box.West * unit, box.Bottom * unit, -box.North * unit),
            new Vector3(box.East * unit, box.Top >= WalkTile.Full ? TileSpace.LevelHeight - 4 * Clear : box.Top * unit, -box.South * unit), colour, stand);
    }

    private void Box(in Transform3D place, Vector3 min, Vector3 max, Color colour, float stand = Clear)
    {
        min -= Vector3.One * stand;
        max += Vector3.One * stand;
        for (int i = 0; i < 8; i++)
            for (int axis = 1; axis <= 4; axis <<= 1)
                if ((i & axis) == 0)
                    Line(place * Corner(i), place * Corner(i | axis), colour);
        Vector3 Corner(int i) => new((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z);
    }

    private void Label(Vector3 at, string text, Color colour)
    {
        if (_labelsUsed == _labels.Count)
        {
            var made = new Label3D
            {
                CastShadow = ShadowCastingSetting.Off, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, IgnoreOcclusionCulling = true, FixedSize = true,
                PixelSize = 0.0009f, FontSize = 32, OutlineSize = 10, OutlineModulate = new Color(0f, 0f, 0f, 0.9f), Shaded = false, RenderPriority = 12, OutlineRenderPriority = 11,
                Offset = new Vector2(0f, -45f), Layers = Light.LightLayer.MainViewLayer, // (under the point: over it is the crosshair)
            };
            _labels.Add(made);
            AddChild(made);
        }
        Label3D label = _labels[_labelsUsed++];
        (label.Position, label.Text, label.Modulate, label.Visible) = (at, text, colour, true);
    }
}
