using Anomaly.Client.Shared.Light;
using Anomaly.Core.Motion;

namespace Anomaly.Server.Tests.Client.Light;

/// <summary>A map of arrays for the light tests: tiles West..MaxX by South..MaxY of levels Low..High; those from 1 of level 1 alone, unless said otherwise.</summary>
internal sealed class ArrayCells : ILightCells
{
    private struct Tile
    {
        public bool Opaque, Thing, Space, Open, Star;
        public uint BaseLight;
        public Sky? Sky;
    }

    private readonly Tile[,,] _tiles;

    public ArrayCells(int maxX, int maxY, int high = 1, int west = 1, int south = 1, int low = 1)
    {
        (West, South, Low, MaxX, MaxY, High) = (west, south, low, maxX, maxY, high);
        _tiles = new Tile[maxX - west + 1, maxY - south + 1, high - low + 1];
    }

    public int West { get; }

    public int South { get; }

    public int Low { get; }

    public int MaxX { get; }

    public int MaxY { get; }

    public int High { get; }

    /// <summary>The blocks in which nothing stands.</summary>
    public HashSet<BlockAt> Empty { get; } = new();

    /// <summary>How often a tile was asked for what stands on it.</summary>
    public int Reads;

    private ref Tile At(int x, int y, int z) => ref _tiles[x - West, y - South, z - Low];

    public bool Holds(int x, int y, int z) => x >= West && y >= South && z >= Low && x <= MaxX && y <= MaxY && z <= High;

    public bool Stands(BlockAt block) => !Empty.Contains(block);

    public int NextUnder(int x, int y, int z) => z > Low ? z - 1 : 0;

    public bool IsOpaque(int x, int y, int z)
    {
        Interlocked.Increment(ref Reads);
        return !Holds(x, y, z) || At(x, y, z).Opaque;
    }

    public uint BaseLight(int x, int y, int z) => At(x, y, z).BaseLight;

    public bool IsSpaceTurf(int x, int y, int z) => At(x, y, z).Space;

    public bool IsWallTurf(int x, int y, int z) => IsOpaque(x, y, z) && !At(x, y, z).Thing;

    public bool IsStarlit(int x, int y, int z) => At(x, y, z).Star;

    public Sky SkyOver(int x, int y, int z) => At(x, y, z).Sky ?? (!At(x, y, z).Opaque && At(x, y, z).Space ? Sky.Open : Sky.None);

    public bool OpensBelow(int x, int y, int z) => At(x, y, z).Open;

    /// <summary>Makes the cell opaque by a thing in it, not by a wall (<see cref="ILightCells.IsWallTurf"/>).</summary>
    public void SetOpaqueThing(int x, int y, bool value = true, int z = 1) => At(x, y, z).Opaque = At(x, y, z).Thing = value;

    public void SetOpaque(int x, int y, bool value, int z = 1)
    {
        At(x, y, z).Opaque = value;
        At(x, y, z).Thing = false;
    }

    public void SetBaseLight(int x, int y, uint value, int z = 1) => At(x, y, z).BaseLight = value;

    public void SetSpace(int x, int y, bool value, int z = 1) => At(x, y, z).Space = value;

    public void SetSky(int x, int y, Sky value, int z = 1) => At(x, y, z).Sky = value;

    public void SetStar(int x, int y, bool value, int z = 1) => At(x, y, z).Star = value;

    /// <summary>Whether the cell is open to the level below.</summary>
    public void SetOpen(int x, int y, int z, bool value) => At(x, y, z).Open = value;

    public void Fill(int x0, int y0, int x1, int y1, bool opaque, int z = 1)
    {
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                SetOpaque(x, y, opaque, z);
    }
}
