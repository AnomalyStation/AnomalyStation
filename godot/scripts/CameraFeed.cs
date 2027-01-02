using System.Linq;
using Anomaly.Client.Light;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;
using Godot;
using Cell = (int X, int Y, int Z);

namespace Anomaly.Client;

// DEVIATION(DV1109): a map control has its own world. Sharing the main world also shared the
// player's stack, hidden chunk parents and actor visibility. Share only the art and instance data.
// DEVIATION(DV1737): a camera's world has the real walls, floors and ceilings as far as the picture reaches and the lamps
// the camera sees, with their shadows; things and people only on the tiles it sees.
internal sealed class CameraFeed
{
    private const double LightEvery = 0.25;
    private const int PropTicks = 4; // things lying about are looked up five times a second, the people every frame

    // One MultiMesh of the main world as this one draws it: the parts on the seen tiles alone.
    private sealed class PropGroup
    {
        public MultiMeshInstance3D Node;
        public readonly List<PropInstance> Parts = new();
        public float[] Sent = Array.Empty<float>();
        public bool Usable;
        public long Seen;
    }

    private readonly MapRenderer _map;
    private readonly EntityLayer _entities;
    private readonly LightLayer.FeedLights _lights;
    private readonly Node3D _tiles = new(), _objects = new();
    private readonly List<MeshInstance3D> _actors = new();
    private readonly HashSet<long> _replaced = new();
    private readonly Dictionary<MultiMeshInstance3D, PropGroup> _props = new();
    private readonly Dictionary<Cell, (Node3D Root, int Version)> _walls = new();
    private HashSet<Cell> _cells = new();
    private readonly HashSet<Cell> _chunks = new();
    private (long Id, int X, int Y, int Z, string Cells) _selection;
    private ViewArea? _area;
    private Cell _eye;
    private bool _overhead;
    private int _staticVersion, _tileVersion = -1;
    private long _tick = -1, _pass;
    private double _lightAt;

    internal CameraFeed(SubViewport viewport, MapRenderer map, EntityLayer entities, LightLayer light)
    {
        (_map, _entities) = (map, entities);
        viewport.World3D = new World3D();
        viewport.AddChild(_tiles);
        viewport.AddChild(_objects);
        _lights = new LightLayer.FeedLights(light, viewport);
    }

    internal ReplicaWorld Replica => _map.FeedReplica;
    internal bool OpenBelow(int x, int y, int z) => _map.OpenBelow(x, y, z);

    /// <summary>The mean light before the camera, 0 to 1 (<see cref="NightVision"/>).</summary>
    internal float Light => _lights.Light;

    internal bool ShowCamera(ReplicaWorld replica, EntityState state, string encoded)
    {
        if (replica != _map.FeedReplica)
            return false;
        var key = (state.Id, state.X, state.Y, state.Z, encoded);
        if (_selection != key)
        {
            _selection = key;
            _eye = (state.X, state.Y, state.Z);
            _cells = CameraViewPose.FeedCells(encoded, state.X, state.Y, state.Z, replica.Map);
            SelectChunks(replica.Map);
        }
        return Refresh(replica);
    }

    internal bool ShowArea(ViewArea area, long hidden, bool overhead)
    {
        ReplicaWorld world = _map.FeedReplica;
        if (world?.Map == null)
            return false;
        if (_area != area || _staticVersion != world.StaticVersion || _selection.Id != hidden || _overhead != overhead)
        {
            _area = area;
            _selection.Id = hidden;
            _overhead = overhead;
            _staticVersion = world.StaticVersion;
            _eye = MulticamAim.Centre(area);
            _cells = overhead ? CameraViewPose.AreaCells(area, world.Map, world.StaticChunks, world.IsObscured)
                : CameraViewPose.EyeCells(_eye, world.Map, world.StaticChunks, world.IsObscured);
            SelectChunks(world.Map);
        }
        return Refresh(world);
    }

