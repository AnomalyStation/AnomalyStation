namespace Anomaly.Client.Shared.Light;

// Engine-free: the client's LightLayer uploads the texels to the shaders and places the shut doors' shadow blocks by them.

/// <summary>
/// The door cells (<see cref="DoorCellLight"/>) of every level asked for, kept while they hold: a level is filled once, and after that only the cells
/// reported by <see cref="Touch"/> and the ones beside them are read again. A level's texels do not depend on the level one stands on, so a change of level reads nothing.
/// </summary>
public sealed class DoorCellMap
{
    private readonly ILightCells _cells;
    private readonly Func<int, int, int, byte> _doorFace;
    private readonly Dictionary<int, byte[]> _levels = new();
    private readonly HashSet<(int X, int Y, int Z)> _touched = new();
    private readonly List<(int X, int Y, int Z)> _changed = new();

    /// <param name="cells">The map the opacity is read from.</param>
    /// <param name="doorFace">The face of the door at a cell (<see cref="World.DoorAxis"/>: NORTH, EAST, 0 for no door).</param>
    public DoorCellMap(ILightCells cells, Func<int, int, int, byte> doorFace)
    {
        _cells = cells;
        _doorFace = doorFace;
    }

    /// <summary>Texels per row: tile (x, y) is texel y * Width + x.</summary>
    public int Width => _cells.MaxX + 1;

    public int Height => _cells.MaxY + 1;

    /// <summary>The texels of level <paramref name="z"/> as <see cref="DoorCellLight.Fill"/> writes them; the same array until the map is replaced.</summary>
    public byte[] Level(int z)
    {
        if (!_levels.TryGetValue(z, out byte[] texels))
        {
            _levels[z] = texels = new byte[Width * Height];
            DoorCellLight.Fill(texels, _cells, z, _doorFace);
        }
        return texels;
    }

    /// <summary>
    /// What stands at a cell, its opacity or its door may have changed. It and its four neighbours, whose plane may follow it
    /// (<see cref="DoorCellLight.Face"/>), are read at the next <see cref="Update"/>, when the whole message that changed it is applied.
    /// </summary>
    public void Touch(int x, int y, int z)
    {
        if (!_levels.ContainsKey(z))
            return;
        Read(x, y, z);
        Read(x - 1, y, z);
        Read(x + 1, y, z);
        Read(x, y - 1, z);
        Read(x, y + 1, z);
    }

    private void Read(int x, int y, int z)
    {
        if (x >= 1 && y >= 1 && x <= _cells.MaxX && y <= _cells.MaxY)
            _touched.Add((x, y, z));
    }

    /// <summary>Reads the touched cells again; the ones whose texel changed, valid until the next call.</summary>
    public IReadOnlyList<(int X, int Y, int Z)> Update()
    {
        _changed.Clear();
        foreach ((int x, int y, int z) in _touched)
        {
            ref byte texel = ref _levels[z][y * Width + x];
            byte now = DoorCellLight.Texel(_cells, x, y, z, _doorFace);
            if (texel == now)
                continue;
            texel = now;
            _changed.Add((x, y, z));
        }
        _touched.Clear();
        return _changed;
    }
}
