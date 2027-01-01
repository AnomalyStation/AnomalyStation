using System.Linq;
using Godot;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Render;
using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Numeric = System.Numerics.Vector3;

namespace Anomaly.Client.Render;

// The airflow streams (D141, DEVIATION DV34; docs/ai/specs/apps.md 2.19). The server pushes things about by the wind of each tile; it sends the client that wind for the tiles around the
// player (ReplicaWorld.AirflowAt) and this draws it as streams of air.
//
// A stream follows one line of the air (AirField.Trace), traced once from a random point of a tile with a wind: in arcs, together with the lines of the neighbouring tiles, out through
// the hole and on into space. A piece of the line, as long as the air comes in some half a second, runs along it as a ribbon that faces the camera: longer, wider and clearer where the
// wind is strong, thin and pale at its tail and where the wind dies down. The shader draws a few threads in it that wind about each other. Its colour is white, or the colour of the gas
// haze of the tile it starts in.
//
// The floor devices (vents, scrubbers) have streams of their own: out of the grate and over the floor, or from around it down into it.

/// <summary>The airflow streams around the player.</summary>
public partial class AirflowLayer : Node3D
{
    /// <summary>tg's push threshold for a human (pressure_resistance 25 in human_defines.dm; experience_pressure_difference moves it when the difference over 25 * 75 - 25 passes 25, i.e. above 16.7 kPa): the debug arrows mark it.</summary>
    public const float HumanPushKpa = 16.7f;

    private const int Segments = 16, Corners = 2 * (Segments + 1); // of a ribbon
    private const float PerRoot = 1.2f; // streams of a tile in view for each root of its wind in kPa
    private const float Unseen = 0.3f; // the share of them where the tile itself is out of view: they may come into it
    private const float LookAgain = 0.2f; // seconds between two looks at which tiles are near and in view
    private const float FadeIn = 0.35f, FadeOut = 0.45f; // seconds
    private const float TrailMin = 0.45f, TrailMax = 0.85f; // seconds of the way that a ribbon covers
    private const float Coast = 1.4f; // tiles a stream runs on past the last tile with a wind
    // The streams of a floor device are each born on its own, the gap to the next its share of the device's rate (the target count over the mean life) times a random factor
    // 1 +- SpawnJitter: neither do they come in waves nor die together.
    private const float SpawnJitter = 0.8f;
    private const float VentLife = 1.75f;
    private const float VentLengthScale = 0.55f;

    private ReplicaWorld _replica;
    private GasLayer _gas;
    private AirField _field;
    private readonly Dictionary<long, Vent> _vents = new();
    private readonly List<(int X, int Y, int Z, float Weight)> _sources = new(); // the tiles that streams start in, with the sum of the weights up to each
    private readonly List<Stream> _streams = new();
    private readonly List<AirField.Point> _line = new();
    private readonly RandomNumberGenerator _rng = new();
    private float _lookIn, _owed, _drift, _meanLife = 2f;
    private int _ventStreams;
    private MeshInstance3D _ribbons;
    private ArrayMesh _mesh;
    private MeshInstance3D _debug;
    private ImmediateMesh _debugMesh;
    private bool _debugDirty = true;
    private Vector3[] _vertices = Array.Empty<Vector3>();
    private Color[] _colors = Array.Empty<Color>();
    private Vector2[] _uvs = Array.Empty<Vector2>(), _uv2s = Array.Empty<Vector2>();
    private int[] _indices = Array.Empty<int>();
    private int _lastUsed;
    private Numeric _boundsMin, _boundsMax;
    private readonly Numeric[] _samples = new Numeric[Segments + 1];
    private readonly (float Alpha, float Width, float Behind)[] _look = new (float, float, float)[Segments + 1];

    /// <summary>Whether the streams are drawn and spawned (the dev menu; ANOMALY_AIRFLOW=0 turns them off at start).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The most streams alive at once.</summary>
    public int MaxStreams { get; set; } = 880;

    /// <summary>The most streams alive at once for one floor device (a vent or a scrubber).</summary>
    public int MaxPerVent { get; set; } = 37;

    /// <summary>Floor devices moving air now.</summary>
    public int VentCount => _vents.Count;