    private void SelectChunks(MapGrid map)
    {
        _chunks.Clear();
        foreach (var cell in _cells)
            _chunks.Add((ChunkPlanner.ChunkIndex(cell.X), ChunkPlanner.ChunkIndex(cell.Y), cell.Z));
        if (!_overhead && _cells.Count > 0)
        {
            // the walls go on past the sight on the camera's own level, and a chunk past it on the others
            foreach (Cell chunk in new List<Cell>(_chunks))
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        _chunks.Add((chunk.X + dx, chunk.Y + dy, chunk.Z));
            const int reach = CameraViewPose.DrawnReach;
            for (int cy = ChunkPlanner.ChunkIndex(Math.Max(1, _eye.Y - reach)); cy <= ChunkPlanner.ChunkIndex(Math.Min(map.Height, _eye.Y + reach)); cy++)
                for (int cx = ChunkPlanner.ChunkIndex(Math.Max(1, _eye.X - reach)); cx <= ChunkPlanner.ChunkIndex(Math.Min(map.Width, _eye.X + reach)); cx++)
                    _chunks.Add((cx, cy, _eye.Z));
        }
        _tick = _tileVersion = -1;
        _lightAt = 0;
    }

    private bool Refresh(ReplicaWorld world)
    {
        if (_cells.Count == 0 || !world.HasSnapshot || world.IsDesynced)
            return false;
        _map.RequestFeedTiles(_chunks);
        if (_tileVersion != _map.FeedTileVersion)
        {
            _tileVersion = _map.FeedTileVersion;
            if (_overhead)
                _map.DrawFeedTiles(_cells, _chunks, _tiles);
            else
                ShareWalls();
        }
        if (_tick < 0 || world.Tick - _tick >= PropTicks || world.Tick < _tick)
        {
            _tick = world.Tick;
            _entities.FeedReplacements(_replaced);
            if (_area.HasValue && _selection.Id != 0)
                _replaced.Add(_selection.Id);
            DrawProps();
        }
        if (!_overhead)
        {
            double now = Time.GetTicksMsec() / 1000.0;
            if (now >= _lightAt)
            {
                _lightAt = now + LightEvery;
                _lights.Select(_cells, _eye);
            }
            _lights.Step();
        }
        _entities.DrawFeedActors(_cells, _objects, _actors, _replaced, _overhead, !_overhead && _lights.Shadows);
        return true;
    }

    // The chunks' own MultiMeshes, shared: a wall built or an animated floor changes here with the main world's.
    private void ShareWalls()
    {
        foreach (Cell gone in _walls.Keys.Where(c => !_chunks.Contains(c)).ToList())
        {
            _walls[gone].Root.QueueFree();
            _walls.Remove(gone);
        }
        foreach (Cell chunk in _chunks)
        {
            int version = _map.FeedChunkVersion(chunk);
            if (version == 0 || _walls.TryGetValue(chunk, out var had) && had.Version == version)
                continue;
            if (had.Root == null)
                _tiles.AddChild(had.Root = new Node3D());
            _map.ShareTiles(chunk, had.Root);
            _walls[chunk] = (had.Root, version);
        }
    }

