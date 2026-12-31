using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Version 147 (docs/ai/specs/protocol.md section 151) adds to version 145:
// - ActionKind.DevBlockProbe and the DevBlockReport answer (MessageId 53): which blocks of tiles the server keeps round a place, for the dev menu's drawing of them.

/// <summary>What the server keeps of a block of tiles (<see cref="DevBlock"/>).</summary>
public enum DevBlockKind : byte
{
    /// <summary>A part of a level that is stored whole, whatever is on it.</summary>
    Whole = 0,

    /// <summary>Open space where something is built in the block itself.</summary>
    Built = 1,

    /// <summary>Open space that is kept only because something is built beside the block (its rim).</summary>
    Rim = 2,

    /// <summary>No block is kept there: its tiles were made because something needs them now, and go when nothing does.</summary>
    Passing = 3,
}

/// <summary>One block of a <see cref="DevBlockReport"/>: how many of its tiles are real, and on how many of them something is built.</summary>
public readonly record struct DevBlock(BlockAt At, DevBlockKind Kind, int Tiles, int Built);

/// <summary>
/// Server to client, Control channel (a dev tool): the answer to <see cref="ActionKind.DevBlockProbe"/>, the blocks round the asked tile's that have at least one real tile
/// (<see cref="Limits.DevBlockRadius"/> each way, <see cref="Limits.DevBlockLevels"/> levels up and down).
/// </summary>
public sealed class DevBlockReport
{
    /// <summary>The block that was asked for.</summary>
    public BlockAt Middle { get; init; }

    public List<DevBlock> Blocks { get; } = new();
}
