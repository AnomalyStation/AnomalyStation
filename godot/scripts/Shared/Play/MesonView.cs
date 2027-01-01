using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// Protocol version 31 (M7 slice T3, DV81): what a mob with SEE_TURFS (tg's TRAIT_MESON_VISION) sees of the turfs through the walls and the dark.
// Engine-free (no Godot API: compiled into tests/Anomaly.Server.Tests too). In tg BYOND's client draws every turf of the mob's view, walls and
// floors alike, whatever stands in the way and however dark it is; the 3D client draws the turfs of the view round the wearer as a faint
// outline through everything (Render/MesonLayer): a wall as its box, an open floor as its square. This class says which cells those are.

/// <summary>What is drawn at a cell for a mob that sees the turfs.</summary>
public enum MesonCell : byte
{
    /// <summary>Nothing (outside the map, or space: tg's space turf has no structure to see).</summary>
    None = 0,

    /// <summary>A floor: an open turf.</summary>
    Floor = 1,

    /// <summary>A wall: an opaque turf.</summary>
    Wall = 2,
}

public static class MesonView
{
    /// <summary>The turfs seen round the wearer: tg's view is 15 tiles wide (<c>world.view</c> 7 each way); the owner (2026-10-30): 4 tiles more.</summary>
    public const int Radius = 11;

    /// <summary>The cells of the square of <see cref="Radius"/> round (<paramref name="x"/>, <paramref name="y"/>) on level <paramref name="z"/>, row after row from the south-west.</summary>
    public static MesonCell[] Plan(ReplicaWorld replica, int x, int y, int z, int radius = Radius, bool mainAi = false)
    {
        int side = radius * 2 + 1;
        var cells = new MesonCell[side * side];
        if (replica == null)
            return cells;
        for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
                if (!mainAi || AiWallCrossing.Covered(replica.StaticChunks, x + dx, y + dy, z))
                    cells[(dy + radius) * side + dx + radius] = At(replica, x + dx, y + dy, z);
        return cells;
    }

    /// <summary>What is drawn at one cell.</summary>
    public static MesonCell At(ReplicaWorld replica, int x, int y, int z)
    {
        string type = replica.TurfTypeAt(x, y, z);
        if (type == null || type.StartsWith("/turf/open/space", StringComparison.Ordinal))
            return MesonCell.None;
        return replica.IsOpaque(x, y, z) ? MesonCell.Wall : MesonCell.Floor;
    }

    /// <summary>The chunks each way and the levels of the picture that <see cref="PackCameraCoverage"/> makes for the game: the map wraps round it (powers of two, for the shaders).</summary>
    public const int CoverageChunks = 32, CoverageLevels = 16;

    /// <summary>The lowest of the levels the picture has while the eye is on <paramref name="level"/>.</summary>
    public static int CoverageFrom(int level) => level - CoverageLevels / 2;

    // One byte per eight-tile camera row, with missing chunks left uncovered; a chunk's place and a level's wrap round.
    public static void PackCameraCoverage(IReadOnlyDictionary<(int X, int Y, int Z), ulong> chunks, int width, int chunkRows, Span<byte> texels,
        Func<int, bool> visibleLevel = null)
    {
        texels.Clear();
        int levels = texels.Length / (width * chunkRows);
        foreach (var ((x, y, z), obscured) in chunks)
        {
            if (visibleLevel?.Invoke(z) == false)
                continue;
            int column = Wrap(x >> 3, width / 8) * 8, row = Wrap(y >> 3, chunkRows), layer = Wrap(z - TileSpace.GroundLevel, levels);
            int index = (layer * chunkRows + row) * width + column;
            for (int i = 0; i < 8; i++)
                texels[index + i] = (byte)(~obscured >> (8 * i));
        }

        static int Wrap(int at, int count) => (at % count + count) % count;
    }
}
