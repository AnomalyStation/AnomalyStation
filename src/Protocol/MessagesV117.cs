namespace Anomaly.Protocol;

// Version 117 (docs/ai/specs/protocol.md section 121): the client's object distance.
// - ActionKind.ObjectRange (client to server, Control): how far, in chunks of 8 tiles, the server's interest sends the client the rooms it sees,
//   the lights and the doors (InterestOptions.FarTiles, which also caps it). The near chunks around the eye are sent whatever it is.

/// <summary>Version 117: the object distances an <see cref="ActionKind.ObjectRange"/> may carry.</summary>
public static class ObjectRange
{
    /// <summary>The tiles of a chunk the distance is counted in.</summary>
    public const int ChunkTiles = 8;

    /// <summary>The shortest object distance in chunks.</summary>
    public const int MinChunks = 2;

    /// <summary>The longest object distance in chunks (the server's own far radius may be shorter).</summary>
    public const int MaxChunks = 16;

    public static bool IsValid(int chunks) => chunks is >= MinChunks and <= MaxChunks;
}
