using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// What nobody bolted down, through the real server and the game's own prediction (docs/ai/specs/real-3d-things.md): dragged round a corner, stopped by furniture, pushed over an
/// edge. Whoever drags or pushes foresees where the thing goes, everybody else sees it move evenly, and both sides collide with it where it stands.
/// </summary>
public partial class LooseThingGameplayTests(ITestOutputHelper output)
{
    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static T Make<T>(RealHeadlessWorld w, int x, int y, int z = 1) where T : atom_movable => In(w, () => Dm.@new<T>(locate(x, y, z)));

    /// <summary>
    /// What a client foretold of a thing after each of its frames, against where the server had it after that frame; and how far it was drawn to go in each frame of the picture.
    /// </summary>
    private sealed class Foresight
    {
        private readonly RealHeadlessWorld _w;
        private readonly RealHeadlessWorld.Player _p;
        private readonly atom_movable _thing;
        private readonly Dictionary<uint, MotionState> _foretold = new();
        private readonly Dictionary<long, MotionState> _was = new();
        private (float X, float Y, float Up)? _drawn;

        private readonly List<string> _trace = new();
        private int _show;

        public int Known, Wrong;
        public double Worst; // metres
        public readonly List<double> Speeds = new(); // metres a second, a frame of the picture each

        public Foresight(RealHeadlessWorld w, RealHeadlessWorld.Player p, atom_movable thing)
        {
            (_w, _p, _thing) = (w, p, thing);
            w.AfterFrame += Look;
        }

        private void Look()
        {
            if (!_p.Session.Replica.TryGet(_thing.dm_id, out ReplicaEntity e) || !_p.Session.Poses.TryGetPose(e, out RenderPose pose))
                return;
            (float X, float Y, float Up) now = (pose.X * 2, pose.Y * 2, pose.Z * TileSpace.LevelHeight + pose.Rise);
            if (_drawn is { } last)
                Speeds.Add(Math.Sqrt(Math.Pow(now.X - last.X, 2) + Math.Pow(now.Y - last.Y, 2) + Math.Pow(now.Up - last.Up, 2)) * 60);
            _drawn = now;
        }

        /// <summary>After each tick.</summary>
        public void Note()
        {
            ReplicaWorld replica = _p.Session.Replica;
            if (!Dm.truthy(_thing.gc_destroyed))
                _was[_w.World.Tick] = LooseThing.At(_w, _thing);
            if (_was.TryGetValue(replica.Own.Tick, out MotionState there) && _foretold.TryGetValue(replica.Own.AckedSeq, out MotionState thought) && replica.TryGetTaken(_thing.dm_id, out _))
            {
                Known++;
                double off = Math.Sqrt(Math.Pow(there.X - thought.X, 2) + Math.Pow(there.Y - thought.Y, 2) + Math.Pow((there.Z - thought.Z) * 256 + there.Height - thought.Height, 2)) / 128;
                Wrong += off > 0 ? 1 : 0;
                Worst = Math.Max(Worst, off);
                MotionState own = replica.Own.Motion;
                _trace.Add($"  tick {replica.Own.Tick}: he at {own.X / 256f:F3}, {own.Y / 256f:F3}, {own.Z}; it at {there.X / 256f:F3}, {there.Y / 256f:F3}, {there.Z} up {there.Height} ({there.VelH}), foretold {thought.X / 256f:F3}, {thought.Y / 256f:F3}, {thought.Z} up {thought.Height} ({thought.VelH}){(off > 0 ? " WRONG" : "")}");
                _show = off > 0 && _show == 0 ? _trace.Count : _show;
            }
            if (replica.TryGetTaken(_thing.dm_id, out MotionState taken))
                _foretold[_p.Session.Prediction.NewestSeq] = taken;
            else
                _foretold.Clear();
        }

