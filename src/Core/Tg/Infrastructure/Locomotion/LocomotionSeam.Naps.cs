using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV2059): the loose things that drift far from everybody are looked at once in a while (FarDrift). A tick costs nothing for them.
public static partial class LocomotionSeam
{
    internal sealed partial class Seam
    {
        // Those of Things that a tick looks at, and the others by the tick that wakes them.
        internal readonly SortedDictionary<long, LoosePlace> Awake = new();
        private readonly Dictionary<long, List<LoosePlace>> _asleep = new();

        internal void Keep(LoosePlace place) => Things[place.Id] = Awake[place.Id] = place;

        internal bool Release(long id)
        {
            Awake.Remove(id);
            return Things.Remove(id);
        }

        internal void Sleep(LoosePlace place, long now, long until)
        {
            (place.SleepsSince, place.WakesAt) = (now, until);
            Awake.Remove(place.Id);
            if (!_asleep.TryGetValue(place.WakesAt, out List<LoosePlace> then))
                _asleep[place.WakesAt] = then = new List<LoosePlace>();
            then.Add(place);
        }

        // The naps that are over with this tick, and those near which somebody arrived.
        internal void WakeUp(World world)
        {
            if (_asleep.Count == 0)
                return;
            if (_asleep.Remove(world.Tick, out List<LoosePlace> due))
            {
                foreach (LoosePlace place in due)
                    if (place.SleepsSince != 0 && place.WakesAt == world.Tick)
                        Wake(place);
            }
            FarDrift far = FarDrift.Of(world);
            if (!far.HasArrivals(world))
                return;
            foreach (LoosePlace place in _asleep.Values.SelectMany(places => places))
            {
                if (place.SleepsSince == 0)
                    continue;
                (double x, double y, double z) = PlaceOf(in place.State, View.LevelHeight);
                (double wayX, double wayY, double wayZ) = WayOf(in place.State, View.LevelHeight);
                long ticks = world.Tick - place.SleepsSince;
                if (far.IsNearArrival(x + wayX * ticks, y + wayY * ticks, z + wayZ * ticks))
                    Wake(place);
            }
        }

        // From this tick on it is looked at again: first it goes the way that it slept through (Nap).
        internal void Wake(LoosePlace place)
        {
            if (Things.TryGetValue(place.Id, out LoosePlace known) && known == place)
                Awake[place.Id] = place;
        }
    }

    /// <summary>tg moved a thing itself: one that sleeps wakes up, and its place follows.</summary>
    internal static void Rouse(World world, atom_movable thing)
    {
        Seam seam = Seam.Of(world);
        if (seam.Things.TryGetValue(thing.dm_id, out LoosePlace place) && place.SleepsSince != 0)
            seam.Wake(place);
    }

    // The tick until which nothing can happen to a loose thing, as it drifts at an even speed and is lonely; 0 when it has to be looked at in every tick.
    private static long NapsUntil(World world, Seam seam, LoosePlace place)
    {
        Flow flow = place.State.Flow;
        obj thing = place.Thing;
        if (world.Tick < place.Look || world.Tick < place.From || place.IsCarried || place.StandsAt != 0 || (place.BeforeX, place.BeforeY) != (0, 0) || place.Lean.Leans
            || !flow.Active || (flow.FromX, flow.FromY, flow.FromZ) != (flow.ToX, flow.ToY, flow.ToZ) || (flow.ToX, flow.ToY, flow.ToZ) != (flow.ThenX, flow.ThenY, flow.ThenZ)
            || MotionStep.Falls(in place.State) || QDELETED(thing) || thing.pulledby != null || !OpenSpace.Has(place.State.Z) || seam.Loads.ContainsKey(place.Id) || !Floats(thing))
            return 0;
        return FarDrift.Of(world).WakesAt(world, place.Id, PlaceOf(in place.State, seam.View.LevelHeight), WayOf(in place.State, seam.View.LevelHeight));
    }

    // Where a loose thing is, and how far its flow takes it in a tick: tiles and levels.
    private static (double X, double Y, double Z) PlaceOf(in MotionState at, int level)
        => (at.X / (double)MotionMath.SubunitsPerTile, at.Y / (double)MotionMath.SubunitsPerTile, at.Z + at.Height / (double)level);

    private static (double X, double Y, double Z) WayOf(in MotionState at, int level)
    {
        (double x, double y, double z) = at.Flow.Goal;
        return (x / MotionMath.SubunitsPerTile, y / MotionMath.SubunitsPerTile, z / level);
    }

    // Where what only its flow carries is after some ticks: the same as by as many steps with nothing in the way (MotionStep.Coast).
    private static MotionState CoastAhead(in MotionState from, int ticks, int level)
    {
        MotionState at = from;
        int height = from.Height;
        for (int i = 0; i < ticks; i++)
        {
            (int x, int y, int z) = at.Flow.StepOf();
            (at.X, at.Y, height) = (at.X + x, at.Y + y, height + z);
            at.Flow = at.Flow.Next();
        }
        int levels = (int)Math.Floor(height / (double)level);
        (at.Z, at.Height) = (from.Z + levels, height - levels * level);
        return at;
    }

    // A thing goes on for this tick. A lonely one goes to sleep instead; one that slept is where it came to meanwhile, and sleeps on or goes on by itself.
    private static async DmTask GoOnOrNap(World world, Seam seam, LoosePlace place)
    {
        if (place.SleepsSince != 0)
        {
            int slept = (int)(world.Tick - place.SleepsSince);
            (place.SleepsSince, place.Look) = (0, world.Tick);
            obj thing = place.Thing;
            if (QDELETED(thing) || thing.loc is not turf here || (here.dm_grid_x, here.dm_grid_y, here.dm_grid_z) != place.Tile)
                return; // (tg moved it itself: its place follows)
            place.State = CoastAhead(in place.State, slept, seam.View.LevelHeight);
            float inertia = thing.inertia_moving;
            thing.inertia_moving = Dm.TRUE; // (its step keeps its way)
            try
            {
                await FarDrift.TakeTo(thing, place.State.TileX, place.State.TileY, place.State.Z);
            }
            finally
            {
                thing.inertia_moving = inertia;
            }
            if (QDELETED(thing))
                return;
            Shift(world, place);
        }
        long until = NapsUntil(world, seam, place);
        if (until != 0)
            seam.Sleep(place, world.Tick, until);
        else if (place.IsCarried || MotionStep.IsUnderWay(in place.State) || Slips(world, place))
            await GoOn(world, seam, place);
    }
}
