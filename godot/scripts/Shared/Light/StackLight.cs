namespace Anomaly.Client.Shared.Light;

// Engine-free: LightLayer uploads the layers this names.

/// <summary>
/// The light grids of a multi-z stack as they are drawn, a layer for each level, the lowest first: each level's own grid with the light of the other
/// levels of its tall rooms carried into it, from the bottom up and then from the top down (<see cref="TallRoomLight"/>). It says which layers differ
/// from the ones drawn last, so a light that changes on one level costs that level and the ones its light is carried into, however many levels the
/// stack has.
/// </summary>
public sealed class StackLight
{
    private readonly ILightCells _cells;
    private readonly int _low;
    private readonly Layer[] _layers;
    private readonly List<int> _changed = new();
    private byte[] _spare; // a replaced copy's texels, for the next one

    private sealed class Layer
    {
        public byte[] Openings;     // TallRoomLight's mask; null until it is worked out
        public int[] Corners;       // the corners that touch an opening into the level below; null until they are looked for
        public readonly Grid Up = new();     // the level's own grid with the light from below
        public readonly Grid Drawn = new();  // that with the light from above
    }

    private sealed class Grid
    {
        public byte[] Texels;       // the grid it is made from, or Copy
        public byte[] Copy;         // null where no light can be carried in
        public bool Dirty = true;
    }

    public StackLight(ILightCells cells, int low, int levels)
    {
        _cells = cells;
        _low = low;
        _layers = new Layer[levels];
        for (int i = 0; i < levels; i++)
            _layers[i] = new Layer();
        _layers[0].Corners = Array.Empty<int>(); // nothing of the stack under it
    }

    /// <summary>The texels of a layer after <see cref="Update"/> (RGBA16F, as <see cref="LightGrid.Texels"/>).</summary>
    public byte[] Drawn(int layer) => _layers[layer].Drawn.Texels;

    /// <summary>The own grid of level <paramref name="z"/> changed (<see cref="LightGrid.Flush"/>).</summary>
    public void GridChanged(int z) => _layers[z - _low].Up.Dirty = true;

    /// <summary>Whether the cell opens into the level below may have changed.</summary>
    public void OpeningChanged(int x, int y, int z)
    {
        if (z <= _low || z >= _low + _layers.Length || _layers[z - _low].Openings is not { } openings)
            return;
        ref byte opening = ref openings[y * (_cells.MaxX + 1) + x];
        byte now = _cells.OpensBelow(x, y, z) ? (byte)1 : (byte)0;
        if (opening == now)
            return;
        opening = now;
        CornersChanged(z - _low);
    }

    /// <summary>Any cell may have changed: the openings are all read again.</summary>
    public void OpeningsReplaced()
    {
        for (int i = 1; i < _layers.Length; i++)
        {
            _layers[i].Openings = null;
            CornersChanged(i);
        }
    }

    // The level takes its light from below through other corners now, and the one under it its light from above.
    private void CornersChanged(int i)
    {
        _layers[i].Corners = null;
        _layers[i].Up.Dirty = _layers[i - 1].Drawn.Dirty = true;
    }

    /// <summary>The layers drawn are gone: the next <see cref="Update"/> names every one.</summary>
    public void Renew()
    {
        foreach (Layer layer in _layers)
            (layer.Drawn.Copy, layer.Drawn.Dirty) = (null, true);
    }

    /// <summary>Brings the layers up to date with the levels' own texels (<paramref name="grids"/>, by level); the layers that changed, the lowest first, valid until the next call.</summary>
    public IReadOnlyList<int> Update(Func<int, byte[]> grids)
    {
        _changed.Clear();
        bool changed = false; // the neighbour the light comes from
        for (int i = 0; i < _layers.Length; i++)
        {
            Layer layer = _layers[i];
            byte[] own = grids(_low + i);
            layer.Corners ??= FindCorners(layer, _low + i);
            changed = (layer.Up.Dirty || changed && layer.Corners.Length > 0) && Redraw(layer.Up, own, i == 0 ? null : _layers[i - 1].Up.Texels, layer.Corners);
            layer.Up.Dirty = false;
            layer.Drawn.Dirty |= changed;
        }
        changed = false;
        for (int i = _layers.Length - 1; i >= 0; i--)
        {
            Layer layer = _layers[i], above = i + 1 < _layers.Length ? _layers[i + 1] : null;
            int[] corners = above?.Corners ?? Array.Empty<int>();
            changed = (layer.Drawn.Dirty || changed && corners.Length > 0) && Redraw(layer.Drawn, layer.Up.Texels, above?.Drawn.Texels, corners);
            layer.Drawn.Dirty = false;
            if (changed)
                _changed.Add(i);
        }
        _changed.Reverse();
        return _changed;
    }

    // Makes a grid from the one it stands on and the neighbour's light at the corners. False when it turns out as it was: a neighbour's light that is
    // no brighter than its own.
    private bool Redraw(Grid grid, byte[] from, byte[] neighbour, int[] corners)
    {
        if (corners.Length == 0)
        {
            (grid.Texels, grid.Copy) = (from, null);
            return true;
        }
        byte[] next = _spare ?? new byte[from.Length];
        _spare = null;
        Array.Copy(from, next, from.Length);
        TallRoomLight.Carry(next, neighbour, corners);
        if (grid.Copy != null && grid.Copy.AsSpan().SequenceEqual(next))
        {
            _spare = next;
            return false;
        }
        _spare = grid.Copy;
        grid.Texels = grid.Copy = next;
        return true;
    }

    private int[] FindCorners(Layer layer, int z)
    {
        int width = _cells.MaxX + 1, height = _cells.MaxY + 1;
        if (layer.Openings == null)
        {
            layer.Openings = new byte[width * height];
            TallRoomLight.FillMask(layer.Openings, _cells, z);
        }
        return TallRoomLight.Corners(layer.Openings, width, height);
    }
}
