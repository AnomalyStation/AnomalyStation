using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV2015): a creature finds its way between the shapes of things, for a body as wide as its own, up and down stairs and through holes (Motion.WaySearch,
// docs/ai/specs/real-3d-ways.md). tg's search from tile to tile, on one level, stays for what is not a creature's walk.

public static partial class LocomotionSeam
{
    // What the searches of all creatures together may visit in a tick (about 0.7 ms), and one of them before the next has its turn.
    private const int VisitsATick = 800, VisitsATurn = 400;

    // After so many visits a search gives up; the second is for a way of more than FarTiles.
    private const int Visits = 4000, FarVisits = 12000, FarTiles = 60;

    private const float WayTiles = 30f; // the longest way for a walk that names none (tg's max_distance)
    private const int LetsTicks = 10; // so long an answer counts whether a thing lets it through
    private const int PathAhead = 8; // how many points of its way it looks ahead
    private const int OffWay = MotionMath.SubunitsPerTile / 2; // farther than 1 m beside its way it has lost it
    private const int BackOn = 48; // and nearer it goes back onto it, so far ahead
    private const float DropHealth = 25f; // twice what a fall of one level costs

    /// <summary>A search under way: whether its answer is still wanted, and who gets it (null once it is not).</summary>
    internal readonly record struct Quest(WaySearch Search, Func<bool> Wanted, Action<WaySearch> Then);

    /// <summary>What one creature fits through, treads on and dares: for a search, and for a look whether it can go straight.</summary>
    internal sealed class Wayfarer(World world, Seam seam, Capsule c) : IWayfarer, ICollisionView
    {
        private readonly Dictionary<long, bool> _lets = new(); // by dm_id
        private datum_can_pass_info _info;
        private long _until;

        public MotionParams Body { get; private set; }

        public bool Flies { get; private set; }

        public bool Drops { get; private set; }

        /// <summary>As the creature is now.</summary>
        internal Wayfarer Now()
        {
            (Body, Flies) = (BodyOf(c) with { Radius = WidthHere(seam, c) }, Floats(c.Mob));
            Drops = c.Walk?.Target is mob_living prey && Hunts(c.Mob, prey) && Dm.num(c.Mob.health) > DropHealth;
            if (world.Tick >= _until)
            {
                _lets.Clear();
                (_info, _until) = (null, world.Tick + LetsTicks);
            }
            return this;
        }

        private datum_move_loop_has_target_jps Loop => c.Walk?.Owner as datum_move_loop_has_target_jps;

        private bool Asks(atom thing) => Dm.truthy(thing.CanAStarPass(thing.dir, _info ??= Dm.@new<datum_can_pass_info>(c.Mob, Loop?.access ?? c.Mob.get_access())));

        public bool MayEnter(int x, int y, int z)
        {
            turf cell = MapView.TurfAt(world, x, y, z);
            if (cell == null)
                return MapView.IsUnmade(world, x, y, z); // (nothing is there, and space is safe to cross)
            if (!IsSafe(c.Mob, cell) || ReferenceEquals(cell, Loop?.avoid))
                return false;
            foreach (atom thing in cell.dm_held)
                if (thing.can_astar_pass == CANASTARPASS_ALWAYS_PROC && !Dm.truthy(thing.density) && thing is not obj_structure_stairs && !Asks(thing))
                    return false; // (a flight of stairs has its shape for that)
            return true;
        }

        /// <summary>What it passes itself, and tg's CanAStarPass: a door that opens for it.</summary>
        public bool LetsThrough(int x, int y, int z, byte thing)
        {
            if (seam.Sees(c).LetsThrough(x, y, z, thing))
                return true;
            if (ThingAt(world, x, y, z, thing) is not { } what)
                return false;
            if (!_lets.TryGetValue(what.dm_id, out bool lets))
                _lets[what.dm_id] = lets = Asks(what);
            return lets;
        }

        public WalkTile ShapeAt(int x, int y, int z) => seam.View.ShapeAt(x, y, z);

        public int LevelHeight => seam.View.LevelHeight;

        public bool IsSolid(int x, int y, int z) => seam.View.IsSolid(x, y, z);

        public TileEdges EdgesOf(int x, int y, int z) => seam.View.EdgesOf(x, y, z);

        public void GatherCapsules(int x, int y, int z, int range, long exclude, List<CapsuleObstacle> into) => seam.View.GatherCapsules(x, y, z, range, exclude, into);
    }

    private static Wayfarer WhoOf(World world, Seam seam, Capsule c) => (c.Wayfarer ??= new Wayfarer(world, seam, c)).Now();

    // Whether a creature is after somebody to attack them.
    private static bool Hunts(mob_living mob, mob_living prey)
        => ReferenceEquals(mob is mob_living_simple_animal_hostile hostile ? hostile.target : (mob.ai_controller as datum_ai_controller)?.blackboard?[BB_CURRENT_TARGET], prey);

    /// <summary>Whether two levels stand one over the other, so that there may be a way from the one to the other.</summary>
    internal static bool AreJoined(World world, int from, int to)
    {
        for (int z = Math.Max(from, to); z > Math.Min(from, to); z--)
            if (!MapView.LinkedBelow(world, z))
                return false;
        return true;
    }

    /// <summary>Whether a creature may be after something on that something's level: its own, or one of the same stack.</summary>
    internal static bool SharesLevels(atom pawn, atom target)
        => pawn.z == target.z || IsCreature(pawn) && target.z > 0 && AreJoined(World.Current, (int)pawn.z, (int)target.z);

    /// <summary>Whether a creature goes after somebody who has left its level and may still have a way there: it does not give up because a floor hides them.</summary>
    internal static bool Follows(mob_living mob, atom target)
        => mob.z != target.z && SharesLevels(mob, target) && TryCreature(mob, out _, out _, out Capsule c) && c.Walk is { Failed: 0 } walk && ReferenceEquals(walk.Target, target);

    // ---- searching ----

    // The searches under way go on, each in its turn, as far as the tick's visits last.
    private static void SeekOn(World world, Seam seam)
    {
        if (seam.VisitsAt != world.Tick)
            (seam.VisitsAt, seam.VisitsLeft) = (world.Tick, VisitsATick);
        while (seam.VisitsLeft > 0 && seam.Quests.TryDequeue(out Quest quest))
        {
            WaySearch search = quest.Wanted() ? quest.Search : null;
            int turn = Math.Min(seam.VisitsLeft, VisitsATurn), left = turn;
            bool over = search == null || search.Go(ref left);
            seam.VisitsLeft -= turn - left;
            if (over)
                quest.Then(search);
            else
                seam.Quests.Enqueue(quest);
        }
    }

    private static WaySearch SearchFor(World world, Seam seam, Capsule c, float near, in Goal goal, float longest)
    {
        ShapeIndex shapes = ShapeIndex.Of(world);
        shapes.Refresh();
        shapes.Ways.Tick(world.Tick);
        longest *= 1.5f; // (tg counts a step aslant as one)
        return new WaySearch(shapes.Ways, WhoOf(world, seam, c), new WayPoint(c.State.X, c.State.Y, c.State.Z), c.State.Height, GoalOf(c, near, goal),
            (int)(longest * MotionMath.SubunitsPerTile), longest > FarTiles ? FarVisits : Visits);
    }

    // Where a way to a goal ends: where the walk does, or with the body over a thing that lies too near a wall for that.
    private static WayGoal GoalOf(Capsule c, float near, in Goal goal)
        => new(goal.X, goal.Y, goal.Z, Math.Max(StopOf(c, near, goal), Subunits(c.Size.Here)), near >= 2f ? (int)(near * MotionMath.SubunitsPerTile) : 0, goal.Solid ? goal.Tile : null, goal.Height);

    // Searches for a walk's way. When there is none, one of tg's path loops is told so, and any other walk goes to the place nearest to its goal.
    private static void Seek(World world, Seam seam, Capsule c, Walk w, in Goal goal, float longest, datum_move_loop_has_target_jps loop = null)
    {
        w.Search = SearchFor(world, seam, c, w.Near, goal, longest);
        w.AskAt = world.Tick + AskTicks;
        var from = new WayPoint(c.State.X, c.State.Y, c.State.Z);
        (int X, int Y, int Z) to = goal.Place;
        (WayGoal end, int height) = (GoalOf(c, w.Near, goal), c.State.Height);
        seam.Quests.Enqueue(new Quest(w.Search, () => ReferenceEquals(c.Walk, w) && c.OnGrid, search =>
        {
            w.Search = null;
            DmList tiles = null;
            if (search != null)
            {
                w.Failed = search.Found ? 0 : w.Failed + 1;
                if (!search.Found)
                    w.AskAt = world.Tick + (AskTicks << Math.Min(w.Failed - 1, 3));
                if (IS_EVLOGGING() || search.Found && Dm.truthy(loop?._listen_lookup?[COMSIG_MOVELOOP_JPS_FINISHED_PATHING]))
                    tiles = TilesOf(world, WhoOf(world, seam, c), from, height, search.Way, end);
                else if (search.Found && loop != null)
                    tiles = Dm.list(locate(to.X, to.Y, to.Z)); // (nobody looks at the others)
                search.Way.Insert(0, from);
                (w.Way, w.At, w.WayTo, w.Climbs, w.LookAt) = (search.Found || loop == null ? search.Way : null, 1, to, false, 0);
            }
            if (loop == null && tiles != null)
                EVLOG_PATH(c.Mob, EVLOG_CATEGORY_JPS, "Planned way", tiles);
            else if (loop != null && !QDELETED(loop))
                loop.on_finish_pathing(search is { Found: true } ? tiles : null);
        }));
        if (loop == null) // (tg's path finder never answers within the call: a bot starts to listen for the answer only after it)
            SeekOn(world, seam);
    }

    // The tiles a body will come over on its way, one beside the other, without the one it starts on: it goes as in Next and Along, straight to the goal where it can, else
    // to the farthest of the next points, and after every tile it looks again.
    private static DmList TilesOf(World world, Wayfarer who, WayPoint at, int height, List<WayPoint> way, WayGoal goal)
    {
        DmList tiles = Dm.list();
        for (int i = 0; i < way.Count;)
        {
            int past = way.FindIndex(i, p => p.Kind != WayKind.Walk), last = (past < 0 ? way.Count : past) - 1;
            WayPoint to = way[Math.Max(i, last)];
            if (last <= i || past < 0 && CanGo(goal))
            {
                i = Math.Max(i, last) + 1;
            }
            else
            {
                for (last = Math.Min(last, i + PathAhead - 1); last > i && !CanGo(new WayGoal(way[last].X, way[last].Y, way[last].Z));)
                    last--;
                (i, to) = (last, way[last]);
                double far = Length(to.X - at.X, to.Y - at.Y) / MotionMath.SubunitsPerTile;
                if (far > 1)
                    to = new WayPoint(at.X + (int)((to.X - at.X) / far), at.Y + (int)((to.Y - at.Y) / far), at.Z);
                else
                    i++;
            }
            Cross(world, tiles, at, to);
            (at, height) = (to, 0);
        }
        return tiles;

        bool CanGo(in WayGoal to) => WaySearch.IsStraight(who, who, at.X, at.Y, at.Z, height, in to, who.Body, out _);
    }

    // The tiles that a line comes to after the one it starts on, over their sides and not their corners.
    private static void Cross(World world, DmList tiles, in WayPoint a, in WayPoint b)
    {
        (int X, int Y, int Z) at = (MotionMath.TileOf(a.X), MotionMath.TileOf(a.Y), a.Z), to = (MotionMath.TileOf(b.X), MotionMath.TileOf(b.Y), b.Z);
        (int ux, int uy) = (Math.Sign(to.X - at.X), Math.Sign(to.Y - at.Y));
        long east = Math.Abs(b.X - a.X), north = Math.Abs(b.Y - a.Y);
        while (at != to)
        {
            const int tile = MotionMath.SubunitsPerTile;
            long side = Math.Abs(at.X * tile + ux * tile / 2 - a.X), top = Math.Abs(at.Y * tile + uy * tile / 2 - a.Y);
            if (at.X != to.X && (at.Y == to.Y || side * north <= top * east))
                at.X += ux;
            else
                at.Y += uy;
            at.Z = (at.X, at.Y) == (to.X, to.Y) ? to.Z : Math.Min(a.Z, b.Z); // (a flight of stairs stands on the lower of its levels)
            if (MapView.TurfAt(world, at.X, at.Y, at.Z) is { } on)
                tiles.Add(on);
        }
    }

    /// <summary>One of tg's path loops asks for a way for a creature: the answer comes to its <c>on_finish_pathing</c> when the bodies move next, or in a few ticks.</summary>
    internal static void Seek(datum_move_loop_has_target_jps loop)
    {
        if (!TryWalk(loop, WalkKind.Way, loop.target, Dm.num(loop.minimum_distance), out _) || !TryCreature(loop.moving, out World world, out Seam seam, out Capsule c)
            || c.Walk is not { } w || !ReferenceEquals(w.Owner, loop) || !TryGoal(world, seam, c, w, out Goal goal))
            loop.on_finish_pathing(null);
        else if (w.Search == null)
            Seek(world, seam, c, w, goal, loop.max_path_length == null ? WayTiles : Dm.num(loop.max_path_length), loop);
    }

    /// <summary>Whether a creature can get to something by a way of so many of tg's tiles.</summary>
    internal static async DmTask<bool> CanGetTo(mob_living mob, atom target, float longest, float near)
    {
        if (!TryCreature(mob, out World world, out Seam seam, out Capsule c) || !TryGoal(world, seam, c, target, out Goal goal, levels: true))
            return false;
        if (IsStraight(WhoOf(world, seam, c), c, GoalOf(c, near, goal), out _))
            return true;
        WaySearch search = SearchFor(world, seam, c, near, goal, longest);
        bool over = false;
        seam.Quests.Enqueue(new Quest(search, () => !QDELETED(mob), _ => over = true));
        SeekOn(world, seam);
        while (!over)
            await stoplag();
        return search.Found;
    }

    // ---- going ----

    // The point to head for on the way to the goal: the goal itself when the body can go straight there, else the farthest point of its way that it can.
    private static (int X, int Y) Next(World world, Seam seam, Capsule c, Walk w, in Goal goal)
    {
        (int, int) from = (c.State.TileX, c.State.TileY);
        if (w.Climbs && !IsAt(seam, c, w.Way[w.At]) && (w.Way[w.At].Kind != WayKind.Flight || world.Tick < w.LookAt && from == w.LookedFrom && goal.Place == w.LookedTo))
            return (w.AimX, w.AimY); // (on the stairs and over an edge there is nothing else to look for)
        if (w.Climbs || world.Tick >= w.LookAt || from != w.LookedFrom || goal.Place != w.LookedTo || !w.Direct && Length(w.AimX - c.State.X, w.AimY - c.State.Y) < OnPoint)
        {
            (w.LookAt, w.LookedFrom, w.LookedTo, w.Climbs) = (world.Tick + LookTicks, from, goal.Place, false);
            Wayfarer who = WhoOf(world, seam, c);
            w.Direct = IsStraight(who, c, GoalOf(c, w.Near, goal), out w.Level);
            if (!w.Direct)
            {
                Ask(world, seam, c, w, goal);
                if (!Along(seam, c, w, who))
                {
                    // no way there: straight on until something stops it, which its AI may break; while one is searched for it waits
                    w.Direct = w.Owner is not datum_move_loop_has_target_jps && w.Search == null && goal.Z == c.State.Z;
                    (w.AimX, w.AimY) = (c.State.X, c.State.Y);
                    if (!w.Direct)
                        w.LookAt = world.Tick + 1;
                }
            }
        }
        return w.Direct ? (goal.X, goal.Y) : (w.AimX, w.AimY);
    }

    // It searches when it has no way, or one that leads where its goal no longer is.
    private static void Ask(World world, Seam seam, Capsule c, Walk w, in Goal goal)
    {
        if (w.Search != null || world.Tick < w.AskAt || w.Way != null && w.WayTo == goal.Place)
            return;
        if (w.Owner is not datum_move_loop_has_target_jps loop)
            Seek(world, seam, c, w, goal, WayTiles);
        else if (w.Way != null) // (without one its next firing asks)
        {
            w.AskAt = world.Tick + AskTicks;
            Waiting.DetachSync(loop.recalculate_path);
        }
    }

    // Along its way: it heads for the farthest of the next points that it can go straight to. False when it has come to the end, or lost it.
    private static bool Along(Seam seam, Capsule c, Walk w, Wayfarer who)
    {
        List<WayPoint> way = w.Way;
        w.Level = false;
        if (way == null)
            return false;
        while (w.At < way.Count && IsAt(seam, c, way[w.At]))
            w.At++;
        if (w.At < way.Count && way[w.At] is { Kind: not WayKind.Walk } climb)
        {
            (w.AimX, w.AimY, w.Climbs) = (climb.X, climb.Y, true);
            return true;
        }
        int end = w.At;
        while (end < way.Count && end < w.At + PathAhead && way[end].Kind == WayKind.Walk)
            end++;
        for (int i = end - 1; i >= w.At; i--)
        {
            if (!IsStraight(who, c, new WayGoal(way[i].X, way[i].Y, way[i].Z), out w.Level))
                continue;
            (w.At, w.AimX, w.AimY) = (i, way[i].X, way[i].Y);
            return true;
        }
        if (w.At < way.Count && way[w.At].Z == c.State.Z)
        {
            // a little beside it, where the gap ahead is as wide as the body: back onto the line to the next point
            (WayPoint a, WayPoint b) = (way[w.At - 1], way[w.At]);
            double east = b.X - a.X, north = b.Y - a.Y, long2 = Math.Max(1, east * east + north * north), length = Math.Sqrt(long2);
            double along = Math.Clamp(((c.State.X - a.X) * east + (c.State.Y - a.Y) * north) / long2, 0, 1);
            if (Length(a.X + east * along - c.State.X, a.Y + north * along - c.State.Y) <= OffWay)
            {
                along = Math.Min(1, along + BackOn / length);
                (w.AimX, w.AimY) = (a.X + (int)(east * along), a.Y + (int)(north * along));
                return true;
            }
        }
        LoseWay(w);
        return false;
    }

    private static void LoseWay(Walk w)
    {
        (w.Way, w.Climbs) = (null, false);
        if (w.Owner is datum_move_loop_has_target_jps loop)
            loop.movement_path = null;
    }

    // Whether the body has come to a point of its way; past stairs and a fall it has to stand on that level, past a hole it flew through to be out of it.
    private static bool IsAt(Seam seam, Capsule c, in WayPoint p)
        => p.Z == c.State.Z && (p.Kind == WayKind.Walk || (p.Kind == WayKind.Flight ? c.State.Height + Math.Min((int)TallOf(c), MotionStep.StoopHeight) <= seam.View.LevelHeight : c.State.Height == 0 && c.State.VelH == 0))
            && (p.Kind >= WayKind.Drop || Length(p.X - c.State.X, p.Y - c.State.Y) < OnPoint);

    /// <summary>The creatures that walk somewhere: how each goes there, and where to, from where it is.</summary>
    internal static IEnumerable<(mob_living Mob, string How, List<WayPoint> Points)> Ways(World world)
    {
        Seam seam = Seam.Of(world);
        foreach (Capsule c in seam.Capsules.Values)
        {
            if (c.Walk is not { } w || QDELETED(c.Mob) || !c.OnGrid || !TryGoal(world, seam, c, w, out Goal goal))
                continue;
            var points = new List<WayPoint> { new(c.State.X, c.State.Y, c.State.Z) };
            if (!w.Direct && w.Way != null)
                points.AddRange(w.Way.Skip(w.At));
            points.Add(new WayPoint(goal.X, goal.Y, goal.Z));
            yield return (c.Mob, w.Kind != WalkKind.Way ? w.Kind.ToString() : w.Direct ? "straight" : w.Search != null ? "searches" : w.Failed > 0 ? "no way, so near as it can" : w.Way != null ? "way" : "waits", points);
        }
    }

    // Whether the body can go straight to a goal: past everything solid, over no ground it should not tread on.
    private static bool IsStraight(Wayfarer who, Capsule c, in WayGoal goal, out bool level)
        => WaySearch.IsStraight(who, who, c.State.X, c.State.Y, c.State.Z, c.State.Height, in goal, who.Body, out level);
}