    /// <summary>Nothing starts farther than this from the camera, in tiles.</summary>
    public int SpawnDistance { get; set; } = 20;

    /// <summary>Draws the wind of every tile as an arrow on the floor (amber: above <see cref="HumanPushKpa"/>).</summary>
    public bool ShowDebug { get; set; }

    /// <summary>Tiles with a wind now.</summary>
    public int FlowCellCount => _field?.Flows.Count ?? 0;

    /// <summary>Streams alive now.</summary>
    public int StreamCount => _streams.Count;

    private sealed class AirMap(ReplicaWorld replica) : IAirMap
    {
        public bool IsSolid(int x, int y, int z) => z >= 1 && z <= replica.Map.Levels && replica.IsSolid(x, y, z); // (the replica calls what is over and under the map solid)
        public bool IsFloored(int x, int y, int z) => replica.IsFloored(x, y, z);
        public bool IsCovered(int x, int y, int z) => replica.IsCovered(x, y, z);
        public bool IsSpace(int x, int y, int z) => replica.TurfTypeAt(x, y, z)?.StartsWith("/turf/open/space", StringComparison.Ordinal) ?? true;
    }

    // A floor device moving air on its cell (a vent, a scrubber, an injector, a passive vent): out of it or into it.
    private sealed class Vent
    {
        public int X, Y, Z;
        public AirflowVentKind Kind;
        public float Kpa;
        public int Alive;
        public float SpawnTimer; // seconds to the next stream
    }

    // The points of a line in world metres, each with how strong the wind is there (0 to 1) and when the air is there.
    private sealed class Stream
    {
        public Numeric[] Points;
        public float[] Strengths, Times;
        public float Age, Trail, Alpha, Width, Seed;
        public Color Color;
        public Vent Vent; // the floor device it belongs to
        public int Hint; // the last point index found
        public float End => Times[^1];
    }

