using Godot;
using Anomaly.Core.Motion;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;

namespace Anomaly.Client;

// Protocol version 110: the world grew in the round (tg's add_new_zlevel: an admin's away mission; or a map wider than the world). The
// replica holds the new cells (ReplicaWorld.MapGrown); the renderer keeps everything it built, lays its per-cell tables out for the new
// size, and builds the chunks the new cells fall in over the next frames, as it builds a chunk whose turfs changed (RebuildTurfs). The
// things on the new cells come as the Delta's spawns, as any thing that spawns in the round.
public partial class MapRenderer
{
    private void OnMapGrown(MapGrowth growth)
    {
        if (_drawn == null || growth.OldWidth != _width || growth.OldHeight != _height || growth.OldLevels != _levels)
            return; // (a renderer built after the growth has the grown map already)
        _cells = _replica.Cells;
        _drawn.ReplaceFields(growth.Relay(_drawn.Fields, new DrawnTile { Type = -1 }));
        (_width, _height, _levels) = (growth.Width, growth.Height, growth.Levels);
        Extent = new Vector2(_width * TileSpace.TileSize, _height * TileSpace.TileSize);
        Center = new Vector3(Extent.X / 2f, 0, -Extent.Y / 2f);
        if (growth.Relaid)
        {
            // a chunk the old map's edge cut is culled by a box that takes in its new cells too
            foreach (((int cx, int cy, int cz), ChunkBatch batch) in _batches)
                batch.Reach(BoundsOf(_plan.Chunk(cx, cy, cz)));
        }
        foreach (int cell in growth.NewCells())
        {
            // the new cell's chunk, and the held chunks beside it, whose walls and windows now join it
            (int x, int y, int z) = _cells.At(cell);
            DirtyAround(x, y, z);
            if (_particleCellsFound)
                NoteParticleCell(x, y, z);
        }
        // D325: a new level that stands on the held level under it roofs that level's walls and lays its plating over its floors
        if (growth.Levels > growth.OldLevels && _replica.IsLinkedBelow(growth.OldLevels + 1))
            for (int y = 1; y <= growth.OldHeight; y++)
                for (int x = 1; x <= growth.OldWidth; x++)
                    _turfDirty.Add((ChunkPlanner.ChunkIndex(x), ChunkPlanner.ChunkIndex(y), growth.OldLevels));
        GD.Print($"[anomaly] map: grew from {growth.OldWidth}x{growth.OldHeight}x{growth.OldLevels} to {_width}x{_height}x{_levels}, {_turfDirty.Count} chunks to build");
    }
}