    // A group is sent to the engine only when a part of it changed: a shadow caster sent again has its lamps' shadows drawn again.
    private void DrawProps()
    {
        _pass++;
        _map.CollectFeedProps(_cells, _selection.Id, _replaced, this);
        Span<float> v = stackalloc float[MultiMeshBuffer.Stride];
        foreach ((MultiMeshInstance3D source, PropGroup group) in _props)
        {
            if (group.Seen != _pass || group.Parts.Count == 0)
            {
                if (_pass - group.Seen > 100)
                {
                    group.Node?.QueueFree();
                    _props.Remove(source); // .NET allows a removal while enumerating
                }
                else if (group.Node != null)
                    group.Node.Visible = false;
                continue;
            }
            if (group.Node == null)
                _objects.AddChild(group.Node = new MultiMeshInstance3D
                {
                    Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true },
                });
            MultiMeshInstance3D copy = group.Node;
            copy.Visible = true;
            copy.Transform = source.GlobalTransform;
            copy.MaterialOverride = source.MaterialOverride;
            copy.CastShadow = source.CastShadow;
            MultiMesh multi = copy.Multimesh;
            Mesh mesh = source.Multimesh.Mesh;
            if (multi.Mesh != mesh)
                multi.Mesh = mesh;
            if (copy.CustomAabb != source.CustomAabb)
                copy.CustomAabb = multi.CustomAabb = source.CustomAabb;
            var buffer = new float[group.Parts.Count * MultiMeshBuffer.Stride];
            for (int i = 0; i < group.Parts.Count; i++)
            {
                PropInstance part = group.Parts[i];
                Basis b = part.Transform.Basis;
                Vector3 o = part.Transform.Origin;
                (v[0], v[1], v[2]) = (b.Row0.X, b.Row0.Y, b.Row0.Z);
                (v[3], v[4], v[5]) = (b.Row1.X, b.Row1.Y, b.Row1.Z);
                (v[6], v[7], v[8]) = (b.Row2.X, b.Row2.Y, b.Row2.Z);
                (v[9], v[10], v[11]) = (o.X, o.Y, o.Z);
                (v[12], v[13], v[14], v[15]) = (part.Color.R, part.Color.G, part.Color.B, part.Color.A);
                (v[16], v[17], v[18], v[19]) = (part.Custom.R, part.Custom.G, part.Custom.B, part.Custom.A);
                MultiMeshBuffer.Write(buffer, i, v);
            }
            if (buffer.AsSpan().SequenceEqual(group.Sent))
                continue;
            if (group.Sent.Length != buffer.Length)
                multi.InstanceCount = group.Parts.Count;
            multi.Buffer = group.Sent = buffer;
        }
    }

    internal void Add(MultiMeshInstance3D source, PropInstance part)
    {
        if (source == null)
            return;
        if (!_props.TryGetValue(source, out PropGroup group))
            _props[source] = group = new PropGroup();
        if (group.Seen != _pass)
        {
            group.Seen = _pass;
            group.Parts.Clear();
            group.Usable = source.Multimesh?.Mesh != null && source.Visible;
        }
        if (group.Usable)
            group.Parts.Add(part);
    }
}

public partial class MapRenderer
{
    internal ReplicaWorld FeedReplica => _replica;
    internal int FeedTileVersion => _feedTileVersion;
    internal int FeedChunkVersion(Cell chunk) => _feedChunkVersions.GetValueOrDefault(chunk);

    internal void ShareTiles(Cell chunk, Node3D root)
    {
        foreach (Node old in root.GetChildren())
        {
            root.RemoveChild(old);
            old.QueueFree();
        }
        if (!_turfNodes.TryGetValue(chunk, out Node3D turfs))
            return;
        foreach (MultiMeshInstance3D tiles in turfs.GetChildren().OfType<MultiMeshInstance3D>())
            if (tiles.Visible)
                root.AddChild(new MultiMeshInstance3D { Multimesh = tiles.Multimesh, MaterialOverride = tiles.MaterialOverride, CustomAabb = tiles.CustomAabb, CastShadow = tiles.CastShadow });
    }

    internal void RequestFeedTiles(HashSet<Cell> chunks) => _feedTurfs.Request(chunks, _turfDeferred, _turfDirty);

    internal void DrawFeedTiles(HashSet<Cell> cells, HashSet<Cell> chunks, Node3D root)
    {
        var tiles = new List<(TileCell, int, int, int, Color)>();
        Aabb? bounds = null;
        foreach (var chunk in chunks)
        {
            if (!_batches.TryGetValue(chunk, out ChunkBatch batch))
                continue;
            bounds = bounds?.Merge(batch.Bounds) ?? batch.Bounds;
            foreach (TileCell tile in batch.Plan.Tiles)
            {
                if (!cells.Contains((tile.X, tile.Y, tile.Z)) || tile.Shape == TileShape.Ceiling)
                    continue;
                (int page, int layer) = _tileKit.LayerOf(tile, _replica.TurfTypes);
                tiles.Add((tile, page, layer, _tileKit.SideLayerOf(tile, page, layer), FaceLayers(tile, page, layer)));
            }
        }
        AddTiles(root, tiles, _tileMesh, bounds ?? default, null);
        foreach (MultiMeshInstance3D node in root.GetChildren())
            node.CustomAabb = bounds ?? default;
    }