    public void Bind(ReplicaWorld replica, GasLayer gas)
    {
        _replica = replica;
        _gas = gas;
        _field = new AirField(new AirMap(replica));
        _replica.AirflowChanged += OnAirflowChanged;
        _replica.MapGrown += OnMapGrown;
        _rng.Randomize();
        _mesh = new ArrayMesh();
        _ribbons = new MeshInstance3D
        {
            Name = "AirflowRibbons",
            Mesh = _mesh,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/airflow_streams.gdshader") },
            ExtraCullMargin = 16f,
        };
        AddChild(_ribbons);
        _debugMesh = new ImmediateMesh();
        _debug = new MeshInstance3D
        {
            Name = "AirflowDebug",
            Mesh = _debugMesh,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            // drawn over everything (the floor's own surface lies a little above its level, and 1-pixel lines were lost on
            // a light floor: the owner, 2026-10-14), see-through enough to read the floor under it
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                VertexColorUseAsAlbedo = true,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                NoDepthTest = true,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                RenderPriority = 10,
            },
            Visible = false,
        };
        AddChild(_debug);
        if (System.Environment.GetEnvironmentVariable("ANOMALY_AIRFLOW") == "0") Enabled = false;
        if (System.Environment.GetEnvironmentVariable("ANOMALY_AIRFLOW_DEBUG") == "1") ShowDebug = true;
        Reload();
    }

    public override void _ExitTree()
    {
        if (_replica == null) return;
        _replica.AirflowChanged -= OnAirflowChanged;
        _replica.MapGrown -= OnMapGrown;
    }

    // Version 110: a wider map moved every cell's key; a map that only gained levels keeps them.
    private void OnMapGrown(MapGrowth growth)
    {
        if (growth.Relaid) Reload();
    }

    /// <summary>Takes every cell from the replica again.</summary>
    public void Reload()
    {
        _field.Clear();
        _vents.Clear();
        if (_replica?.Map == null) return;
        _field.LevelTiles = TileSpace.LevelHeight / TileSpace.TileSize;
        foreach ((int x, int y, int z, ushort cell) in _replica.AirflowCells)
            Take(x, y, z, cell);
        foreach ((int x, int y, int z, byte cell) in _replica.AirflowVentCells)
            TakeVent(x, y, z, cell);
        _debugDirty = true;
    }

    private void OnAirflowChanged(IReadOnlyList<(int X, int Y, int Z)> cells)
    {
        if (_replica.Map == null) return;
        foreach ((int x, int y, int z) in cells)
        {
            Take(x, y, z, _replica.AirflowAt(x, y, z));
            TakeVent(x, y, z, _replica.AirflowVentAt(x, y, z));
        }
        _debugDirty = true;
    }

    private void TakeVent(int x, int y, int z, byte cell)
    {
        long key = TileKey.Of(x, y, z);
        if (cell == Airflow.Clear)
        {
            _vents.Remove(key);
            return;
        }
        if (!_vents.TryGetValue(key, out Vent vent))
            _vents[key] = vent = new Vent { X = x, Y = y, Z = z };
        vent.Kind = AirflowVents.KindOf(cell);
        vent.Kpa = Airflow.KpaOf(Airflow.LevelOf(cell));
    }

    private void Take(int x, int y, int z, ushort cell)
    {
        (float east, float north, float up) = Airflow.WayOf(cell);
        _field.Set(x, y, z, new Numeric(east, north, up), Airflow.KpaOf(Airflow.LevelOf(cell)));
    }

    private bool IsOpenFloor(int x, int y, int z) =>
        _replica.TurfTypeAt(x, y, z) is { } type && type.StartsWith("/turf/open/", StringComparison.Ordinal)
        && !type.StartsWith("/turf/open/space", StringComparison.Ordinal) && !type.StartsWith("/turf/open/openspace", StringComparison.Ordinal);

    private static Aabb CellBox(int x, int y, int z)
    {
        float t = TileSpace.TileSize;
        return new Aabb(new Vector3(TileSpace.WorldX(x) - t / 2, TileSpace.WorldY(z), TileSpace.WorldZ(y) - t / 2), new Vector3(t, TileSpace.LevelHeight, t));
    }

    // ---- the frame ----

    public override void _Process(double delta)
    {
        using var frameProbe = Anomaly.Client.Dev.FrameProbe.Scope("AirflowLayer._Process");
        if (_mesh == null) return;
        float dt = (float)Math.Min(delta, 0.1);
        _debug.Visible = ShowDebug;
        if (ShowDebug && _debugDirty) DrawDebug();
        else if (!ShowDebug) _debugDirty = true;

        Camera3D camera = GetViewport()?.GetCamera3D();
        if (Enabled && camera != null) Spawn(camera, dt);
        for (int i = _streams.Count - 1; i >= 0; i--)
        {
            Stream s = _streams[i];
            s.Age += dt;
            if (Enabled && s.Age < s.End + s.Trail) continue;
            if (s.Vent != null)
            {
                s.Vent.Alive--;
                _ventStreams--;
            }
            _streams[i] = _streams[^1];
            _streams.RemoveAt(_streams.Count - 1);
        }
        Build(camera);
    }

    private void Spawn(Camera3D camera, float dt)
    {
        Vector3 eye = camera.GlobalPosition;
        float reach = SpawnDistance * TileSpace.TileSize;
        _drift = (_drift + dt * 0.35f) % 1000f;
        foreach (Vent vent in _vents.Values)
            SpawnAt(vent, eye, reach, dt);
        if ((_lookIn -= dt) <= 0f)
        {
            _lookIn = LookAgain;
            Look(camera, eye, reach);
        }
        float sum = _sources.Count > 0 ? _sources[^1].Weight : 0f;
        int target = Math.Min(MaxStreams - _ventStreams, (int)MathF.Ceiling(sum * PerRoot)), alive = _streams.Count - _ventStreams;
        // each born on its own at a random moment: as many as die, more where a wind has just begun
        _owed = Math.Min(_owed + Math.Max(target / _meanLife, (target - alive) * 1.5f) * dt * _rng.RandfRange(0f, 2f), 12f);
        for (; _owed >= 1f && alive < target; alive++, _owed--)
            Start(eye, reach, sum);
    }

    // The tiles that are near, those in view first of all.
    private void Look(Camera3D camera, Vector3 eye, float reach)
    {
        _sources.Clear();
        Godot.Collections.Array<Plane> frustum = camera.GetFrustum();
        float sum = 0f;
        foreach (((int x, int y, int z), AirField.Flow flow) in _field.Flows)
        {
            Aabb box = CellBox(x, y, z);
            if (box.GetCenter().DistanceSquaredTo(eye) > reach * reach) continue;
            sum += MathF.Sqrt(flow.Kpa) * (InFrustum(frustum, box) ? 1f : Unseen);
            _sources.Add((x, y, z, sum));
        }
    }

    private void Start(Vector3 eye, float reach, float sum)
    {
        float pick = _rng.Randf() * sum;
        int low = 0, high = _sources.Count - 1;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (_sources[middle].Weight < pick) low = middle + 1;
            else high = middle;
        }
        (int x, int y, int z, _) = _sources[low];
        _field.Trace(new Numeric(x + _rng.RandfRange(-0.46f, 0.46f), y + _rng.RandfRange(-0.46f, 0.46f), z + _rng.RandfRange(0.05f, 0.95f)), _drift, Coast * _rng.RandfRange(0.6f, 1f), _line);
        if (_line.Count < 5) return;
        var s = new Stream { Points = new Numeric[_line.Count], Strengths = new float[_line.Count], Times = new float[_line.Count] };
        for (int i = 0; i < _line.Count; i++)
        {
            AirField.Point p = _line[i];
            s.Points[i] = new Numeric(TileSpace.WorldX(p.At.X), TileSpace.WorldY(1) + (p.At.Z - 1f) * TileSpace.LevelHeight, TileSpace.WorldZ(p.At.Y));
            s.Strengths[i] = Math.Clamp(MathF.Sqrt(p.Kpa / 90f), 0f, 1f);
            s.Times[i] = p.Time;
        }
        s.Trail = _rng.RandfRange(TrailMin, TrailMax);
        s.Alpha = Mathf.Lerp(0.1f, 1.15f, MathF.Pow(_rng.Randf(), 1.5f)); // a few clear ones among many faint ones, side by side in a hole too
        s.Width = _rng.RandfRange(0.6f, 1.25f);
        s.Seed = _rng.Randf() * 100f;
        s.Color = ColorOfCell(x, y, z);
        _meanLife = Mathf.Lerp(_meanLife, s.End + s.Trail, 0.03f);
        _streams.Add(s);
    }

    // ---- a floor device's streams ----

    private void SpawnAt(Vent vent, Vector3 eye, float reach, float dt)
    {
        if (CellBox(vent.X, vent.Y, vent.Z).GetCenter().DistanceSquaredTo(eye) > reach * reach) return;
        int target = (int)(MaxPerVent * Math.Max(0.4f, VentStrength(vent)));
        float gap = VentLife / Math.Max(1, target);
        vent.SpawnTimer -= dt;
        for (int n = 0; n < 8 && vent.SpawnTimer <= 0 && vent.Alive < target && _streams.Count < MaxStreams; n++)
        {
            vent.SpawnTimer += gap * _rng.RandfRange(1f - SpawnJitter, 1f + SpawnJitter);
            if (!TrySpawnVent(vent)) continue;
            vent.Alive++;
            _ventStreams++;
        }
        vent.SpawnTimer = Math.Max(vent.SpawnTimer, -gap); // a device at its count (or a frame too long) owes at most one gap: no burst when room frees up
    }

    // How far, in tiles, a floor device's streams reach from its grate: further for more air.
    private static float VentReach(Vent vent) => VentLengthScale * (0.8f + 1.4f * VentStrength(vent));

    // A floor device moves far less air per cycle than a breach (a scrubber at work makes 1 to 5 kPa in its cell, a vent
    // refilling a vacuum tens): its own scale, so a working scrubber is seen at all.
    private static float VentStrength(Vent vent) => Math.Clamp(vent.Kpa / 6f, 0f, 1f);

    // Out of the grate: born on it, rising a little and spreading over the floor in all directions (bent by the room's flow
    // where there is one), slowing and fading. Into the grate: born in the air around it (in the same room: open floor all the
    // way), drawn to the point of the grate nearest to where it starts, faster as it nears it, and down through the floor.
    private bool TrySpawnVent(Vent vent)
    {
        float top = TileSpace.LevelHeight / TileSpace.TileSize;
        float strength = VentStrength(vent);
        float span = VentReach(vent);
        for (int attempt = 0; attempt < 4; attempt++)
        {
            var points = new List<Vector3>(48);
            var speeds = new List<float>(48);
            float speed = 0.35f + 0.35f * MathF.Sqrt(vent.Kpa); // tiles per second
            if (vent.Kind == AirflowVentKind.Out)
            {
                float angle = _rng.Randf() * MathF.Tau, radius = MathF.Sqrt(_rng.Randf()) * 0.28f;
                var p = new Vector3(vent.X + MathF.Cos(angle) * radius, vent.Y + MathF.Sin(angle) * radius, 0.02f);
                var radial = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                float rise = _rng.RandfRange(0.6f, 1.4f), curl = _rng.RandfRange(-0.25f, 0.25f);
                int steps = (int)(span * _rng.RandfRange(0.7f, 1.2f) / AirField.Step);
                for (int i = 0; i <= steps; i++)
                {
                    points.Add(p);
                    speeds.Add(speed);
                    Vector2 field = Wind(p, vent.Z);
                    Vector2 flat = radial + (field.LengthSquared() > 1e-6f ? field * 0.6f : Vector2.Zero);
                    flat = flat.Rotated(curl * i * AirField.Step);
                    var dir = new Vector3(flat.X, flat.Y, rise).Normalized();
                    Vector3 next = p + dir * AirField.Step;
                    next.Z = Math.Clamp(next.Z, 0.01f, top - 0.05f);
                    if (!IsOpenFloor((int)MathF.Round(next.X), (int)MathF.Round(next.Y), vent.Z)) break;
                    p = next;
                    rise *= 0.82f;
                    speed *= 0.97f;
                }
            }
            else
            {
                float angle = _rng.Randf() * MathF.Tau, radius = _rng.RandfRange(0.5f, span + 0.5f); // outside the grate
                var p = new Vector3(vent.X + MathF.Cos(angle) * radius, vent.Y + MathF.Sin(angle) * radius,
                    (0.04f + MathF.Pow(_rng.Randf(), 1.4f) * 0.7f) * top);
                if (!LineOpen(p, vent)) continue;
                // the grate is about half the tile: the point of it nearest to the start, jittered
                var target = new Vector3(vent.X + Math.Clamp(p.X - vent.X, -0.22f, 0.22f) + _rng.RandfRange(-0.06f, 0.06f),
                    vent.Y + Math.Clamp(p.Y - vent.Y, -0.22f, 0.22f) + _rng.RandfRange(-0.06f, 0.06f), 0f);
                for (int i = 0; i < 80; i++)
                {
                    points.Add(p);
                    Vector3 to = target - p;
                    float distance = to.Length();
                    speeds.Add(speed * (1f + 0.8f / (distance + 0.4f)));
                    if (distance < AirField.Step) break;
                    Vector2 field = Wind(p, vent.Z);
                    float pull = Math.Clamp(1.1f - distance / (span + 1f), 0.6f, 1f);
                    Vector3 flow = field.LengthSquared() > 1e-6f ? new Vector3(field.X, field.Y, 0) : Vector3.Zero;
                    p += ((to / distance) * pull + flow * (1 - pull)).Normalized() * AirField.Step;
                }
                for (int i = 1; i <= 3; i++) // down through the grate
                {
                    points.Add(target + new Vector3(0, 0, -0.1f * i));
                    speeds.Add(speed * 1.5f);
                }
            }
            if (points.Count < 4) continue;
            _streams.Add(new Stream
            {
                Points = points.Select(p => new Numeric(TileSpace.WorldX(p.X), TileSpace.WorldY(vent.Z) + p.Z * TileSpace.TileSize, TileSpace.WorldZ(p.Y))).ToArray(),
                Strengths = Enumerable.Repeat(0.3f + 0.4f * strength, points.Count).ToArray(),
                Times = speeds.Select((_, i) => speeds.Take(i).Sum(tiles => AirField.Step / tiles)).ToArray(),
                Trail = _rng.RandfRange(TrailMin, TrailMax),
                Alpha = _rng.RandfRange(0.7f, 1f),
                Width = _rng.RandfRange(0.5f, 0.9f),
                Seed = _rng.Randf() * 100f,
                Color = ColorOfCell(vent.X, vent.Y, vent.Z),
                Vent = vent,
            });
            return true;
        }
        return false;
    }

    // The way of the wind over a floor device's streams, at a point in tiles from its level's floor.
    private Vector2 Wind(Vector3 p, int z)
    {
        Numeric way = _field.At(new Numeric(p.X, p.Y, z + 0.5f)).Way;
        return new Vector2(way.X, way.Y);
    }

    // Open floor on every cell between a point and a device's cell (a stream into a grate comes from its own room).
    private bool LineOpen(Vector3 from, Vent vent)
    {
        for (int i = 0; i <= 6; i++)
        {
            float t = i / 6f;
            int x = (int)MathF.Round(from.X + (vent.X - from.X) * t), y = (int)MathF.Round(from.Y + (vent.Y - from.Y) * t);
            if (!IsOpenFloor(x, y, vent.Z)) return false;
        }
        return true;
    }

    private static bool InFrustum(Godot.Collections.Array<Plane> planes, Aabb box)
    {
        Vector3 c = box.GetCenter(), e = box.Size / 2;
        foreach (Plane p in planes)
        {
            // Godot's frustum planes face outward: a box wholly on the outer side of one is out of view
            float r = e.X * Math.Abs(p.Normal.X) + e.Y * Math.Abs(p.Normal.Y) + e.Z * Math.Abs(p.Normal.Z);
            if (p.DistanceTo(c) > r) return false;
        }
        return true;
    }

    // White, or the colour of the gas haze where the stream starts (tg's gas sprites' mean colour, more saturated: the
    // haze itself lies over the stream and would wash a pale tint out to white). Even a thin haze colours it clearly.
    private Color ColorOfCell(int x, int y, int z)
    {
        var white = new Color(0.93f, 0.96f, 1f);
        if (_gas == null || !_gas.TryGetLook(x, y, z, out Color gas, out float opacity) || opacity < 0.02f) return white;
        Color vivid = Color.FromHsv(gas.H, Math.Min(1f, gas.S * 1.8f + 0.15f), Math.Max(gas.V, 0.75f));
        return white.Lerp(vivid, Math.Clamp(0.5f + opacity * 2f, 0f, 0.95f));
    }

    // ---- the ribbons ----

    private static int IndexAt(Stream s, float time)
    {
        int i = Math.Clamp(s.Hint, 0, s.Times.Length - 2);
        while (i > 0 && s.Times[i] > time) i--;
        while (i < s.Times.Length - 2 && s.Times[i + 1] < time) i++;
        s.Hint = i;
        return i;
    }

    private void Build(Camera3D camera)
    {
        int need = _streams.Count * Corners;
        if (need == 0 || camera == null)
        {
            if (_lastUsed > 0) _mesh.ClearSurfaces();
            _lastUsed = 0;
            _ribbons.Visible = false;
            return;
        }
        if (_vertices.Length < need)
        {
            int ribbons = Math.Max(_streams.Count * 5 / 4, 64), capacity = ribbons * Corners;
            _vertices = new Vector3[capacity];
            _colors = new Color[capacity];
            _uvs = new Vector2[capacity];
            _uv2s = new Vector2[capacity];
            _indices = new int[ribbons * Segments * 6];
            for (int r = 0, n = 0; r < ribbons; r++)
                for (int k = 0; k < Segments; k++)
                {
                    int at = r * Corners + 2 * k; // two corners a sample
                    foreach (int corner in (ReadOnlySpan<int>)[0, 1, 3, 0, 3, 2])
                        _indices[n++] = at + corner;
                }
            _lastUsed = capacity;
        }
        // (System.Numerics here: some ten thousand points a frame)
        Vector3 from = camera.GlobalPosition;
        var eye = new Numeric(from.X, from.Y, from.Z);
        _boundsMin = new Numeric(float.MaxValue);
        _boundsMax = -_boundsMin;
        int v = 0;
        foreach (Stream s in _streams)
        {
            float head = Math.Min(s.Age, s.End), tail = Math.Max(0f, s.Age - s.Trail);
            if (head - tail < 0.02f)
                continue;
            for (int k = 0; k <= Segments; k++)
            {
                float along = (float)k / Segments, time = tail + (head - tail) * along;
                int i = IndexAt(s, time);
                float t = Math.Clamp((time - s.Times[i]) / (s.Times[i + 1] - s.Times[i]), 0f, 1f), strength = s.Strengths[i] + (s.Strengths[i + 1] - s.Strengths[i]) * t;
                _samples[k] = Numeric.Lerp(s.Points[i], s.Points[i + 1], t);
                float back = (s.Age - time) / s.Trail; // 0 at the head, 1 at the tail
                float body = Math.Min(back / 0.12f, 1f) * (1f - back) * (1f - back) * 1.5f;
                float shown = Math.Clamp(time / FadeIn, 0f, 1f) * Math.Clamp((s.End - time) / FadeOut, 0f, 1f);
                _look[k] = (s.Alpha * body * shown * (0.15f + 0.42f * strength), s.Width * (0.035f + 0.045f * strength) * (0.45f + 0.55f * MathF.Sqrt(Math.Max(0f, 1f - back))), s.Age - time);
            }
            for (int k = 0; k <= Segments; k++)
            {
                Numeric p = _samples[k], side = Side(_samples[Math.Max(k - 1, 0)], _samples[Math.Min(k + 1, Segments)], p, eye, out float seen) * _look[k].Width;
                Color color = new(s.Color, _look[k].Alpha * Math.Clamp((seen - 0.12f) * 2.5f, 0f, 1f)); // (end-on, as from behind a hole, streams would curl up into a bright knot)
                Vector2 at = new(s.Seed, _look[k].Behind);
                Put(v++, p - side, color, new Vector2(0, 0), at);
                Put(v++, p + side, color, new Vector2(0, 1), at);
            }
        }
        // what last frame used beyond this frame's end collapses to nothing
        if (v < _lastUsed) Degenerate(v, _lastUsed - v);
        _lastUsed = v;

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _vertices;
        arrays[(int)Mesh.ArrayType.Color] = _colors;
        arrays[(int)Mesh.ArrayType.TexUV] = _uvs;
        arrays[(int)Mesh.ArrayType.TexUV2] = _uv2s;
        arrays[(int)Mesh.ArrayType.Index] = _indices;
        _mesh.ClearSurfaces();
        _mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        // the box the culling uses, from the ribbons themselves (a tight one, and never a NaN's point at the origin)
        if (_boundsMin.X <= _boundsMax.X && float.IsFinite(_boundsMin.X + _boundsMin.Y + _boundsMin.Z + _boundsMax.X + _boundsMax.Y + _boundsMax.Z))
            _ribbons.CustomAabb = new Aabb(new Vector3(_boundsMin.X, _boundsMin.Y, _boundsMin.Z), new Vector3(_boundsMax.X - _boundsMin.X, _boundsMax.Y - _boundsMin.Y, _boundsMax.Z - _boundsMin.Z)).Grow(0.25f);
        _ribbons.Visible = true;
    }

    private void Put(int i, Numeric p, Color c, Vector2 uv, Vector2 uv2)
    {
        _boundsMin = Numeric.Min(_boundsMin, p);
        _boundsMax = Numeric.Max(_boundsMax, p);
        _vertices[i] = new Vector3(p.X, p.Y, p.Z);
        _colors[i] = c;
        _uvs[i] = uv;
        _uv2s[i] = uv2;
    }

    private int Degenerate(int from, int count)
    {
        int end = Math.Min(from + count, _vertices.Length);
        for (int i = from; i < end; i++)
        {
            _vertices[i] = Vector3.Zero;
            _colors[i] = new Color(0, 0, 0, 0);
        }
        return end;
    }

    // The ribbon's half-width direction at p: across the path and across the line of sight; and how far from its side the path is seen there, 0 end-on to 1.
    private static Numeric Side(Numeric before, Numeric after, Numeric p, Numeric eye, out float seen)
    {
        Numeric path = after - before, sight = eye - p, side = Numeric.Cross(path, sight);
        float length = side.Length();
        seen = length / MathF.Sqrt(MathF.Max(path.LengthSquared() * sight.LengthSquared(), 1e-12f));
        return length > 1e-6f ? side / length : Numeric.UnitY;
    }

    // ---- the debug view ----

    private void DrawDebug()
    {
        _debugDirty = false;
        _debugMesh.ClearSurfaces();
        if (_field.Flows.Count == 0 && _vents.Count == 0) return;
        _debugMesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        float t = TileSpace.TileSize;
        var weak = new Color(0.2f, 0.85f, 0.7f, 0.9f);
        var strong = new Color(1f, 0.62f, 0.1f, 0.95f);
        foreach (((int x, int y, int z), AirField.Flow flow) in _field.Flows)
        {
            Color color = flow.Kpa >= HumanPushKpa ? strong : weak;
            var center = new Vector3(TileSpace.WorldX(x), TileSpace.WorldY(z) + 0.05f, TileSpace.WorldZ(y));
            float size = 0.35f + 0.65f * Math.Clamp(flow.Kpa / 40f, 0f, 1f); // a stronger flow, a bigger arrow
            if (Math.Abs(flow.Way.Z) > 0.8f)
            {
                // a diamond: the air goes through the floor or the ceiling here
                float r = 0.3f * t * size;
                Quad(center + new Vector3(-r, 0, 0), center + new Vector3(0, 0, -r), center + new Vector3(r, 0, 0), center + new Vector3(0, 0, r), color);
                continue;
            }
            Vector3 d = new Vector3(flow.Way.X, 0, -flow.Way.Y).Normalized(); // north is -Z
            var side = new Vector3(-d.Z, 0, d.X);
            float half = 0.42f * t * size, shaft = 0.05f * t, head = 0.16f * t * Math.Max(size, 0.6f), headLength = 0.22f * t * Math.Max(size, 0.6f);
            Vector3 tail = center - d * half, tip = center + d * half, neck = tip - d * headLength;
            Quad(tail - side * shaft, tail + side * shaft, neck + side * shaft, neck - side * shaft, color);
            Triangle(neck - side * head, neck + side * head, tip, color);
        }
        foreach (Vent vent in _vents.Values)
        {
            // a ring of four arrows at the grate: outward for air out of it, inward for air into it
            var center = new Vector3(TileSpace.WorldX(vent.X), TileSpace.WorldY(vent.Z) + 0.05f, TileSpace.WorldZ(vent.Y));
            Color color = vent.Kind == AirflowVentKind.Out ? new Color(0.45f, 1f, 0.45f, 0.95f) : new Color(0.45f, 0.65f, 1f, 0.95f);
            float size = 0.5f + 0.5f * VentStrength(vent);
            foreach (Vector3 d in new[] { new Vector3(1, 0, 0), new Vector3(-1, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 0, -1) })
            {
                var side = new Vector3(-d.Z, 0, d.X);
                Vector3 near = center + d * 0.12f * t, far = center + d * 0.42f * t * size;
                Vector3 tip = vent.Kind == AirflowVentKind.Out ? far : near, back = vent.Kind == AirflowVentKind.Out ? near : far;
                Vector3 along = (tip - back).Normalized();
                Triangle(tip, tip - along * 0.12f * t + side * 0.08f * t, tip - along * 0.12f * t - side * 0.08f * t, color);
                Quad(back - side * 0.025f * t, back + side * 0.025f * t, tip - along * 0.1f * t + side * 0.025f * t, tip - along * 0.1f * t - side * 0.025f * t, color);
            }
        }
        _debugMesh.SurfaceEnd();
    }

    private void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
    {
        _debugMesh.SurfaceSetColor(color);
        _debugMesh.SurfaceAddVertex(a);
        _debugMesh.SurfaceSetColor(color);
        _debugMesh.SurfaceAddVertex(b);
        _debugMesh.SurfaceSetColor(color);
        _debugMesh.SurfaceAddVertex(c);
    }

    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        Triangle(a, b, c, color);
        Triangle(a, c, d, color);
    }
}
