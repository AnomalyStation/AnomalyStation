using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Version 133 (docs/ai/specs/protocol.md section 137): loose things. Malformed: a shape past the table, a loose body flagged and none, a place outside the map, more things than
// Limits.MaxTakenThings, a thing that names the own level, no speed, no radius or no slide after it said that it has one.
public static partial class Codec
{
    private const byte LooseBit = 8; // of the byte of entity flags in an entity record: the loose body follows
    private const byte OwnV133Things = 128; // of the byte of guess limits in the private block: the taken things follow
    private const byte OwnV136Reach = 64; // of the same byte: [varuint centimetres] follows it (MessagesV136.cs)

    private const int MaxLooseBytes = 3 + 1 + 3;
    private const int MaxThingBytes = 10 + 3 + 3 + 1 + 5 + 3 * 5 + 1 + 9 * 3 + 4 + 3 + 1 + 3 + 3; // id, x, y, parts, level, speeds, a flow, a slide's end and ticks, radius, passes, height

    private const byte ThingLevel = 1, ThingSpeeds = 2, ThingSlides = 4, ThingFloats = 8, ThingLies = 16, ThingBody = 32, ThingPassesFlaps = 64, ThingWeightless = 128;

    // The entity flags of a record, with its loose body when it has one; not both none.
    private static void WriteFlags(ref WireWriter w, EntityFlags flags, in LooseBody loose)
    {
        w.WriteByte((byte)((byte)flags | (loose.IsNone ? 0 : LooseBit)));
        if (!loose.IsNone)
            WriteLoose(ref w, in loose);
    }

    private static EntityFlags ReadFlags(ref WireReader r, out LooseBody loose)
    {
        byte both = r.ReadByte();
        if (both == 0)
            throw Bad("an entity record flags entity flags and they are 0");
        var flags = (EntityFlags)(both & ~LooseBit);
        CheckEntityFlags(flags);
        loose = (both & LooseBit) != 0 ? ReadLoose(ref r) : default;
        if ((both & LooseBit) != 0 && loose.IsNone)
            throw Bad("an entity record flags a loose body and it has none");
        return flags;
    }

    // [varuint shape, 0 for none] and else [u8 load] [varuint passes]
    private static void WriteLoose(ref WireWriter w, in LooseBody loose)
    {
        if (loose.Shape > Limits.MaxShapeEntries || loose.IsNone && loose != default)
            throw Bad("a loose body's shape is outside the table, or it has none and says more");
        w.WriteVarUInt(loose.Shape);
        if (loose.IsNone)
            return;
        w.WriteByte(loose.Load);
        w.WriteVarUInt(loose.Passes);
    }

    private static LooseBody ReadLoose(ref WireReader r)
    {
        var shape = (ushort)ReadRanged(ref r, 0, Limits.MaxShapeEntries, "a loose body's shape");
        return shape == 0 ? default : new LooseBody(shape, r.ReadByte(), (ushort)ReadRanged(ref r, 0, ushort.MaxValue, "a loose body's pass flags"));
    }

    // A changed place: 0, 0 says that the entity has none of its own any more, it is in the middle of its tile.
    private static void WritePlace(ref WireWriter w, int x, int y)
    {
        if ((x | y) != 0)
        {
            WritePos(ref w, x, y);
            return;
        }
        w.WriteUInt16(0);
        w.WriteUInt16(0);
    }

    private static void ReadPlace(ref WireReader r, out int x, out int y)
    {
        (x, y) = (r.ReadUInt16(), r.ReadUInt16());
        if ((x | y) != 0)
            CheckPos(x, y);
    }

