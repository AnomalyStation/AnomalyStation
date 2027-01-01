namespace Anomaly.Protocol;

// Version 78 (silicons SI4, MessagesV78.cs): the camera chunks' static the own eye sees (DV386), the popup windows (DV387) and the own
// mob's command verbs, each the server's last word.

public sealed partial class ReplicaWorld
{
    private readonly Dictionary<(int X, int Y, int Z), ulong> _static = new();

    /// <summary>Version 78 (DV386): the chunks the own camera eye looks into, keyed by their first tile, with their obscured tiles' bits.</summary>
    public IReadOnlyDictionary<(int X, int Y, int Z), ulong> StaticChunks => _static;

    /// <summary>Version 78 (DV386): bumped at each change of <see cref="StaticChunks"/>.</summary>
    public int StaticVersion { get; private set; }

    /// <summary>Version 78 (DV387): the popup windows open on the client.</summary>
    public IReadOnlyList<PopupWindow> Popups { get; private set; } = Array.Empty<PopupWindow>();

    /// <summary>Version 78: the own mob's command verbs.</summary>
    public IReadOnlyList<VerbEntry> Verbs { get; private set; } = Array.Empty<VerbEntry>();

    /// <summary>Version 78 (DV387): the second views' areas (the popup maps' and the multicamera windows').</summary>
    public IReadOnlyList<ViewArea> ViewAreas { get; private set; } = Array.Empty<ViewArea>();

    /// <summary>Version 78 (DV386): whether the tile is in a chunk the own camera eye sees and no camera sees it (tg's static there).</summary>
    public bool IsObscured(int x, int y, int z)
    {
        return _static.Count > 0 && _static.TryGetValue((ChunkCoord(x), ChunkCoord(y), z), out ulong mask) && (mask & ChunkBit(x, y)) != 0;
    }

    /// <summary>
    /// The coordinate by which <see cref="StaticChunks"/> has the camera chunk of a tile's: 0, 8, 16, ... and -8, -16, ... . The first chunk of a level with edges, which tg counts from
    /// tile 1, is 0 here.
    /// </summary>
    public static int ChunkCoord(int v) => v & ~7;

    /// <summary>A tile's bit in the mask of its chunk.</summary>
    public static ulong ChunkBit(int x, int y) => 1UL << ((y & 7) * 8 + (x & 7));

    // The mask of a chunk that begins some tiles later than its coordinates say: those tiles are not there, and nothing hides them.
    private static ulong Shift(ulong mask, int east, int north)
    {
        ulong columns = 0x0101010101010101UL * (byte)(0xFF >> east); // (of each row the bits that stay in it)
        return (mask & columns) << east << 8 * north;
    }

    private void ApplyOwnV78(OwnBlock block, bool isSnapshot)
    {
        if (block.StaticChunks != null || isSnapshot)
        {
            _static.Clear();
            if (block.StaticChunks != null)
                foreach (StaticChunk chunk in block.StaticChunks)
                {
                    (int west, int south, _, _) = _cells.BoundsOf(chunk.Z);
                    if (chunk.X != Math.Max(ChunkCoord(chunk.X), west) || chunk.Y != Math.Max(ChunkCoord(chunk.Y), south))
                        throw Bad("a static chunk that does not start a chunk");
                    _static[(ChunkCoord(chunk.X), ChunkCoord(chunk.Y), chunk.Z)] = Shift(chunk.Obscured, chunk.X & 7, chunk.Y & 7);
                }
            StaticVersion++;
        }
        if (block.Popups != null || isSnapshot)
            Popups = block.Popups ?? new List<PopupWindow>();
        if (block.Verbs != null || isSnapshot)
            Verbs = block.Verbs ?? new List<VerbEntry>();
        if (block.ViewAreas != null || isSnapshot)
            ViewAreas = block.ViewAreas ?? new List<ViewArea>();
    }
}
