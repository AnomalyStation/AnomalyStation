using System;

namespace Anomaly.Core.Motion;

/// <summary>What the lit jet of a body without weight does: the keys do not move it as they do a walker, they change the speed that it drifts at.</summary>
/// <param name="Thrust">How much faster it makes the body each tick, 1/<see cref="Flow.Unit"/> subunit a tick; 0: there is none.</param>
/// <param name="Steadies">Whether it has stabilizers: they brake the body until it goes only where the keys want it.</param>
public readonly record struct Jet(short Thrust, bool Steadies);

public static partial class MotionStep
{
    /// <summary>Whether a lit jet moves the body in its next step: without weight, unless something slides it a tile on.</summary>
    public static bool Jets(in MotionState state, in MotionParams parameters)
        => parameters.Jet.Thrust > 0 && state.Driver == MotionDriver.ZeroG && !state.Slide.Active && !parameters.NoClip;

    /// <summary>
    /// The parameters of a step with a lit jet: the drift after one more tick of thrust, and nothing else that moves the body. The jet makes it no faster than
    /// <see cref="MotionParams.TilesPerTick"/>, but does not take away what something else gave it. Without stabilizers it thrusts along the keys only, so the speed across them
    /// stays; with them it thrusts toward the velocity that the keys want, which is none without a key.
    /// </summary>
    public static MotionParams Jetting(in MotionInput input, in MotionParams parameters)
    {
        (double x, double y, double z) = (parameters.DriftX, parameters.DriftY, parameters.DriftZ);
        double thrust = parameters.Jet.Thrust, top = (double)parameters.TilesPerTick * MotionMath.SubunitsPerTile * Flow.Unit;
        (double wayX, double wayY, double wayZ) = parameters.CanMove ? (input.MoveX, input.MoveY, input.MoveZ) : (0, 0, 0);
        double length = Math.Sqrt(wayX * wayX + wayY * wayY + wayZ * wayZ), held = Math.Min(length / MotionInput.MaxMove, 1); // (a key that went down within the tick is held for a part of it)
        if (length > 0)
            (wayX, wayY, wayZ) = (wayX / length, wayY / length, wayZ / length);
        if (parameters.Jet.Steadies)
        {
            (wayX, wayY, wayZ) = (wayX * held * top - x, wayY * held * top - y, wayZ * held * top - z);
            double gap = Math.Sqrt(wayX * wayX + wayY * wayY + wayZ * wayZ), part = gap > thrust ? thrust / gap : 1;
            (x, y, z) = (x + wayX * part, y + wayY * part, z + wayZ * part);
        }
        else
        {
            double gain = Math.Clamp(top - (x * wayX + y * wayY + z * wayZ), 0, thrust * held);
            (x, y, z) = (x + wayX * gain, y + wayY * gain, z + wayZ * gain);
        }
        return parameters with { CanMove = false, DriftX = Part(x), DriftY = Part(y), DriftZ = Part(z) };
    }

    /// <summary>The drift after the step that <see cref="Jetting"/> told: on an axis where something stood in the way of the body its speed is gone, or it bounces.</summary>
    public static (short X, short Y, short Z) DriftAfter(in MotionState before, in MotionState after, in MotionParams jetted, int levelHeight)
    {
        if (Bounces(in before, in after, in jetted, levelHeight, out (short X, short Y, short Z) back))
            return back;
        static short Left(short drift, sbyte fraction, int flow, int went)
        {
            int own = Whole(drift, ref fraction);
            return went == 0 && own * (own + flow) > 0 ? (short)0 : drift;
        }
        (int x, int y, int z) = before.Flow.StepOf(); // (the wind may hold it in its place as well)
        return (Left(jetted.DriftX, before.Fraction.X, x, after.X - before.X), Left(jetted.DriftY, before.Fraction.Y, y, after.Y - before.Y),
            Left(jetted.DriftZ, before.Fraction.Z, z, after.Height - before.Height + (after.Z - before.Z) * levelHeight));
    }

    /// <summary>The drift of a body that goes on as fast as in this step: what a jet starts from that was lit when its wearer walked off a floor.</summary>
    public static (short X, short Y, short Z) DriftOnFrom(in MotionState before, in MotionState after, int levelHeight)
        => (Part((after.X - before.X) * Flow.Unit), Part((after.Y - before.Y) * Flow.Unit), Part((after.Height - before.Height + (after.Z - before.Z) * levelHeight) * Flow.Unit));

    private static short Part(double speed) => (short)Math.Clamp(Math.Round(speed), -short.MaxValue, short.MaxValue);
}
