using System.Collections.Immutable;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV2059): what drifts through open space with nobody near is left alone for a second at a time, for five with everybody very far away, and then goes the way of that time
/// in one step, along the same path (docs/ai/specs/real-3d-things.md, "What drifts"). tg steps it a tile at a time for as long as it drifts, seen or not. The flight seam keeps the
/// items of this kind (FlightSeam.Naps.cs), the locomotion seam the loose things (LocomotionSeam.Naps.cs).
/// </summary>
public sealed class FarDrift
{
    // How long a thing is left alone (ticks), and how far off (tiles) everybody has to be for that: farther than a client is told of a thing (64, and 8 more until it forgets it), by
    // more than the two come closer meanwhile. Each is a part of the one before.
    private static readonly ImmutableArray<(int Ticks, int Far)> Naps = [(100, 300), (20, 110)];

    // Who is this many tiles from where anybody was a tick ago did not come there on their own: they were taken there, or look out of another eye.
    private const int Leap = 6;

    private List<(int X, int Y, int Z)> _people = new(), _before = new();
    private readonly List<(int X, int Y, int Z)> _arrived = new();
    private long _gathered = -1;

    internal static FarDrift Of(World world) => world.GetExtension(static _ => new FarDrift());

    /// <summary>
    /// The tick in which to look again at what goes straight on from a place (tiles, levels) by so much a tick; 0 when it cannot be left alone: somebody may come to see it, or something
    /// built or an end of space may lie on its way. Each thing has a tick of its own, so that a thousand of them are not all looked at in the same.
    /// </summary>
    internal long WakesAt(World world, long id, (double X, double Y, double Z) from, (double X, double Y, double Z) way)
    {
        Gather(world);
        foreach ((int ticks, int far) in Naps)
        {
            long nap = ticks - (world.Tick + id) % ticks;
            (int west, int east) = Span(from.X, way.X * nap);
            (int south, int north) = Span(from.Y, way.Y * nap);
            (int low, int high) = Span(from.Z, way.Z * nap);
            if (IsUnseen(west - far, south - far, low - far, east + far, north + far, high + far) && MapGrid.Of(world).IsBare(west, south, low, east, north, high))
                return world.Tick + nap;
        }
        return 0;

        static (int, int) Span(double a, double way) => ((int)Math.Floor(a + Math.Min(way, 0)) - 1, (int)Math.Ceiling(a + Math.Max(way, 0)) + 1);
    }

    /// <summary>Whether a place (tiles, levels) is nearer than so many tiles to somebody's body or eye.</summary>
    internal bool IsNear(World world, (double X, double Y, double Z) at, int tiles)
    {
        Gather(world);
        foreach ((int x, int y, int z) in _people)
            if (Math.Abs(x - at.X) < tiles && Math.Abs(y - at.Y) < tiles && Math.Abs(z - at.Z) < tiles)
                return true;
        return false;
    }

    private bool IsUnseen(int west, int south, int low, int east, int north, int high)
    {
        foreach ((int x, int y, int z) in _people)
            if (x > west && x < east && y > south && y < north && z > low && z < high)
                return false;
        return true;
    }

    /// <summary>Whether somebody came near all at once since the last tick: what is there has to be looked at now, whenever it was to be. Asked in every tick in which something is left alone.</summary>
    internal bool HasArrivals(World world)
    {
        Gather(world);
        return _arrived.Count > 0;
    }

    /// <summary>Whether a place (tiles, levels) is near one of those who arrived.</summary>
    internal bool IsNearArrival(double x, double y, double z)
    {
        int far = Naps[^1].Far;
        foreach ((int px, int py, int pz) in _arrived)
            if (Math.Abs(px - x) < far && Math.Abs(py - y) < far && Math.Abs(pz - z) < far)
                return true;
        return false;
    }

    // Where the bodies and the eyes of all players are, once a tick
    private void Gather(World world)
    {
        if (_gathered == world.Tick)
            return;
        _gathered = world.Tick;
        (_people, _before) = (_before, _people);
        _people.Clear();
        _arrived.Clear();
        foreach (client who in Dm.each<client>(GLOB.clients))
        {
            Add(who.mob);
            if (who.eye is atom eye && eye != who.mob)
                Add(eye);
        }

        void Add(atom one)
        {
            if (get_turf(one) is not turf { dm_on_grid: true } on)
                return;
            (int X, int Y, int Z) at = (on.dm_grid_x, on.dm_grid_y, on.dm_grid_z);
            // (mostly the same people in the same order)
            if (!(_people.Count < _before.Count && IsStep(at, _before[_people.Count])) && !_before.Exists(was => IsStep(at, was)))
                _arrived.Add(at);
            _people.Add(at);
        }

        static bool IsStep((int X, int Y, int Z) a, (int X, int Y, int Z) b) => Math.Abs(a.X - b.X) < Leap && Math.Abs(a.Y - b.Y) < Leap && Math.Abs(a.Z - b.Z) < Leap;
    }

    /// <summary>
    /// Puts a thing on the tile of the place it drifted to. If it was alone on a tile made for it, that tile goes along: nothing is made, and only who follows where things are hears of
    /// it. Else tg moves it onto a tile there.
    /// </summary>
    internal static async DmTask TakeTo(atom_movable thing, int x, int y, int z)
    {
        MapGrid grid = MapGrid.Current;
        var here = thing.loc as turf;
        if (here == null || (here.dm_grid_x, here.dm_grid_y, here.dm_grid_z) == (x, y, z))
            return;
        bool own = here.dm_goes_along && here.dm_held.Count == 1 && !here.dm_contents_handed_out;
        (int fromX, int fromY, int fromZ) = (here.dm_grid_x, here.dm_grid_y, here.dm_grid_z);
        if (own && IsQuiet(thing, fromZ != z) && grid.TryCarry(here, x, y, z))
        {
            bool crosses = (fromX - 1 >> 3, fromY - 1 >> 3, fromZ) != (x - 1 >> 3, y - 1 >> 3, z); // (into other chunks than the replicator has it in)
            ShapeIndex.Of(World.Current).WentAlong(thing, x - fromX, y - fromY, z - fromZ, crosses);
            return;
        }
        bool isNew = grid.TurfAt(x, y, z) == null;
        if (grid.Make(x, y, z) is not { } to)
            return;
        to.dm_goes_along |= isNew;
        await thing.forceMove(to);
        if (own)
            grid.LetGo(here);
    }

    // Whether nothing waits for word of a thing's moves: no signal, no light of its own, no cell of tg's spatial grid, nobody tied to it. What lies in a thing hears of another level too.
    private static bool IsQuiet(atom_movable thing, bool otherLevel)
        => HearsOnlyItsTile(thing._listen_lookup?[COMSIG_MOVABLE_MOVED]) && !Dm.truthy(HAS_SPATIAL_GRID_CONTENTS(thing)) && Dm.length(thing.light_sources) == 0f && Dm.length(thing.buckled_mobs) == 0f
            && !(otherLevel && (thing.dm_held.Count > 0 || Dm.truthy(thing._listen_lookup?[COMSIG_MOVABLE_Z_CHANGED])));

    // Whether all of them (a crate has five) only listen to change over to the next tile, or to let go of who stood on the last: this one goes along, and nobody stands on it.
    private static bool HearsOnlyItsTile(object listeners)
    {
        if (listeners is not DmList several)
            return listeners is null or datum_element_connect_loc or datum_component_connect_loc_behalf or datum_element_climb_walkable or datum_component_soapbox;
        foreach (object one in Dm.each(several))
            if (!HearsOnlyItsTile(one))
                return false;
        return true;
    }
}
