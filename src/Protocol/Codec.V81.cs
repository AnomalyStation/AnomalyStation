using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Protocol version 81 (DV416, Anomaly.Core.Motion.FlightArc).
// - Flight (NetField.Flight): [varuint z] and, when z is not 0, [f32 start tick - message tick] [f32 x0] [f32 y0] [f32 lift0] [u8 parts] and the parts
//   (version 130): 1 [f32 vx] [f32 vy], 2 [f32 vlift] [f32 gravity], 4 [f32 to x] [f32 to y] [f32 ramp ticks]. An entity record flags it in its extension byte (bit 16).
public static partial class Codec
{
    private const byte EntityExtFlight = 16;
    private const byte FlightSpeed = 1, FlightLift = 2, FlightRamp = 4;
    private const int MaxFlightBytes = 5 + 4 * 4 + 1 + 7 * 4;

    private static void WriteFlight(ref WireWriter w, FlightArc arc, long tick)
    {
        if (arc.Z < 0)
            throw Bad("a flight's level is negative");
        w.WriteVarUInt((ulong)arc.Z);
        if (arc.IsNone)
            return;
        float ahead = (float)(arc.StartTick - tick);
        if (!FlightValues(ahead, in arc))
            throw Bad($"a flight is out of range, {ahead} ticks ahead: {arc}");
        w.WriteSingle(ahead);
        w.WriteSingle(arc.X0);
        w.WriteSingle(arc.Y0);
        w.WriteSingle(arc.Lift0);
        bool speed = arc.VX != 0f || arc.VY != 0f, lift = arc.VLift != 0f || arc.Gravity != 0f, ramp = arc.RampTicks > 0f;
        w.WriteByte((byte)((speed ? FlightSpeed : 0) | (lift ? FlightLift : 0) | (ramp ? FlightRamp : 0)));
        if (speed)
        {
            w.WriteSingle(arc.VX);
            w.WriteSingle(arc.VY);
        }
        if (lift)
        {
            w.WriteSingle(arc.VLift);
            w.WriteSingle(arc.Gravity);
        }
        if (ramp)
        {
            w.WriteSingle(arc.ToX);
            w.WriteSingle(arc.ToY);
            w.WriteSingle(arc.RampTicks);
        }
    }

    private static FlightArc ReadFlight(ref WireReader r, long tick)
    {
        ulong z = r.ReadVarUInt();
        if (z == 0)
            return FlightArc.None;
        if (z > ushort.MaxValue)
            throw Bad("a flight's level is out of range");
        float ahead = r.ReadSingle(), x0 = r.ReadSingle(), y0 = r.ReadSingle(), lift0 = r.ReadSingle();
        byte parts = r.ReadByte();
        if ((parts & ~(FlightSpeed | FlightLift | FlightRamp)) != 0)
            throw Bad("a flight has an unknown part");
        var arc = FlightArc.Rest(tick + (double)ahead, x0, y0, (int)z, lift0);
        if ((parts & FlightSpeed) != 0)
            arc = arc with { VX = r.ReadSingle(), VY = r.ReadSingle() };
        if ((parts & FlightLift) != 0)
            arc = arc with { VLift = r.ReadSingle(), Gravity = r.ReadSingle() };
        if ((parts & FlightRamp) != 0)
            arc = arc with { ToX = r.ReadSingle(), ToY = r.ReadSingle(), RampTicks = r.ReadSingle() };
        if (!FlightValues(ahead, in arc))
            throw Bad("a flight is out of range");
        return arc;
    }

    // Finite, on the map's scale (a tile past the farthest ones that there are, lifts within 64 levels), speeds under 64 tiles or levels a tick, no negative gravity or time (a NaN fails each of these)
    private static bool FlightValues(float ahead, in FlightArc arc)
        => Math.Abs(ahead) <= 1_000_000f && arc.X0 is >= Limits.MinTile - 1 and <= Limits.MaxTile + 1 && arc.Y0 is >= Limits.MinTile - 1 and <= Limits.MaxTile + 1 && Math.Abs(arc.Lift0) <= 2048
            && Math.Abs(arc.VX) <= 64 && Math.Abs(arc.VY) <= 64 && Math.Abs(arc.VLift) <= 2048 && arc.Gravity is >= 0 and <= 64
            && Math.Abs(arc.ToX) <= 64 && Math.Abs(arc.ToY) <= 64 && arc.RampTicks is >= 0 and <= 1_000_000f;
}