    internal void CollectFeedProps(HashSet<Cell> cells, long cameraId, HashSet<long> replaced, CameraFeed feed)
    {
        foreach (var cell in cells)
        {
            if (!_byCell.TryGetValue(cell, out List<StaticRecord> records))
                continue;
            foreach (StaticRecord record in records)
            {
                if (record.Entity == null || record.Entity.Id == cameraId || replaced.Contains(record.Entity.Id)
                    || !_replica.TryGet(record.Entity.Id, out ReplicaEntity entity))
                    continue;
                EntityState at = entity.State;
                if (!cells.Contains((at.X, at.Y, at.Z)))
                    continue;
                foreach (PropInstance part in record.Instances)
                    feed.Add(record.Batch.FocusSource(part), part);
                if (record.ShadowShapes != null)
                    foreach ((PropInstance shape, _) in record.ShadowShapes)
                        feed.Add(record.Batch.FocusSource(shape), shape);
            }
        }
    }
}

public partial class EntityLayer
{
    internal void FeedReplacements(HashSet<long> replaced)
    {
        replaced.Clear();
        foreach (Entry visual in _visuals.Values)
            if (visual.Entity.IsOverride && visual.Entity.VisHost != 0)
                replaced.Add(visual.Entity.VisHost);
    }

    internal void DrawFeedActors(HashSet<Cell> cells, Node3D root, List<MeshInstance3D> copies, HashSet<long> replaced, bool overhead, bool shadows)
    {
        int used = 0;
        foreach (Entry entry in _list)
        {
            if (!entry.HasPose || entry.IsVisual || !CameraViewPose.ContainsActor(cells, entry.Pose, entry.Entity.State))
                continue;
            // Require both server and interpolated positions inside the feed. Never copy outlines,
            // mirror-only instances, through-wall overlays or the parent's player-specific visibility.
            if (replaced.Contains(entry.Entity.Id) || !_replica.TryGet(entry.Entity.Id, out _)
                || entry.Billboard is not { Shown: true, OnTop: false, Raster: not null } picture
                || picture.GetChildCount() == 0 || picture.GetChild(0) is not MeshInstance3D source || source.Mesh == null)
                continue;
            if (used == copies.Count)
            {
                // as Billboard's: the picture casts no shadow, its copy on the characters' layer does, for the few lamps that hold them
                var node = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                node.AddChild(new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly, Layers = LightLayer.CharacterLayer });
                root.AddChild(node);
                copies.Add(node);
            }
            MeshInstance3D copy = copies[used++];
            var shadow = (MeshInstance3D)copy.GetChild(0);
            copy.Visible = true;
            shadow.Visible = shadows && entry.Entity.IsMob();
            copy.Transform = source.GlobalTransform;
            foreach (MeshInstance3D drawn in shadow.Visible ? new[] { copy, shadow } : new[] { copy })
            {
                drawn.Mesh = source.Mesh;
                // The main eye can repaint the zoned texture in place between replica ticks.
                drawn.MaterialOverride = picture.PlainMaterial;
                drawn.SetInstanceShaderParameter("lie_flat", picture.LiesFlat);
                drawn.SetInstanceShaderParameter("flat_yaw", picture.FlatYaw);
                drawn.SetInstanceShaderParameter("sprite_volume", picture.SpriteDepth > 0);
                drawn.SetInstanceShaderParameter("face_eye", overhead || picture.FacesEye);
                drawn.SetInstanceShaderParameter("sway", picture.Sway);
                drawn.SetInstanceShaderParameter("fullbright", picture.Fullbright);
            }
        }
        for (; used < copies.Count; used++)
            copies[used].Visible = false;
    }
}
