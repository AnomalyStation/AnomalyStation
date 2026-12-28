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
/// DV2006 through the real server and a client: creatures with their own minds walk with bodies, never a whole tile at once; they come up to a player and hurt them, do
/// their work, step out of the way, are pulled and shoved, and the client draws them on a smooth way.
/// </summary>
public class CreatureBodiesGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static RealHeadlessWorld Room(TestRoomLayout layout = TestRoomLayout.Rooms)
        => new(config: new ServerConfig { Seed = 7, RoomWidth = 24, RoomHeight = 24, RoomLayout = layout, Console = false, StatusEveryTicks = 100000 });

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void Do(RealHeadlessWorld w, Action a)
    {
        using (w.World.Enter())
            a();
    }

    private static MotionState StateOf(RealHeadlessWorld w, mob_living mob)
    {
        Assert.True(LocomotionSeam.TryGetState(w.World, mob.dm_id, out MotionState s, out _), "it has no body");
        return s;
    }

    private static double Metres(RealHeadlessWorld w, mob_living a, mob_living b)
    {
        MotionState p = StateOf(w, a), q = StateOf(w, b);
        return Math.Sqrt(Math.Pow(p.X - q.X, 2) + Math.Pow(p.Y - q.Y, 2)) / 128;
    }

    private static turf Clear(RealHeadlessWorld w, int x, int y) => In(w, () => Enumerable.Range(0, 6)
        .SelectMany(r => Enumerable.Range(-r, 2 * r + 1).SelectMany(dx => Enumerable.Range(-r, 2 * r + 1).Select(dy => locate(x + dx, y + dy, 1) as turf)))
        .First(t => t is turf_open and not turf_open_space && !Dm.truthy(t.density) && !Dm.each<atom_movable>(t).Any(a => Dm.truthy(a.density))));

    // One tick at a time until the condition holds. On the way: the creature is never slid over by tg, and its body goes no faster than it may.
    private void Watch(RealHeadlessWorld w, mob_living mob, int ticks, mob_living other, Func<bool> until, float metresATick = 0.45f)
    {
        MotionState was = StateOf(w, mob);
        for (int i = 0; i < ticks && !until(); i++)
        {
            w.Run(1);
            if (In(w, () => QDELETED(mob)) || until())
                break;
            MotionState now = StateOf(w, mob);
            Assert.False(now.Slide.Active, $"tg moved {mob.type} a whole tile from {was.TileX},{was.TileY} to {now.TileX},{now.TileY}");
            double made = Math.Sqrt(Math.Pow(now.X - was.X, 2) + Math.Pow(now.Y - was.Y, 2)) / 128;
            Assert.True(made <= metresATick, $"{mob.type} made {made:0.00} m in a tick");
            was = now;
        }
        MotionState to = StateOf(w, other);
        Assert.True(until(), $"{mob.type} stands at {was.X / 256.0:0.00}, {was.Y / 256.0:0.00}, she at {to.X / 256.0:0.00}, {to.Y / 256.0:0.00}: "
            + In(w, () => mob.ai_controller is datum_ai_controller mind ? $"{mind.ai_status}, goes to {mind.blackboard[BB_CURRENT_MOVEMENT_TARGET]} as near as {mind.blackboard[BB_CURRENT_MIN_MOVE_DISTANCE]}" : "no mind"));
    }

    [Theory]
    [InlineData("/mob/living/basic/carp")]
    [InlineData("/mob/living/basic/mining/goliath")]
    [InlineData("/mob/living/basic/bear")]
    [InlineData("/mob/living/basic/spider/giant/hunter")]
    [InlineData("/mob/living/basic/trooper/syndicate/melee")]
    [InlineData("/mob/living/simple_animal/hostile/ooze/gelatinous")] // tg's older kind of mind
    public void A_hostile_creature_walks_up_to_a_player_and_hurts_them(string path)
    {
        using var w = Room();
        RealHeadlessWorld.Player p = w.Join("Alice");
        var alice = (mob_living_carbon_human)w.MobOf(p);
        turf there = Clear(w, 17, 17), here = Clear(w, 12, 13);
        mob_living beast = null;
        Do(w, () =>
        {
            Waiting.NoSleep(alice.forceMove(there));
            beast = (mob_living)Dm.@new(Dm.text2path(path) as Type, here);
            if (beast is mob_living_basic_carp)
                ((datum_ai_controller)beast.ai_controller).clear_blackboard_key(BB_CARP_RIFT); // (which it would come through)
        });
        w.Run(2);
        bool hurt = false;
        Watch(w, beast, 60 * Second, alice, () => (hurt |= In(w, () => Dm.num(alice.get_brute_loss()) + Dm.num(alice.get_fire_loss()) + Dm.num(alice.get_tox_loss()) > 0)) && Metres(w, beast, alice) < 3.3);
        output.WriteLine($"{path} came as near as {Metres(w, beast, alice):0.00} m");
    }

    // DV2015: with its own mind, on tg's debug map: she runs up the stairs at (23, 16, 7), and it does not stop at their foot.
    [Fact]
    public void A_hostile_creature_comes_after_a_player_up_the_stairs()
    {
        var config = new ServerConfig { Seed = 7, Console = false, StatusEveryTicks = 100000, Map = "multiz_debug", MapsFolder = MultizDebugBreachTests.RepoMaps() };
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5, TimeoutSteps = 400 }, config, strict: false);
        RealHeadlessWorld.Player p = w.Join("Alice");
        var alice = (mob_living_carbon_human)w.MobOf(p);
        mob_living_basic_bear bear = null;
        Do(w, () =>
        {
            foreach (mob_living animal in Dm.each<mob_living>().Where(m => m != alice).ToList())
                qdel(animal); // (the map's own: it would go for the nearest it sees)
            Waiting.NoSleep(alice.forceMove(locate(23, 14, 7)));
            bear = Dm.@new<mob_living_basic_bear>(locate(20, 14, 7));
        });
        w.Run(4);
        Watch(w, bear, 20 * Second, alice, () => In(w, () => ReferenceEquals(((datum_ai_controller)bear.ai_controller).blackboard[BB_CURRENT_TARGET], alice)));
        p.Yaw = 0; // north, up the flight and on
        p.Keys = MoveKeys.Forward;
        for (int i = 0; i < 10 * Second && !(StateOf(w, alice).Z == 8 && StateOf(w, alice).TileY >= 18); i++)
            w.Run(1);
        p.Keys = MoveKeys.None;
        Assert.Equal(8, StateOf(w, alice).Z);
        float hurt = In(w, () => Dm.num(alice.get_brute_loss()));
        Watch(w, bear, 30 * Second, alice, () => StateOf(w, bear).Z == 8 && In(w, () => Dm.num(alice.get_brute_loss())) > hurt);
        output.WriteLine($"it bit her on level 8 at {StateOf(w, bear).X / 256.0:0.00}, {StateOf(w, bear).Y / 256.0:0.00}");
    }

    [Fact]
    public void The_client_draws_a_creature_on_one_smooth_way()
    {
        using var w = Room(TestRoomLayout.Classic);
        RealHeadlessWorld.Player p = w.Join("Alice");
        mob_living alice = w.MobOf(p);
        mob_living_basic_cow near = null, far = null;
        Do(w, () => Waiting.NoSleep(alice.forceMove(Clear(w, 6, 6))));
        Do(w, () =>
        {
            near = Dm.@new<mob_living_basic_cow>(Clear(w, 8, 5));
            far = Dm.@new<mob_living_basic_cow>(Clear(w, 17, 23));
            foreach (mob_living_basic_cow cow in new[] { near, far })
                Waiting.Detach(((datum_ai_controller)cow.ai_controller).set_ai_status(AI_STATUS_OFF));
        });
        w.Run(Second);
        Do(w, () =>
        {
            GLOB.move_manager.move_to(near, locate(8, 11, 1), 0, 4f);
            GLOB.move_manager.move_to(far, locate(24, 23, 1), 0, 4f);
        });
        ReplicaWorld replica = p.Session.Replica;
        foreach ((mob_living_basic_cow cow, int stride) in new[] { (near, 1), (far, 2) })
        {
            Assert.True(replica.TryGet(cow.dm_id, out ReplicaEntity seen), $"the client does not have the cow at {StateOf(w, cow).TileX}, {StateOf(w, cow).TileY}");
            Assert.True(seen.State.HasPos);
        }
        var ticks = new Dictionary<long, List<(long Tick, int X, int Y)>> { [near.dm_id] = new(), [far.dm_id] = new() };
        for (int i = 0; i < 2 * Second; i++)
        {
            w.Run(1);
            foreach ((long id, var list) in ticks)
            {
                replica.TryGet(id, out ReplicaEntity e);
                EntitySample s = e.Sample(0);
                if (list.Count == 0 || list[^1].Tick != s.Tick)
                    list.Add((s.Tick, s.PosX, s.PosY));
            }
        }
        foreach ((long id, int stride) in new[] { (near.dm_id, 1), (far.dm_id, 2) })
        {
            var list = ticks[id].Skip(3).Take(12).ToList();
            output.WriteLine(string.Join(" ", list.Select(s => $"{s.Tick}:{s.X / 256.0:0.00},{s.Y / 256.0:0.00}")));
            Assert.All(list.Zip(list.Skip(1)), pair =>
            {
                Assert.Equal(stride, pair.Second.Tick - pair.First.Tick);
                double metres = Math.Sqrt(Math.Pow(pair.Second.X - pair.First.X, 2) + Math.Pow(pair.Second.Y - pair.First.Y, 2)) / 128;
                Assert.InRange(metres, 0.05, 0.15 * stride);
            });
        }
    }

    [Fact]
    public void A_cleanbot_drives_to_the_dirt_and_a_monkey_that_was_hit_comes_after_the_one_who_hit_it()
    {
        using var w = Room();
        RealHeadlessWorld.Player p = w.Join("Alice");
        var alice = (mob_living_carbon_human)w.MobOf(p);
        obj_effect_decal_cleanable_dirt dirt = null;
        mob_living_basic_bot_cleanbot bot = null;
        Do(w, () =>
        {
            Waiting.NoSleep(alice.forceMove(Clear(w, 12, 13)));
            dirt = Dm.@new<obj_effect_decal_cleanable_dirt>(Clear(w, 17, 16));
            bot = Dm.@new<mob_living_basic_bot_cleanbot>(Clear(w, 13, 17));
        });
        Watch(w, bot, 60 * Second, alice, () => In(w, () => QDELETED(dirt)));

        mob_living_carbon_human_species_monkey monkey = null;
        Do(w, () => monkey = Dm.@new<mob_living_carbon_human_species_monkey>(Clear(w, 13, 13)));
        w.Run(Second);
        Do(w, () => alice.combat_mode = TRUE);
        for (int i = 0; i < 20 && In(w, () => Dm.num(monkey.get_brute_loss())) == 0; i++)
        {
            Do(w, () =>
            {
                alice.next_move = 0;
                Waiting.Detach(alice.ClickOn(monkey));
            });
            w.Run(4);
        }
        Assert.True(In(w, () => Dm.num(monkey.get_brute_loss())) > 0, "she never hit it");
        Do(w, () => Waiting.NoSleep(alice.forceMove(Clear(w, 19, 19))));
        w.Run(2);
        Watch(w, monkey, 60 * Second, alice, () => In(w, () => Dm.num(alice.get_brute_loss()) > 0 || Dm.eq(alice.body_position, LYING_DOWN))); // (it bites, or shoves her over)
    }

    [Fact]
    public void Ian_steps_out_of_a_players_way_and_comes_along_when_he_is_pulled()
    {
        using var w = Room();
        RealHeadlessWorld.Player p = w.Join("Alice");
        var alice = (mob_living_carbon_human)w.MobOf(p);
        mob_living_basic_pet_dog_corgi ian = null;
        Do(w, () =>
        {
            Waiting.NoSleep(alice.forceMove(locate(5, 12, 1)));
            ian = Dm.@new<mob_living_basic_pet_dog_corgi>(locate(7, 12, 1));
            Waiting.Detach(((datum_ai_controller)ian.ai_controller).set_ai_status(AI_STATUS_OFF)); // he stands there and minds nothing
        });
        w.Run(Second);
        p.Yaw = -Math.PI / 2; // east
        p.Keys = MoveKeys.Forward;
        int took = 0;
        while (StateOf(w, alice).TileX < 11 && took < 6 * Second)
        {
            w.Run(1);
            took++;
        }
        p.Keys = MoveKeys.None;
        w.Run(Second);
        output.WriteLine($"six tiles past him took {took} ticks; he stands at {StateOf(w, ian).X / 256.0:0.00}, {StateOf(w, ian).Y / 256.0:0.00}; {p.Counters}");
        Assert.True(StateOf(w, alice).TileX >= 11, $"he kept her at {StateOf(w, alice).X / 256.0:0.00}");
        Assert.InRange(took, 0, 5 * Second);

        Do(w, () =>
        {
            Waiting.NoSleep(ian.forceMove(get_step(alice, WEST)));
            Waiting.NoSleep(alice.start_pulling(ian));
        });
        w.Run(4);
        Assert.Same(ian, In(w, () => alice.pulling));
        p.Yaw = 0; // north
        p.Keys = MoveKeys.Forward;
        w.Run(5 * Second);
        p.Keys = MoveKeys.None;
        w.Run(Second);
        Assert.Same(ian, In(w, () => alice.pulling));
        Assert.True(StateOf(w, alice).TileY >= 16, $"she got to {StateOf(w, alice).Y / 256.0:0.00}");
        Assert.InRange(Metres(w, alice, ian), 0.5, 3.2);
    }
}
