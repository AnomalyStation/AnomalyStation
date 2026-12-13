using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;
using Godot;
using Cell = (int X, int Y, int Z);

namespace Anomaly.Client;

// DEVIATION(DV1109): a map control has its own world. Sharing the main world also shared the
// player's stack, hidden chunk parents and actor visibility. Share only the art and instance data.
internal sealed class CameraFeed
{
    private readonly MapRenderer _map;
    private readonly EntityLayer _entities;
    private readonly Node3D _tiles = new(), _objects = new();
    private readonly List<MultiMeshInstance3D> _props = new();
    private readonly List<MeshInstance3D> _actors = new();
    private readonly HashSet<long> _replaced = new();
    private readonly Dictionary<MultiMeshInstance3D, List<PropInstance>> _groups = new();
    private readonly Stack<List<PropInstance>> _pool = new();
    private HashSet<Cell> _cells = new();
    private readonly HashSet<Cell> _chunks = new();
    private (long Id, int X, int Y, int Z, string Cells) _selection;
    private ViewArea? _area;
    private bool _overhead;
    private int _staticVersion, _tileVersion = -1;
    private long _tick = -1;

    internal CameraFeed(SubViewport viewport, MapRenderer map, EntityLayer entities)
    {
        (_map, _entities) = (map, entities);
        viewport.World3D = new World3D();
        viewport.AddChild(_tiles);
        viewport.AddChild(_objects);
    }

    internal bool ShowCamera(ReplicaWorld replica, EntityState state, string encoded)
    {
        if (replica != _map.FeedReplica)
            return false;
        var key = (state.Id, state.X, state.Y, state.Z, encoded);
        if (_selection != key)
        {
            _selection = key;
            _cells = CameraViewPose.FeedCells(encoded, state.X, state.Y, state.Z, replica.Map);
            SelectChunks();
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
            _cells = CameraViewPose.AreaCells(area, world.Map, world.StaticChunks, world.IsObscured);
            SelectChunks();
        }
        return Refresh(world);
    }

    private void SelectChunks()
    {
        _chunks.Clear();
        foreach (var cell in _cells)
            _chunks.Add((ChunkPlanner.ChunkIndex(cell.X), ChunkPlanner.ChunkIndex(cell.Y), cell.Z));
        _tick = _tileVersion = -1;
    }

    private bool Refresh(ReplicaWorld world)
    {
        if (_cells.Count == 0 || !world.HasSnapshot || world.IsDesynced)
            return false;
        _map.RequestFeedTiles(_chunks);
        if (_tileVersion != _map.FeedTileVersion)
        {
            _map.DrawFeedTiles(_cells, _chunks, _tiles);
            _tileVersion = _map.FeedTileVersion;
        }
        if (_tick == world.Tick)
            return true;
        _tick = world.Tick;
        _entities.FeedReplacements(_replaced);
        if (_area.HasValue && _selection.Id != 0)
            _replaced.Add(_selection.Id);
        _map.CollectFeedProps(_cells, _selection.Id, _replaced, this);
        int used = 0;
        foreach ((MultiMeshInstance3D source, List<PropInstance> parts) in _groups)
        {
            if (used == _props.Count)
            {
                var node = new MultiMeshInstance3D
                {
                    Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true }
                };
                _objects.AddChild(node);
                _props.Add(node);
            }
            MultiMeshInstance3D copy = _props[used++];
            copy.Visible = true;
            copy.Transform = source.GlobalTransform;
            copy.MaterialOverride = source.MaterialOverride;
            MultiMesh multi = copy.Multimesh;
            multi.Mesh = source.Multimesh.Mesh;
            copy.CustomAabb = multi.CustomAabb = source.CustomAabb;
            if (multi.InstanceCount != parts.Count)
                multi.InstanceCount = parts.Count;
            for (int i = 0; i < parts.Count; i++)
            {
                multi.SetInstanceTransform(i, parts[i].Transform);
                multi.SetInstanceColor(i, parts[i].Color);
                multi.SetInstanceCustomData(i, parts[i].Custom);
            }
            parts.Clear();
            _pool.Push(parts);
        }
        _groups.Clear();
        for (; used < _props.Count; used++)
            _props[used].Visible = false;
        _entities.DrawFeedActors(_cells, _objects, _actors, _replaced, _overhead);
        return true;
    }

    internal void Add(MultiMeshInstance3D source, PropInstance part)
    {
        if (!_groups.TryGetValue(source, out var parts))
            _groups[source] = parts = _pool.Count == 0 ? new() : _pool.Pop();
        parts.Add(part);
    }
}

public partial class MapRenderer
{
    internal ReplicaWorld FeedReplica => _replica;
    internal int FeedTileVersion => _feedTileVersion;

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
                {
                    MultiMeshInstance3D source = record.Batch.FocusSource(part);
                    if (source?.Multimesh?.Mesh != null && source.Visible)
                        feed.Add(source, part);
                }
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

    internal void DrawFeedActors(HashSet<Cell> cells, Node3D root, List<MeshInstance3D> copies, HashSet<long> replaced, bool overhead)
    {
        int used = 0;
        foreach (Entry entry in _list)
        {
            if (!entry.HasPose || entry.IsVisual || !CameraViewPose.ContainsActor(cells, entry.Pose, entry.Entity.State))
                continue;
            // Require both server and interpolated positions inside the feed. Never copy outlines,
            // mirror-only instances, through-wall overlays or the parent's player-specific visibility.
            if (replaced.Contains(entry.Entity.Id) || !_replica.TryGet(entry.Entity.Id, out _)
                || entry.Billboard is not { Visible: true, OnTop: false, Raster: not null } picture
                || picture.GetChildCount() == 0 || picture.GetChild(0) is not MeshInstance3D source || source.Mesh == null)
                continue;
            if (used == copies.Count)
            {
                var node = new MeshInstance3D();
                root.AddChild(node);
                copies.Add(node);
            }
            MeshInstance3D copy = copies[used++];
            copy.Visible = true;
            copy.Mesh = source.Mesh;
            // The main eye can repaint the zoned texture in place between replica ticks.
            copy.MaterialOverride = picture.PlainMaterial;
            copy.Transform = source.GlobalTransform;
            copy.SetInstanceShaderParameter("lie_flat", picture.LiesFlat);
            copy.SetInstanceShaderParameter("flat_yaw", picture.FlatYaw);
            copy.SetInstanceShaderParameter("sprite_volume", picture.SpriteDepth > 0);
            copy.SetInstanceShaderParameter("face_eye", overhead || picture.FacesEye);
            copy.SetInstanceShaderParameter("sway", picture.Sway);
            copy.SetInstanceShaderParameter("fullbright", picture.Fullbright);
        }
        for (; used < copies.Count; used++)
            copies[used].Visible = false;
    }
}
