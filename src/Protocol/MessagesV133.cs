using System.Collections.Generic;
using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Protocol version 133 (docs/ai/specs/protocol.md section 137): loose things (DV2023). A crate, a locker, a chair that nobody bolted down stands where it was pushed or dragged to, not in the
// middle of a tile. Its entity says how it moves (LooseBody), so that the client's prediction pushes and drags it by the same step as the server; its places travel like those of a body
// (NetField.Pos, MotionMessage). What the own body took along is in the private block besides, as it was after the frame that the block acknowledges.

/// <summary>How a thing moves that nobody bolted down.</summary>
/// <param name="Shape">Its box, as a number of the table of shapes (version 127): a shape with that one box, counted from the middle of the thing. 0: the thing stays where it is.</param>
/// <param name="Load">The low 7 bits are <see cref="Weight"/>, the top one is <see cref="Gives"/>.</param>
/// <param name="Passes">tg's pass flags of what it goes through (<see cref="MotionParams.Passes"/>).</param>
public readonly record struct LooseBody(ushort Shape, byte Load, ushort Passes)
{
    /// <summary>The largest weight.</summary>
    public const byte MaxWeight = 127;

    public bool IsNone => Shape == 0;

    /// <summary>How many ticks longer a tile takes one who drags or pushes it.</summary>
    public byte Weight => (byte)(Load & MaxWeight);

    /// <summary>Whether it goes along with one who walks against it.</summary>
    public bool Gives => (Load & (MaxWeight + 1)) != 0;

    public static byte LoadOf(byte weight, bool gives) => (byte)(weight | (gives ? MaxWeight + 1 : 0));
}

/// <summary>A loose thing, or a body, that the own body pushed or dragged, as it was after the acknowledged frame: the prediction goes on from there.</summary>
/// <param name="Id">Its entity.</param>
/// <param name="State">Its motion: the position, the level, the height, the speeds, what the wind and pulls carry it along with, a slide and the posture; for a body also whether it is weightless.</param>
/// <param name="Radius">The half width of a body, 1/256 tile; 0 for a thing, which the client knows from its <see cref="LooseBody"/>.</param>
/// <param name="Passes">What a body goes through; 0 for a thing.</param>
/// <param name="Floats">Whether it hangs in the air (<see cref="MotionParams.Floats"/>).</param>
/// <param name="PassesFlaps">Whether a body gets through plastic flaps; false for a thing.</param>
public readonly record struct TakenThing(long Id, MotionState State, byte Radius, ushort Passes, bool Floats, bool PassesFlaps);

public sealed partial class OwnBlock
{
    /// <summary>Version 133: what the own body took along lately, in increasing id order.</summary>
    public List<TakenThing> Things { get; } = new();
}
