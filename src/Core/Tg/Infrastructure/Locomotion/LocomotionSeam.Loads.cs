using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV2024): in tg the items of an open crate or locker lie on its tile, and one who drags it to the next tile leaves them behind. Here they lie in it and go where it
// goes, from tile to tile in tg's world and at its very place in the clients' (ReplicatedFields.WireMount), until somebody takes or throws them, it shuts, or it is gone. The wind,
// a pull and a belt take it along, not them. What it only passes over stays on the floor; so do people and all that is no item, as in tg. What lies on a rolling table, which tg
// moves after it a tile at a time, goes the same way.

public partial class atom_movable
{
    /// <summary>The open crate or locker an item lies in, or the rolling table it lies on, which takes it along (<see cref="LocomotionSeam.NoteInto"/>); null for none.</summary>
    public atom_movable dm_lies_in;
}

public static partial class LocomotionSeam
{
    // What lies in one thing, and where that was after the last tick.
    internal sealed class Load
    {
        public atom_movable In;
        public turf On;
        public MotionState At;
        public readonly List<obj_item> Items = new();
    }

    // How near its middle (tiles) an item has to come to rest to lie in it, from side to side and from front to back.
    private const double HalfWide = 0.25, HalfDeep = 0.2;

    // How far from its middle (tiles) the pixel offsets of an item in it may take that; and on a table, or on a tile.
    private const double Inside = 0.18, OnTop = 0.45;

    /// <summary>Whether items lie in a thing or on it and go along with it, not on its tile.</summary>
    internal static bool Carries(atom_movable thing)
        => !QDELETED(thing) && (thing is obj_structure_closet closet ? Dm.truthy(closet.opened) : thing is obj_structure_table_rolling);

    /// <summary>
    /// An item came onto the tile of something that takes items along: from the end of this tick on it lies in it, if it was <paramref name="put"/> into it, or came to rest there
    /// within its walls.
    /// </summary>
    internal static void NoteInto(obj_item item, atom_movable into, bool put)
    {
        if (World.CurrentOrNull is not World world || Seam.Of(world) is not { Installed: true } seam)
            return;
        FlightSeam.Of(world); // (its phase ends with CarryLoads)
        seam.Arrived.Add((item, into, put));
    }

    /// <summary>The end of a tick: what came into something lies in it now, and what lies in something is on its tile, wherever tg or its own step took it.</summary>
    internal static void CarryLoads(World world)
    {
        Seam seam = Seam.Of(world);
        foreach ((obj_item item, atom_movable into, bool put) in seam.Arrived.OrderByDescending(a => a.Put)) // (what was put into a locker, or falls out as it opens, lies in no other one there)
            if (Carries(into) && into.loc is turf on && Lies(item) && !item.dm_flight.IsMoving && item.dm_lies_in == null
                && (put ? get_dist(item, on) <= 1 : ReferenceEquals(item.loc, on) && IsWithin(world, item, into, on)))
                LayIn(world, seam, item, into, on);
        seam.Arrived.Clear();
        if (seam.Loads.Count == 0)
            return;
        foreach (Load load in seam.Loads.Values.ToList())
        {
            turf was = load.On;
            load.On = Carries(load.In) ? load.In.loc as turf : null;
            foreach (obj_item item in load.Items.ToList())
                if (load.On == null || !Lies(item) || !item.dm_flight.IsNone || !ReferenceEquals(item.loc, was) && !ReferenceEquals(item.loc, load.On))
                    Leave(world, load, item, was);
                else if (!ReferenceEquals(item.loc, load.On))
                    Waiting.Detach(item.forceMove(load.On));
            if (load.Items.Count == 0)
                seam.Loads.Remove(load.In.dm_id);
            else
                load.At = WhereIs(world, load.In, load.On);
        }
    }

    // Whether an item just lies there: nobody has it, drags it or throws it.
    private static bool Lies(obj_item item) => !QDELETED(item) && item.loc is turf && item.pulledby == null && item.throwing == null && !Dm.truthy(item.anchored);

