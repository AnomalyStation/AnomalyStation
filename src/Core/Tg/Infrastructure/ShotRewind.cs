using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

public partial class obj_projectile
{
    /// <summary>
    /// DEVIATION(DV527): how many ticks behind the world the shooter's client drew the others when it aimed (the click's <c>anomaly-rewind</c>,
    /// up to <see cref="ShotRewind.MaxTicks"/>); 0: the shot is tested against where they are.
    /// </summary>
    public float dm_rewind;
}

/// <summary>
/// DEVIATION(DV527): lag compensation of aimed shots. A client draws the other mobs as they were a render delay and its latency ago, and its
/// click reaches the server later still: a shot aimed at a running mob's drawn body went where the body had been. Each tick the walking
/// capsules' points are kept for <see cref="MaxTicks"/> ticks; an aimed shot whose click said how far behind its client drew
/// (<see cref="obj_projectile.dm_rewind"/>) tests a capsule mob at the point it had that many ticks before each tick of its flight
/// (interpolated as the client interpolates, <c>SampleInterpolator</c>), and only there: the mob's body where it stands now neither blocks the
/// shot nor is hit.
/// </summary>
public static class ShotRewind
{
    /// <summary>
    /// The most a shot is tested in the past: 12 ticks, 0.6 s. A client draws the others about 0.25 s behind the server's newest tick at a
    /// 0.13 s round trip (its render delay, the way here, its clock's margin), and the click takes the way back and the input buffer on top.
    /// </summary>
    public const int MaxTicks = 12;

    /// <summary>A move of more than this many tiles between two kept ticks is a jump (a teleport, a level change), not drawn between them.</summary>
    public const double JumpTiles = 2.5;

    /// <summary>The world phase that keeps the points, after the locomotion's follow phase.</summary>
    public const string PhaseName = "shot rewind";

    private const int Kept = MaxTicks + 2;

    private readonly record struct Point(long Tick, int X, int Y, int Z, int Height);

    private sealed class History
    {
        internal readonly SortedDictionary<long, Point[]> Points = new();
        internal readonly Dictionary<long, int> Next = new();
        internal long LastTick = -1;
    }

    private static History Of(World world) => world.GetExtension(static _ => new History());

    /// <summary>Keeps the points of the walking capsules at the end of this tick (the locomotion's follow phase, after every capsule followed its mob).</summary>
    internal static void Record(World world, IReadOnlyDictionary<long, LocomotionSeam.Capsule> capsules)
    {
        History h = Of(world);
        h.LastTick = world.Tick;
        if (h.Points.Count != capsules.Count)
        {
            foreach (long id in h.Points.Keys.Where(id => !capsules.ContainsKey(id)).ToList())
            {
                h.Points.Remove(id);
                h.Next.Remove(id);
            }
        }
        foreach ((long id, LocomotionSeam.Capsule c) in capsules)
        {
            if (!h.Points.TryGetValue(id, out Point[] ring))
            {
                h.Points[id] = ring = new Point[Kept];
                h.Next[id] = 0;
            }
            else if (LocomotionSeam.Rests(world, c))
                continue; // it is still at its last point
            int next = h.Next[id];
            Point last = ring[(next + Kept - 1) % Kept];
            if (last.Tick != 0 && last.Tick < world.Tick - 1)
            {
                ring[next] = last = last with { Tick = world.Tick - 1 }; // it rested there until now
                next = (next + 1) % Kept;
            }
            c.Lie(last.Tick == world.Tick - 1 && last.Z == c.State.Z ? (c.State.X - last.X, c.State.Y - last.Y) : (0, 0));
            ring[next] = new Point(world.Tick, c.State.X, c.State.Y, c.State.Z, c.State.Height);
            h.Next[id] = (next + 1) % Kept;
        }
    }

    /// <summary>
    /// The centre (absolute tile pixels) mob <paramref name="mobId"/> had at <paramref name="tick"/> (a fraction between two kept ticks is
    /// interpolated), its level and how high over that its feet were (<paramref name="up"/>); false when the tick is the last kept one or later (its point now applies) or
    /// nothing was kept of it.
    /// </summary>
    public static bool TryPointAt(World world, long mobId, double tick, out double x, out double y, out int z, out double up)
    {
        x = y = up = 0;
        z = 0;
        History h = Of(world);
        if (tick >= h.LastTick || !h.Points.TryGetValue(mobId, out Point[] ring))
            return false;
        Point before = default, after = default;
        bool hasBefore = false, hasAfter = false;
        foreach (Point p in ring)
        {
            if (p.Tick == 0) // a slot not filled yet (the world's ticks start at 1)
                continue;
            if (p.Tick <= tick && (!hasBefore || p.Tick > before.Tick))
                (before, hasBefore) = (p, true);
            if (p.Tick >= tick && (!hasAfter || p.Tick < after.Tick))
                (after, hasAfter) = (p, true);
        }
        if (!hasBefore && !hasAfter)
            return false;
        Point a = hasBefore ? before : after, b = hasAfter ? after : before; // older than the oldest kept: the oldest
        double f = b.Tick > a.Tick ? (tick - a.Tick) / (b.Tick - a.Tick) : 0;
        int level = MotionMath.LevelHeight(LevelHeight.Of(world).Millimetres), climbed = b.Height - a.Height + (b.Z - a.Z) * level;
        // (up the stairs or down a hole one is about as high in the world after the change of level as before: the client draws that as one motion)
        if (a.Z != b.Z && Math.Abs(climbed) > level * 3 / 4 || Math.Abs(b.X - a.X) > JumpTiles * 256 || Math.Abs(b.Y - a.Y) > JumpTiles * 256)
            (a, f) = (f < 0.5 ? a : b, 0);
        x = (a.X + (b.X - a.X) * f) / 8.0;
        y = (a.Y + (b.Y - a.Y) * f) / 8.0;
        up = (a.Height + climbed * f) / 8.0;
        z = a.Z;
        return true;
    }

    /// <summary>The tick <paramref name="p"/> tests the others at now (its rewind before the world's tick), or null for a shot that is not rewound.</summary>
    public static double? TickOf(obj_projectile p) => p.dm_aimed && p.dm_rewind > 0 && World.Current is World world ? world.Tick - p.dm_rewind : null;

    /// <summary>The centre <paramref name="p"/> tests <paramref name="target"/> at (absolute tile pixels, z, the height of its feet), when the shot is rewound and the mob kept.</summary>
    public static bool TryPointFor(obj_projectile p, atom_movable target, out double x, out double y, out int z, out double up)
    {
        x = y = up = 0;
        z = 0;
        return TickOf(p) is double tick && TryPointAt(World.Current, target.dm_id, tick, out x, out y, out z, out up);
    }

}
