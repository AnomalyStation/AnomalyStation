using Godot;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.World;
using Anomaly.Core.Motion;

namespace Anomaly.Client;

// What stands in open space, seen from beyond the draw distance (Render/FarHullLayer.cs). It is made from what the renderer draws of each chunk.
public partial class MapRenderer
{
    private FarHullLayer _far;

    /// <summary>How many pieces of the far hull there are, how many are drawn and how many faces they have.</summary>
    public (int Pieces, int Drawn, int Faces) FarHullCount => _far?.Count ?? default;

    // The one space that has no edges is the station's: the others are drawn to their ends.
    private void StartFarHull()
    {
        if (_pictures && _replica != null && FarHullLayer.IsPossible && _cells.GridOf(TileSpace.GroundLevel) is { } grid)
            AddChild(_far = new FarHullLayer(_replica, _tileKit, grid));
    }

    private void NoteFarHull((int X, int Y, int Z) chunk, List<(TileCell Tile, int Page, int Layer, int Side, Color Faces)> tiles)
    {
        if (_far != null && _cells.GridOf(chunk.Z) != null)
            _far.Take(chunk, tiles);
    }

    private void OnShapesChanged(IReadOnlyList<(int X, int Y, int Z)> cells)
    {
        if (_far != null)
            foreach ((int x, int y, int z) in cells)
                _far.ShapeChanged(x, y, z);
    }

    /// <summary>Once a frame, when the camera has its place and its far plane.</summary>
    /// <param name="level">The viewer's level.</param>
    /// <param name="open">0 for a viewer indoors to 1 in open space.</param>
    /// <param name="fog">Whether the player chose a fog that hides what is far away.</param>
    /// <param name="things">How far the client is told of the things on the map (chunks).</param>
    public void UpdateFarHull(Camera3D camera, int level, float open, bool fog, int things, double delta)
    {
        if (_far == null)
            return;
        using (Dev.FrameProbe.Scope("map/farhull"))
            _far.Update(camera, open, !fog && _cells.GridOf(level) != null, things, delta);
    }
}