    private static bool IsWithin(World world, obj_item item, atom_movable into, turf on)
    {
        (double x, double y, _) = FlightSeam.LiesAt(world, item);
        MotionState at = WhereIs(world, into, on);
        (double east, double north) = (Math.Abs(x - MotionMath.ToTiles(at.X)), Math.Abs(y - MotionMath.ToTiles(at.Y)));
        return ((int)Dm.num(into.dir) & (MotionDir.East | MotionDir.West)) != 0 ? east <= HalfDeep && north <= HalfWide : east <= HalfWide && north <= HalfDeep;
    }

    private static void LayIn(World world, Seam seam, obj_item item, atom_movable into, turf on)
    {
        if (!seam.Loads.TryGetValue(into.dm_id, out Load load))
            seam.Loads.Add(into.dm_id, load = new Load { In = into, On = on, At = WhereIs(world, into, on) });
        if (!item.dm_flight.IsNone)
        {
            (double x, double y, _) = FlightSeam.LiesAt(world, item); // it stays where it came to rest
            (item.pixel_x, item.pixel_y) = (MathF.Round((float)(x - MotionMath.ToTiles(load.At.X)) * FlightArc.PixelsPerTile), MathF.Round((float)(y - MotionMath.ToTiles(load.At.Y)) * FlightArc.PixelsPerTile));
        }
        load.Items.Add(item);
        item.dm_lies_in = into;
        if (seam.Things.Remove(item.dm_id))
            ShapeIndex.Of(world).Changed(item);
        FlightSeam.Glide(item, FlightArc.None); // (its rest point on the tile)
        PresentationSinks.Of(world).Replication?.Moved(item);
        if (!ReferenceEquals(item.loc, on))
            Waiting.Detach(item.forceMove(on)); // (it was taken over the border in this very tick)
    }

    // It lies in it no longer. Unless somebody took or moved it, it is where it lay in it: on the floor, or falling to it.
    private static void Leave(World world, Load load, obj_item item, turf was)
    {
        load.Items.Remove(item);
        item.dm_lies_in = null;
        PresentationSinks.Of(world).Replication?.Moved(item);
        if (!Lies(item) || !item.dm_flight.IsNone || !ReferenceEquals(item.loc, was))
            return;
        (double x, double y, double lift) = PlaceIn(load, item);
        (x, y) = (Math.Clamp(x, was.x - OnTop, was.x + OnTop), Math.Clamp(y, was.y - OnTop, was.y + OnTop));
        FlightSeam.Glide(item, FlightArc.Rest(world.Tick, (float)x, (float)y, (int)was.z, (float)lift));
        if (lift > FlightSeam.FloorLift(was))
            FlightSeam.LetFall(item, (float)lift);
        OutputSeam.NoteArrived(item); // (it did not fit into a crate that was shut)
    }

    /// <summary>Where an item lies that lies in something (tiles, and pixels over the floor); null when it does not, or was taken out of it since the last tick.</summary>
    internal static (double X, double Y, double Lift)? PlaceIn(World world, atom_movable item)
        => item.dm_lies_in is { } into && item is obj_item inside && Seam.Of(world).Loads.TryGetValue(into.dm_id, out Load load) && ReferenceEquals(item.loc, load.On)
            ? PlaceIn(load, inside) : null;

    private static (double X, double Y, double Lift) PlaceIn(Load load, obj_item item)
    {
        bool table = load.In is obj_structure_table;
        double most = table ? OnTop : Inside;
        double Off(object pixels) => Math.Clamp(Dm.num(pixels) / FlightArc.PixelsPerTile, -most, most);
        return (MotionMath.ToTiles(load.At.X) + Off(item.pixel_x), MotionMath.ToTiles(load.At.Y) + Off(item.pixel_y),
            MotionMath.ToTiles(load.At.Height) * FlightArc.PixelsPerTile + (table ? FlightSeam.TableTopPixels : 0));
    }

    /// <summary>Whether somebody is on top of a table, not beside it on its tile.</summary>
    internal static bool IsOnTop(mob_living mob)
        => World.CurrentOrNull is not World world || !Seam.Of(world).Capsules.TryGetValue(mob.dm_id, out Capsule c)
            || c.State.Height >= MotionMath.Quantize(FlightSeam.TableTopPixels / (float)FlightArc.PixelsPerTile) - MotionStep.StepUp;
}