    private static void WriteThings(ref WireWriter w, OwnBlock own)
    {
        if (!own.HasMotion)
            throw Bad("a private block has taken things and no motion");
        w.WriteCount(own.Things.Count, Limits.MaxTakenThings);
        long previous = 0;
        foreach (TakenThing thing in own.Things)
        {
            MotionState at = thing.State;
            WriteId(ref w, thing.Id, previous, true);
            previous = thing.Id;
            CheckPos(at.X, at.Y);
            w.WriteVarInt(at.X - own.Motion.X);
            w.WriteVarInt(at.Y - own.Motion.Y);
            bool speeds = at.VelX != 0 || at.VelY != 0 || at.VelH != 0 || at.Flow.Active, weightless = at.Driver == MotionDriver.ZeroG;
            if (thing.Radius == 0 && (thing.Passes != 0 || thing.PassesFlaps))
                throw Bad("a taken thing that is no body says what it goes through");
            w.WriteByte((byte)((at.Z != own.Motion.Z ? ThingLevel : 0) | (speeds ? ThingSpeeds : 0) | (at.Slide.Active ? ThingSlides : 0) | (thing.Floats ? ThingFloats : 0)
                | (at.Posture == Posture.Lying ? ThingLies : 0) | (thing.Radius != 0 ? ThingBody : 0) | (thing.PassesFlaps ? ThingPassesFlaps : 0) | (weightless ? ThingWeightless : 0)));
            if (at.Z != own.Motion.Z)
                w.WriteVarUInt(CheckCoordinate(at.Z, Limits.MaxMapLevels, "z"));
            if (speeds)
            {
                w.WriteVarInt(CheckVelocity(at.VelX));
                w.WriteVarInt(CheckVelocity(at.VelY));
                w.WriteVarInt(CheckVelocity(at.VelH));
                WriteFlow(ref w, at.Flow); // version 135
            }
            if (at.Slide.Active)
            {
                WritePos(ref w, at.Slide.TargetX, at.Slide.TargetY);
                w.WriteVarUInt(at.Slide.TicksLeft);
            }
            if (thing.Radius != 0)
            {
                w.WriteByte(thing.Radius);
                w.WriteVarUInt(thing.Passes);
            }
            w.WriteVarInt(CheckOwnHeight(at.Height));
        }
    }

    private static void ReadThings(ref WireReader r, OwnBlock own)
    {
        if (!own.HasMotion)
            throw Bad("a private block has taken things and no motion");
        int count = r.ReadCount(Limits.MaxTakenThings, 5);
        if (count == 0)
            throw Bad("a private block flags taken things and has none");
        long previous = 0;
        for (int i = 0; i < count; i++)
        {
            long id = previous = ReadId(ref r, previous, true);
            long x = own.Motion.X + r.ReadVarInt(), y = own.Motion.Y + r.ReadVarInt();
            if (x is < 0 or > ushort.MaxValue || y is < 0 or > ushort.MaxValue)
                throw Bad("a taken thing's position is outside the map's range");
            CheckPos((int)x, (int)y);
            byte parts = r.ReadByte();
            var at = new MotionState { X = (int)x, Y = (int)y, Z = own.Motion.Z, Posture = (parts & ThingLies) != 0 ? Posture.Lying : Posture.Standing, Driver = (parts & ThingWeightless) != 0 ? MotionDriver.ZeroG : MotionDriver.Grounded };
            if ((parts & ThingLevel) != 0)
            {
                at.Z = ReadRanged(ref r, 1, Limits.MaxMapLevels, "a taken thing's level");
                if (at.Z == own.Motion.Z)
                    throw Bad("a taken thing names the own level");
            }
            if ((parts & ThingSpeeds) != 0)
            {
                (at.VelX, at.VelY, at.VelH) = (ReadVelocity(ref r), ReadVelocity(ref r), ReadVelocity(ref r));
                at.Flow = ReadFlow(ref r);
                if ((at.VelX | at.VelY | at.VelH) == 0 && !at.Flow.Active)
                    throw Bad("a taken thing flags speeds and has none");
            }
            if ((parts & ThingSlides) != 0)
            {
                ReadPos(ref r, out int toX, out int toY);
                at.Slide = new Slide(toX, toY, (ushort)ReadRanged(ref r, 1, ushort.MaxValue, "the ticks of a taken thing's slide"));
            }
            byte radius = 0;
            ushort passes = 0;
            if ((parts & ThingBody) != 0)
            {
                radius = r.ReadByte();
                passes = (ushort)ReadRanged(ref r, 0, ushort.MaxValue, "a taken body's pass flags");
            }
            if (((parts & ThingBody) != 0) != (radius != 0) || radius == 0 && (parts & ThingPassesFlaps) != 0)
                throw Bad("a taken body has no radius, or a thing that is none gets through flaps");
            long height = r.ReadVarInt();
            at.Height = (int)CheckOwnHeight(height);
            own.Things.Add(new TakenThing(id, at, radius, passes, (parts & ThingFloats) != 0, (parts & ThingPassesFlaps) != 0));
        }
    }
}