        public override string ToString() => $"{Known} frames foretold, {Wrong} of them wrong, by {Worst:F2} m at most; drawn at up to {(Speeds.Count == 0 ? 0 : Speeds.Max()):F1} m/s"
            + (_show == 0 ? "" : "\n" + string.Join("\n", _trace.Skip(_show - 6).Take(14)));
    }

    private static void Walk(RealHeadlessWorld w, RealHeadlessWorld.Player p, double x, double y, Action each, int most = 200)
    {
        for (int t = 0; t < most; t++)
        {
            MotionState at = p.Session.Prediction.Predicted;
            double dx = x - at.X / 256.0, dy = y - at.Y / 256.0;
            if (Math.Sqrt(dx * dx + dy * dy) < 0.15)
                break;
            p.Keys = MoveKeys.Forward;
            p.Yaw = Math.Atan2(-dx, dy);
            w.Run(1);
            each();
        }
        p.Keys = MoveKeys.None;
    }

    private static void Rest(RealHeadlessWorld w, int ticks, Action each)
    {
        for (int i = 0; i < ticks; i++)
        {
            w.Run(1);
            each();
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void A_crate_is_dragged_through_a_gap_let_go_beside_a_wall_and_stands_there_for_everybody(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, 9, 9, wall: 12);
        using (w)
        {
            RealHeadlessWorld.Player o = w.Join("Watcher");
            var crate = Make<obj_structure_closet_crate>(w, 8, 9);
            using (w.World.Enter())
                Waiting.NoSleep(w.MobOf(o).forceMove(locate(13, 14, 1)));
            w.Run(2 * latency + 20);
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            Assert.True(p.Session.Click(crate.dm_id, ClickButton.Left, ClickModifiers.Ctrl));
            w.Run(2 * latency + 10);
            Assert.Equal(crate.dm_id, p.Session.Prediction.Params.Pulling);

            Foresight own = new(w, p, crate), other = new(w, o, crate);
            void Each()
            {
                own.Note();
                other.Note();
            }
            Walk(w, p, 10, 9, Each); // east, north through the gap in the wall, and west behind it: two corners
            Walk(w, p, 10, 15, Each);
            Walk(w, p, 7, 14, Each);
            Rest(w, 2 * latency + 10, Each);
            output.WriteLine($"{latency * 50} ms: he {own}; the watcher sees it {other}");
            Assert.True(In(w, () => me.pulling == crate), "it got lost on the way");
            float apart = LooseThing.Apart(w, me, crate), rope = LooseThing.Rope(p, crate.dm_id);
            Assert.InRange(apart, rope - 0.05f, rope + 0.02f);
            BoxCollisionGameplayTests.SameOnBothSides(w, p, before);
            Assert.True(own.Known > 60, "his client did not have it");
            Assert.True(own.Wrong == 0, own.ToString());
            Assert.True(own.Speeds.Max() < 1.5 * 6.7, own.ToString()); // (he runs 6.7 m/s, and a rope is reeled in by a quarter faster)
            Assert.True(other.Speeds.Max() < 1.5 * 6.7, "the watcher: " + other);

            // let go: it stays off the middle of its tile, for him, for the watcher and for what collides with it
            p.Session.Keybinding(KeybindingCode.StopPulling);
            w.Run(60);
            MotionState left = LooseThing.At(w, crate);
            Assert.NotEqual((0, 0), (left.X - left.TileX * 256, left.Y - left.TileY * 256));
            Assert.Null(In(w, () => me.pulling));
            foreach (RealHeadlessWorld.Player viewer in new[] { p, o })
            {
                Assert.Empty(viewer.Session.Replica.Taken);
                Assert.True(viewer.Session.Replica.TryGet(crate.dm_id, out ReplicaEntity seen) && viewer.Session.Poses.TryGetPose(seen, out RenderPose pose));
                Assert.Equal((left.X, left.Y), (seen.State.PosX, seen.State.PosY));
                Assert.Equal((left.X / 256f, left.Y / 256f), (seen.State.PosX / 256f, seen.State.PosY / 256f));
                Assert.True(viewer.Session.Poses.TryGetPose(seen, out pose));
                Assert.Equal(left.X / 256f, pose.X, 2);
                Assert.Equal(left.Y / 256f, pose.Y, 2);
                Assert.Empty(BoxCollisionGameplayTests.Different(w, viewer.Session.Replica));
            }
        }
    }

    [Fact]
    public void Who_joins_right_after_a_new_box_came_into_the_world_stays_in_step()
    {
        (RealHeadlessWorld w, _, _) = BoxCollisionGameplayTests.Scene(0, 8, 8);
        using (w)
        {
            w.Join("First"); // the map that joiners get is made here; neither of the two things below changes a tile of it
            var chair = Make<obj_structure_chair_office>(w, 8, 12);
            w.Run(2);
            RealHeadlessWorld.Player late = w.Join("Late");
            var bed = Make<obj_structure_bed_medical>(w, 10, 12);
            w.Run(10);
            Assert.Equal(FeedPhase.Playing, late.Client.Phase);
            foreach (atom_movable thing in new atom_movable[] { chair, bed })
                Assert.True(late.Client.Replica.TryGet(thing.dm_id, out ReplicaEntity seen) && seen.IsLoose, $"{thing.name} is not known as a loose thing");
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void What_lies_in_an_open_crate_is_seen_in_it_all_the_way(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, 9, 9, wall: 12);
        using (w)
        {
            RealHeadlessWorld.Player o = w.Join("Watcher");
            var crate = Make<obj_structure_closet_crate>(w, 8, 9);
            var crowbar = Make<obj_item_crowbar>(w, 10, 12); // on the floor where he will come by
            obj_item[] items = In(w, () => new obj_item[] { Dm.@new<obj_item_wrench>(crate), Dm.@new<obj_item_screwdriver>(crate) });
            using (w.World.Enter())
            {
                Waiting.NoSleep(w.MobOf(o).forceMove(locate(13, 14, 1)));
                Waiting.NoSleep(crate.open(me, force: TRUE));
            }
            w.Run(2 * latency + 20);
            Assert.True(p.Session.Click(crate.dm_id, ClickButton.Left, ClickModifiers.Ctrl));
            w.Run(2 * latency + 10);

            int frames = 0, moved = 0;
            var last = new Dictionary<RealHeadlessWorld.Player, (float X, float Y)>();
            void Look()
            {
                foreach (RealHeadlessWorld.Player viewer in new[] { p, o })
                {
                    ReplicaWorld replica = viewer.Session.Replica;
                    Assert.True(replica.TryGet(crate.dm_id, out ReplicaEntity box) && viewer.Session.Poses.TryGetPose(box, out _));
                    Assert.True(viewer.Session.Poses.TryGetPose(box, out RenderPose around));
                    foreach (obj_item item in items)
                    {
                        Assert.True(replica.TryGet(item.dm_id, out ReplicaEntity seen), $"{item.name} is not seen");
                        Assert.Equal(crate.dm_id, RiderPose.LiesIn(seen, replica));
                        Assert.True(viewer.Session.Poses.TryGetPose(seen, out RenderPose pose));
                        Assert.Equal((around.X, around.Y, around.Z, around.Rise, around.OnFeet), (pose.X, pose.Y, pose.Z, pose.Rise, pose.OnFeet));
                    }
                    Assert.True(replica.TryGet(crowbar.dm_id, out ReplicaEntity left) && viewer.Session.Poses.TryGetPose(left, out RenderPose there) && (there.X, there.Y) == (10f, 12f));
                    frames++;
                    moved += last.TryGetValue(viewer, out var was) && was != (around.X, around.Y) ? 1 : 0;
                    last[viewer] = (around.X, around.Y);
                }
            }
            w.AfterFrame += Look;
            Walk(w, p, 10, 9, () => { });
            Walk(w, p, 10, 15, () => { });
            Walk(w, p, 7, 14, () => { });
            w.Run(2 * latency + 10);
            w.AfterFrame -= Look;
            output.WriteLine($"{latency * 50} ms: {frames} frames, it moved in {moved} of them");
            Assert.True(moved > 300, $"it moved in {moved} of {frames} frames");
            using (w.World.Enter())
            {
                Assert.All(items, i => Assert.True(i.dm_lies_in == crate && i.loc == crate.loc));
                Assert.Null(crowbar.dm_lies_in);
                Waiting.NoSleep(me.stop_pulling());
                Waiting.NoSleep(me.put_in_active_hand(crowbar));
                Waiting.NoSleep(me.forceMove(locate((int)crate.x, (int)crate.y - 1, 1)));
                Reach.SetHand(w.World, 3f); // (it stopped anywhere on its tile, up to three metres from him)
            }
            w.Run(2 * latency + 20);

            // the drop key with the crosshair on the crate puts the thing in his hand into it
            MotionState at = LooseThing.At(w, crate);
            (float ox, float oy, int z) = p.Session.Prediction.RenderPosition();
            double dx = (at.X / 256.0 - ox) * 2, dy = (at.Y / 256.0 - oy) * 2, dz = 0.2 - WorldScale.DefaultEyeHeight, length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            Assert.True(p.Session.PutDown(new ClickTarget(TargetKind.Entity, crate.dm_id, 0, 0, 0, 16, 16),
                PlaySession.AimOf(new PickRay((ox - 0.5) * 2, (oy - 0.5) * 2, WorldScale.DefaultEyeHeight, z, dx / length, dy / length, dz / length, 10))));
            w.Run(2 * latency + 10);
            using (w.World.Enter())
            {
                Assert.True(crowbar.dm_lies_in == crate, $"it is in {crowbar.loc}, lies in {crowbar.dm_lies_in}");
                Assert.True(Dm.truthy(Waiting.NoSleep(crate.close(me))));
            }
            w.Run(2 * latency + 10);
            Assert.All(new[] { p, o }, viewer => Assert.All(items, i => Assert.False(viewer.Session.Replica.TryGet(i.dm_id, out _)))); // shut in
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void What_one_pushes_pushes_a_loose_chair_along_and_stops_at_a_bolted_one(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, 7, 9);
        using (w)
        {
            var crate = Make<obj_structure_closet_crate>(w, 8, 9);
            var loose = Make<obj_structure_chair_office>(w, 10, 9);
            var bolted = Make<obj_structure_chair>(w, 13, 9);
            w.Run(2 * latency + 20);
            Assert.True(In(w, () => !truthy(loose.anchored) && truthy(bolted.anchored)));
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            Foresight box = new(w, p, crate), chair = new(w, p, loose);
            void Each()
            {
                box.Note();
                chair.Note();
            }
            p.Yaw = -Math.PI / 2; // east
            p.Keys = MoveKeys.Forward;
            Rest(w, 60, Each);
            p.Keys = MoveKeys.None;
            Rest(w, 2 * latency + 10, Each);
            MotionState at = LooseThing.At(w, crate), before_it = LooseThing.At(w, loose), stands = w.ServerState(p);
            output.WriteLine($"{latency * 50} ms: the crate at {at.X / 256f:F2}, the loose chair at {before_it.X / 256f:F2}, he at {stands.X / 256f:F2}; the crate: {box}; the chair: {chair}");
            Assert.True(before_it.X / 256f is > 11.5f and < 13f, "the loose chair is not against the bolted one"); // (their boxes touch)
            Assert.True(at.X < before_it.X - 60 && at.X / 256f > 11, "the crate is not against the loose chair");
            Assert.Equal(LooseThing.Contact(p, crate.dm_id, 1, 0), (at.X - stands.X) / 256f, 1);
            Assert.Equal(9f, In(w, () => me.y));
            BoxCollisionGameplayTests.SameOnBothSides(w, p, before);
            Assert.True(box.Known > 40 && box.Wrong == 0, "the crate: " + box);
            Assert.True(chair.Known > 20 && chair.Wrong == 0, "the chair: " + chair);
            Assert.Empty(BoxCollisionGameplayTests.Different(w, p.Session.Replica));
        }
    }

    private static readonly Lazy<string> Maps = new(() => LevelFlightGameplayTests.HallMap("cargo-hall", gravity: true));

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void A_crate_pushed_over_an_edge_falls_to_the_level_below_where_it_lands_for_both(int latency)
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5, TimeoutSteps = 4000, MinLatencySteps = latency, MaxLatencySteps = latency },
            new ServerConfig { Seed = 7, Console = false, StatusEveryTicks = 100000, Map = "hall", MapsFolder = Maps.Value }, strict: false);
        RealHeadlessWorld.Player p = w.Join("Alice", inputBufferTarget: latency > 0 ? 2 : 1);
        var me = (mob_living)w.MobOf(p);
        using (w.World.Enter())
        {
            for (int x = 10; x <= 15; x++)
                for (int y = 8; y <= 10; y++)
                    Waiting.NoSleep(locate(x, y, 2).ChangeTurf(typeof(turf_open_openspace), flags: CHANGETURF_NO_AREA_CHANGE));
            foreach (string trait in new[] { TRAIT_GODMODE, TRAIT_RESISTCOLD, TRAIT_RESISTLOWPRESSURE }) // (who is cold gets slower)
                ADD_TRAIT(me, trait, "test");
            foreach (int z in new[] { 1, 2 })
                foreach (turf_open open in Dm.each<turf_open>(block(locate(2, 2, z), locate(20, 20, z))))
                    open.air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture; // (no wind)
            Waiting.NoSleep(me.forceMove(locate(6, 9, 2)));
        }
        var crate = Make<obj_structure_closet_crate>(w, 7, 9, 2);
        w.Run(2 * latency + 40);
        Assert.Equal(2f, In(w, () => crate.z));
        int runtimes = w.World.RuntimeErrorCount;
        var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
        var seen = new Foresight(w, p, crate);
        p.Yaw = -Math.PI / 2; // east
        p.Keys = MoveKeys.Forward;
        for (int t = 0; t < 60 && !(p.Session.Replica.TryGetTaken(crate.dm_id, out MotionState taken) && (taken.VelH != 0 || taken.Z < 2)); t++)
            Rest(w, 1, seen.Note);
        p.Keys = MoveKeys.None;
        Rest(w, 40 + 2 * latency, seen.Note);
        MotionState landed = LooseThing.At(w, crate), stands = w.ServerState(p);
        output.WriteLine($"{latency * 50} ms: the crate lies at {landed.X / 256f:F2}, {landed.Y / 256f:F2} on level {landed.Z}, {landed.Height} high; he stands at {stands.X / 256f:F2} on level {stands.Z}; {seen}");
        Assert.Equal((1, 0, 0), (landed.Z, landed.Height, landed.VelH));
        Assert.Equal((1f, (float)landed.TileX), In(w, () => (crate.z, crate.x)));
        Assert.True(landed.X / 256f is > 9.6f and < 13f, "it did not land under the hole");
        Assert.Equal(2, stands.Z);
        Assert.Equal(before, (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps));
        Assert.Equal((stands.X, stands.Y), (p.Session.Prediction.Predicted.X, p.Session.Prediction.Predicted.Y));
        Assert.True(seen.Known > 40 && seen.Worst < 0.1, seen.ToString());
        Assert.True(seen.Speeds.Max() < 12, seen.ToString()); // (6.7 m/s ahead and, at the end, 6 m/s down)
        w.Run(60);
        Assert.True(p.Session.Replica.TryGet(crate.dm_id, out ReplicaEntity e));
        Assert.Equal((landed.X, landed.Y, 1), (e.State.PosX, e.State.PosY, e.State.Z));
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void What_stands_on_a_table_falls_to_the_floor_for_everybody_when_the_table_goes()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, _) = BoxCollisionGameplayTests.Scene(2, 9, 9);
        using (w)
        {
            var tables = new[] { Make<obj_structure_table>(w, 12, 12), Make<obj_structure_table>(w, 12, 15) };
            var oven = Make<obj_machinery_microwave>(w, 12, 12);
            var wrench = Make<obj_item_wrench>(w, 12, 15);
            using (w.World.Enter())
                Waiting.NoSleep(oven.set_anchored(FALSE));
            w.Run(20);
            (EntityState State, float Rise) Seen(atom_movable thing)
            {
                RenderPose pose = default;
                Assert.True(p.Session.Replica.TryGet(thing.dm_id, out ReplicaEntity e) && p.Session.Poses.TryGetPose(e, out pose));
                return (e.State, pose.Rise);
            }
            const int top = 96; // 0.75 m
            (EntityState stands, float rise) = Seen(oven);
            Assert.Equal((true, 12 * 256, 12 * 256, top), (stands.HasPos, stands.PosX, stands.PosY, (int)stands.Height));
            Assert.Equal(0.75f, rise, 2);
            Assert.Empty(BoxCollisionGameplayTests.Different(w, p.Session.Replica));

            using (w.World.Enter())
                foreach (obj_structure_table table in tables)
                    qdel(table);
            var ups = new List<(float Oven, float Wrench)>();
            for (int t = 0; t < 40; t++)
            {
                w.Run(1);
                ups.Add((Seen(oven).Rise, Seen(wrench).Rise));
            }
            string all = string.Join(" ", ups.Select(u => FormattableString.Invariant($"{u.Oven:F2}/{u.Wrench:F2}")));
            output.WriteLine(all);
            Assert.True(ups.Any(u => u.Oven is > 0.1f and < 0.65f) && ups.Any(u => u.Wrench is > 0.1f and < 0.65f), all); // they fall, they do not jump
            Assert.True(ups.Zip(ups.Skip(1)).All(two => two.Second.Oven <= two.First.Oven + 0.001f && two.First.Oven - two.Second.Oven < 0.3f), all);
            Assert.Equal((0f, 0f), ups[^1]);
            stands = Seen(oven).State;
            Assert.Equal((12, 12, 0), (stands.X, stands.Y, (int)stands.Height));
            Assert.Empty(BoxCollisionGameplayTests.Different(w, p.Session.Replica));
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Who_is_on_a_rolling_table_is_seen_on_it_by_everybody(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, 9, 9);
        using (w)
        {
            RealHeadlessWorld.Player rider = w.Join("Rider", inputBufferTarget: latency > 0 ? 2 : 1), watcher = w.Join("Watcher");
            mob_living them = w.MobOf(rider);
            var table = Make<obj_structure_table_rolling>(w, 8, 9);
            using (w.World.Enter())
            {
                Waiting.NoSleep(them.forceMove(locate(8, 9, 1)));
                Waiting.NoSleep(w.MobOf(watcher).forceMove(locate(7, 15, 1)));
            }
            w.Run(2 * latency + 30);
            Assert.True(p.Session.Click(table.dm_id, ClickButton.Left, ClickModifiers.Ctrl));
            w.Run(2 * latency + 10);
            Assert.Same(table, In(w, () => me.pulling));
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            long theirs = rider.Counters.Corrections + rider.Counters.Snaps;
            RealHeadlessWorld.Player[] viewers = [p, rider, watcher];
            Foresight[] seen = [.. viewers.Select(v => new Foresight(w, v, them))];
            var beside = new double[viewers.Length];
            void Look()
            {
                for (int i = 0; i < viewers.Length; i++)
                {
                    ReplicaWorld replica = viewers[i].Session.Replica;
                    Assert.True(replica.TryGet(table.dm_id, out ReplicaEntity t));
                    Assert.True(replica.TryGet(them.dm_id, out ReplicaEntity body));
                    Assert.True(viewers[i].Session.Poses.TryGetPose(t, out RenderPose under));
                    Assert.True(viewers[i].Session.Poses.TryGetPose(body, out RenderPose on));
                    beside[i] = Math.Max(beside[i], 2 * Math.Sqrt(Math.Pow(on.X - under.X, 2) + Math.Pow(on.Y - under.Y, 2)));
                    Assert.InRange(on.Rise, 0.7f, 0.8f);
                }
            }
            w.AfterFrame += Look;
            Walk(w, p, 13, 9, () => { });
            Walk(w, p, 13, 14, () => { });
            Rest(w, 2 * latency + 10, () => { });
            output.WriteLine($"{latency * 50} ms: beside the table's middle by {string.Join(", ", beside.Select(b => FormattableString.Invariant($"{b:F2}")))} m (who drags, who is on it, the watcher); {string.Join("; ", seen.Select(s => s.ToString()))}");
            Assert.True(LooseThing.At(w, table).TileY >= 12, "it did not come along");
            BoxCollisionGameplayTests.SameOnBothSides(w, p, before);
            Assert.Equal(theirs, rider.Counters.Corrections + rider.Counters.Snaps);
            Assert.All(beside, b => Assert.InRange(b, 0, 0.1));
            Assert.All(seen, s => Assert.True(s.Speeds.Max() < 1.6 * 6.7, s.ToString()));

            // off it again by their own feet, evenly
            w.AfterFrame -= Look;
            seen = [.. viewers.Select(v => new Foresight(w, v, them))];
            Walk(w, rider, 10, 13, () => { });
            Rest(w, 2 * latency + 10, () => { });
            Assert.Equal(0, w.ServerState(rider).Height);
            Assert.All(seen, s => Assert.True(s.Speeds.Max() < 1.6 * 6.7, s.ToString()));
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Who_is_dragged_sees_it_as_evenly_as_who_drags(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, 9, 9);
        using (w)
        {
            RealHeadlessWorld.Player o = w.Join("Dragged", inputBufferTarget: latency > 0 ? 2 : 1);
            mob_living them = w.MobOf(o);
            using (w.World.Enter())
                Waiting.NoSleep(them.forceMove(locate(8, 9, 1)));
            w.Run(2 * latency + 20);
            Assert.True(p.Session.Click(them.dm_id, ClickButton.Left, ClickModifiers.Ctrl));
            w.Run(2 * latency + 10);
            Assert.Same(them, In(w, () => me.pulling));
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            long theirs = o.Counters.Corrections + o.Counters.Snaps;
            Foresight dragger = new(w, p, them), dragged = new(w, o, them);
            void Each()
            {
                dragger.Note();
                dragged.Note();
            }
            Walk(w, p, 13, 9, Each);
            Walk(w, p, 13, 14, Each);
            Rest(w, 2 * latency + 10, Each);
            output.WriteLine($"{latency * 50} ms: who drags {dragger}; who is dragged {dragged}, carried {o.Counters.Carried} times");
            Assert.InRange(LooseThing.Apart(w, me, them), LooseThing.Rope(p, them.dm_id) - 0.05f, LooseThing.Rope(p, them.dm_id) + 0.02f);
            BoxCollisionGameplayTests.SameOnBothSides(w, p, before);
            Assert.True(dragger.Known > 60 && dragger.Wrong == 0, "who drags: " + dragger);
            Assert.True(dragger.Speeds.Max() < 1.5 * 6.7, "who drags: " + dragger);
            Assert.True(dragged.Speeds.Max() < 1.6 * 6.7, "who is dragged: " + dragged);
            Assert.Equal(theirs, o.Counters.Corrections + o.Counters.Snaps); // (they are carried, not corrected)
        }
    }
}
