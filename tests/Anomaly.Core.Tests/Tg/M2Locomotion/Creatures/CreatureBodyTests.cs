using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.M2Locomotion.Creatures;

/// <summary>DV2006: a creature walks with a body of its own, as wide as it looks, along the way tg's move loops give it, and never a whole tile at once.</summary>
public class CreatureBodyTests
{
    internal static AudioRoom Room(int width = 24, int height = 16, Action extras = null)
    {
        var r = new AudioRoom(width, height);
        r.In(() =>
        {
            LocomotionSeam.Install(r.World);
            extras?.Invoke();
        });
        return r;
    }

    internal static T Make<T>(AudioRoom r, int x, int y, int z = 1) where T : mob_living, new()
        => r.In(() =>
        {
            var made = Dm.@new<T>(locate(x, y, z));
            if (made.ai_controller is datum_ai_controller mind)
                Waiting.Detach(mind.set_ai_status(AI_STATUS_OFF)); // the test tells it where to go
            return made;
        });

    internal static MotionState StateOf(AudioRoom r, mob_living mob)
    {
        Assert.True(LocomotionSeam.TryGetState(r.World, mob.dm_id, out MotionState s, out _), "it has no body");
        return s;
    }

    internal static double Apart(AudioRoom r, mob_living a, mob_living b) => Math.Sqrt(Sq(StateOf(r, a).X - StateOf(r, b).X) + Sq(StateOf(r, a).Y - StateOf(r, b).Y)) / 128.0;

    internal static double Sq(double v) => v * v;

    // Steps the world until the condition holds; the creature must go on without a jump: no more than its speed in a tick, never slid over by tg.
    internal static List<MotionState> Walk(AudioRoom r, mob_living mob, int ticks, Func<bool> until, double mostTilesATick)
    {
        var way = new List<MotionState> { StateOf(r, mob) };
        for (int i = 0; i < ticks && !until(); i++)
        {
            r.Step();
            MotionState now = StateOf(r, mob), was = way[^1];
            Assert.False(now.Slide.Active, $"tg moved {mob.type} a whole tile, from {was.TileX},{was.TileY} to {now.TileX},{now.TileY}");
            double made = Math.Sqrt(Sq(now.X - was.X) + Sq(now.Y - was.Y)) / 256;
            Assert.True(made <= mostTilesATick + 0.02, $"{mob.type} made {made:0.00} tiles in a tick");
            (int x, int y, int z) = LocomotionSeam.Seam.Of(r.World).Capsules[mob.dm_id].Tile; // (the one beside its middle while it leans over a thing's tile)
            Assert.True(ReferenceEquals(mob.loc, r.In(() => locate(x, y, z))) && Math.Abs(x - now.TileX) <= 1 && Math.Abs(y - now.TileY) <= 1 && z == now.Z,
                $"tg has it on {mob.x},{mob.y},{mob.z}, its middle is over {now.X / 256.0:0.00}, {now.Y / 256.0:0.00}, {now.Z}");
            way.Add(now);
        }
        Assert.True(until(), $"{mob.type} did not get there: it stands at {way[^1].X / 256.0:0.00}, {way[^1].Y / 256.0:0.00}");
        return way;
    }

    internal static bool There(AudioRoom r, mob_living mob) => r.In(() => LocomotionSeam.IsThere(mob));

    [Fact]
    public void EveryLivingThingHasABodyAsWideAsItLooks()
    {
        mob_living_basic_cow early = null;
        var r = new AudioRoom(24, 16);
        r.In(() => early = Dm.@new<mob_living_basic_cow>(locate(3, 3, 1)));
        r.In(() => LocomotionSeam.Install(r.World));
        r.Step(); // the ones made before the phase was added get theirs in its first run
        Assert.Equal((3, 3), (StateOf(r, early).TileX, StateOf(r, early).TileY));

        var mouse = Make<mob_living_basic_mouse>(r, 5, 5);
        var goliath = Make<mob_living_basic_mining_goliath>(r, 9, 9);
        mob_living_carbon_human man = r.Dummy(12, 5);
        r.In(() =>
        {
            Assert.Equal(LocomotionSeam.Narrowest, LocomotionSeam.WidthOf(r.World, mouse));
            Assert.InRange(LocomotionSeam.WidthOf(r.World, goliath) * 2, 0.45f, 0.75f); // metres
            Assert.Equal(0f, LocomotionSeam.BodyRadius(r.World, mouse.dm_id)); // tg's mice are not dense: nobody stumbles over them
            Assert.Equal(MotionMath.DefaultRadius, LocomotionSeam.BodyRadius(r.World, man.dm_id));
            var near = new List<CapsuleObstacle>();
            LocomotionSeam.CollisionView(r.World).GatherCapsules(9 * 256, 9 * 256, 1, 2560, man.dm_id, near);
            Assert.Equal(new[] { early.dm_id, goliath.dm_id }, near.Select(o => o.Id).ToArray());
            near.Clear();
            LocomotionSeam.CollisionView(r.World).GatherCapsules(9 * 256, 9 * 256, 1, 2560, mouse.dm_id, near);
            Assert.Empty(near); // and she runs between their legs
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void EveryBodyIsAsHighAsItsPicture()
    {
        AudioRoom r = Room();
        mob_living_carbon_human man = r.Dummy(12, 5), monkey = Make<mob_living_carbon_human_species_monkey>(r, 14, 5);
        var tall = new Dictionary<string, double>();
        double Metres(mob_living who)
        {
            r.Step(11); // (one that stands still is looked at twice a second)
            return r.In(() => LocomotionSeam.BodyTall(r.World, who.dm_id)) / 128.0;
        }
        void Measure<T>(int x, int y) where T : mob_living, new() => tall[typeof(T).Name.Replace("mob_living_", "")] = Metres(Make<T>(r, x, y));
        Measure<mob_living_basic_mouse>(3, 3);
        Measure<mob_living_basic_pet_dog_corgi>(5, 3);
        Measure<mob_living_basic_cow>(7, 3);
        Measure<mob_living_basic_carp>(9, 3);
        Measure<mob_living_basic_mining_goliath>(11, 3);
        Measure<mob_living_carbon_alien_adult_royal_queen>(14, 9);
        Measure<mob_living_silicon_robot>(17, 3);
        string all = string.Join(", ", tall.Select(t => $"{t.Key} {t.Value:0.00}"));
        Assert.Equal((MotionStep.BodyHeight / 128.0, 1.1), (Metres(man), Math.Round(Metres(monkey), 1)));
        // rows of 5 cm: a mouse with its tail up 11, a corgi 24, a carp (a picture that a greyscale config makes) 22 and it hovers half a metre up
        Assert.Equal("basic_mouse 0.55, basic_pet_dog_corgi 1.20, basic_cow 1.25, basic_carp 1.60, basic_mining_goliath 1.55, carbon_alien_adult_royal_queen 3.00, silicon_robot 1.30", all);

        // a person's height changes with their looks
        foreach ((float height, int rows) in new[] { ((float)HUMAN_HEIGHT_DWARF, 25), ((float)HUMAN_HEIGHT_SHORTEST, 28), ((float)HUMAN_HEIGHT_TALLEST, 32), ((float)HUMAN_HEIGHT_MEDIUM, 30) })
        {
            r.In(() => man.mob_height = height);
            Assert.Equal(rows * 0.05, Metres(man), 0.01);
        }
        r.In(() => Waiting.NoSleep(man.update_transform(1.5f)));
        Assert.Equal(2.25, Metres(man), 0.01);
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(3f)]
    public void AWalkToSomebodyIsOneSmoothWayAndEndsBesideThem(float near)
    {
        AudioRoom r = Room();
        var cow = Make<mob_living_basic_cow>(r, 4, 4);
        mob_living_carbon_human man = r.Dummy(14, 9);
        r.In(() => GLOB.move_manager.move_to(cow, man, near, 4f));
        List<MotionState> way = Walk(r, cow, 400, () => There(r, cow), 0.5 / 4);
        double metres = near >= 2 ? near * 2 : r.In(() => LocomotionSeam.WidthOf(r.World, cow) * 2 + 0.35 + 0.3);
        Assert.InRange(Apart(r, cow, man), metres - 0.15, metres + 0.1);
        // it went straight there, not along the tiles: every point lies near the line between the first and the last
        (double ax, double ay, double bx, double by) = (way[0].X, way[0].Y, way[^1].X, way[^1].Y);
        double length = Math.Sqrt(Sq(bx - ax) + Sq(by - ay));
        Assert.All(way, p => Assert.InRange(Math.Abs((bx - ax) * (p.Y - ay) - (by - ay) * (p.X - ax)) / length, 0, 40)); // 0.3 m
        r.Step(40);
        Assert.Equal((way[^1].X, way[^1].Y), (StateOf(r, cow).X, StateOf(r, cow).Y)); // and stands still there
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AWalkGoesRoundAWallThroughItsGapAndTouchesNoWall()
    {
        AudioRoom r = Room();
        r.In(() =>
        {
            for (int y = 1; y <= 16; y++)
                if (y != 12)
                    Waiting.NoSleep(((turf)locate(10, y, 1)).ChangeTurf(typeof(turf_closed_wall)));
        });
        var goliath = Make<mob_living_basic_mining_goliath>(r, 5, 4);
        mob_living_carbon_human man = r.Dummy(15, 4);
        r.In(() => GLOB.move_manager.move_to(goliath, man, 1f, 4f));
        List<MotionState> way = Walk(r, goliath, 1200, () => There(r, goliath), 0.5 / 4);
        long radius = r.In(() => MotionMath.Quantize(LocomotionSeam.WidthOf(r.World, goliath)));
        Assert.All(way, p =>
        {
            long dx = p.X - Math.Clamp(p.X, 10 * 256 - 128, 10 * 256 + 128); // the wall's two parts end at the gap's sides
            long dy = p.Y < 12 * 256 ? Math.Max(0, p.Y - (12 * 256 - 128)) : Math.Max(0, 12 * 256 + 128 - p.Y);
            Assert.True(dx * dx + dy * dy >= radius * radius, $"in the wall at {p.X / 256.0:0.00}, {p.Y / 256.0:0.00}");
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AMouseRunsUnderATableThatAGoatWalksRound()
    {
        AudioRoom r = Room();
        r.In(() =>
        {
            for (int y = 1; y <= 9; y++)
                Dm.@new<obj_structure_table>(locate(10, y, 1));
        });
        var mouse = Make<mob_living_basic_mouse>(r, 7, 4);
        var goat = Make<mob_living_basic_goat>(r, 7, 5);
        mob_living_carbon_human man = r.Dummy(13, 4);
        r.In(() => GLOB.move_manager.move_to(mouse, man, 1f, 2f));
        List<MotionState> under = Walk(r, mouse, 200, () => There(r, mouse), 0.5 / 2);
        Assert.Contains(under, p => p.TileX == 10 && p.TileY <= 5);
        r.In(() => GLOB.move_manager.move_to(goat, man, 1f, 2f));
        List<MotionState> round = Walk(r, goat, 600, () => There(r, goat), 0.5 / 2);
        Assert.DoesNotContain(round, p => p.TileX == 10 && p.TileY <= 9);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AWalkerKeepsOffLavaAndNeverStepsInto()
    {
        AudioRoom r = Room();
        r.In(() =>
        {
            for (int y = 1; y <= 13; y++)
                Waiting.NoSleep(((turf)locate(10, y, 1)).ChangeTurf(typeof(turf_open_lava)));
        });
        var cow = Make<mob_living_basic_cow>(r, 6, 4);
        mob_living_carbon_human man = r.Dummy(14, 4);
        r.In(() => GLOB.move_manager.move_to(cow, man, 1f, 3f));
        List<MotionState> way = new();
        for (int i = 0; i < 700; i++)
        {
            r.Step();
            way.Add(StateOf(r, cow));
        }
        Assert.DoesNotContain(way, p => p.TileX == 10 && p.TileY <= 13);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AChargeRunsStraightAtTgsSpeedAndHitsWhatItMeets()
    {
        AudioRoom r = Room();
        var goliath = Make<mob_living_basic_mining_goliath>(r, 4, 8);
        mob_living_carbon_human man = r.Dummy(12, 8);
        int bumps = 0;
        var ear = r.In(() => Dm.@new<datum_test_creature_bumps>());
        r.In(() => ear.RegisterSignal(goliath, COMSIG_MOVABLE_BUMP, nameof(datum_test_creature_bumps.on_bump)));
        r.In(() => GLOB.move_manager.home_onto(goliath, man, 1f, 16f));
        for (int i = 0; i < 60 && bumps == 0; i++)
        {
            MotionState was = StateOf(r, goliath);
            r.Step();
            Assert.True((StateOf(r, goliath).X - was.X) / 256.0 <= 0.52);
            bumps = r.In(() => ear.bumps);
        }
        Assert.True(bumps > 0, $"it stands at {StateOf(r, goliath).X / 256.0:0.00}");
        Assert.InRange(Apart(r, goliath, man), 0, r.In(() => LocomotionSeam.WidthOf(r.World, goliath) * 2 + 0.35 + 0.1));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AFriendlyCreatureLetsAPlayerPassAndADroneInCombatDoesNot()
    {
        AudioRoom r = Room(24, 3); // a corridor with one row to walk in
        mob_living_carbon_human alice = r.Join(4, 2, "Alice");
        var cow = Make<mob_living_basic_cow>(r, 7, 2);
        for (int i = 0; i < 160 && StateOf(r, alice).TileX < 11; i++)
        {
            r.In(() => LocomotionSeam.SetFrame(alice, new MotionInput((uint)i + 1, 127, 0, 16384, MotionInputFlags.None)));
            r.Step();
        }
        Assert.True(StateOf(r, alice).TileX >= 11, $"she stands at {StateOf(r, alice).X / 256.0:0.00}, the cow at {StateOf(r, cow).X / 256.0:0.00}, {StateOf(r, cow).Y / 256.0:0.00}");

        var angry = Make<mob_living_basic_cow>(r, 14, 2);
        r.In(() => angry.combat_mode = TRUE);
        for (int i = 0; i < 160; i++)
        {
            r.In(() => LocomotionSeam.SetFrame(alice, new MotionInput((uint)i + 1000, 127, 0, 16384, MotionInputFlags.None)));
            r.Step();
        }
        Assert.True(StateOf(r, alice).X < StateOf(r, angry).X, "she went through it");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ACreatureThatStandsStillIsNotMovedAndOneThatWandersStepsOffTheMiddles()
    {
        AudioRoom r = Room();
        var cow = Make<mob_living_basic_cow>(r, 6, 6);
        r.Step(30);
        MotionState stood = StateOf(r, cow);
        Assert.Equal((6 * 256, 6 * 256), (stood.X, stood.Y));
        r.In(() => Waiting.NoSleep(LocomotionSeam.WalkStep(cow, (turf)locate(7, 6, 1), EAST)));
        List<MotionState> way = Walk(r, cow, 200, () => StateOf(r, cow) is { TileX: 7, VelX: 0, VelY: 0 }, 0.5);
        Assert.NotEqual((7 * 256, 6 * 256), (way[^1].X, way[^1].Y));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AWanderersStepIsFinishedBeforeItsNextButASidestepAndAnOrderToGoSomewhereDoNotWait()
    {
        AudioRoom r = Room();
        var cow = Make<mob_living_basic_cow>(r, 6, 6);
        mob_living_carbon_human man = r.Dummy(2, 6);
        r.Step(30);
        int At() => StateOf(r, cow).X;
        void Step(int x, bool firm = false) => r.In(() => Waiting.NoSleep(LocomotionSeam.WalkStep(cow, (turf)locate(x, 6, 1), firm: firm)));
        int QuarterOfAStepEast()
        {
            int from = At();
            Step(StateOf(r, cow).TileX + 1);
            Walk(r, cow, 20, () => At() >= from + 64, 0.5);
            return At();
        }
        List<MotionState> UntilItStands()
        {
            int was = 0;
            return Walk(r, cow, 200, () => was == (was = At()), 0.5);
        }

        QuarterOfAStepEast();
        Step(5); // it wanders on, the other way
        List<MotionState> way = UntilItStands();
        Assert.All(way.Zip(way.Skip(1)), p => Assert.True(p.Second.X >= p.First.X, "it turned round on its way"));
        Assert.Equal(7, way[^1].TileX);

        int turned = QuarterOfAStepEast();
        Step(6, firm: true);
        Walk(r, cow, 2, () => At() < turned, 0.5);
        UntilItStands();

        turned = QuarterOfAStepEast();
        r.In(() => GLOB.move_manager.move_to(cow, man, 1f, 4f, flags: MOVEMENT_LOOP_START_INSTANT));
        Walk(r, cow, 4, () => At() < turned, 0.5);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ACreatureTurnsToTheExactPlaceOfWhatItLooksAt()
    {
        AudioRoom r = Room();
        var cow = Make<mob_living_basic_cow>(r, 6, 6);
        mob_living_carbon_human man = r.Dummy(9, 12);
        r.In(() => cow.face_atom(man));
        r.Step(20);
        double degrees = StateOf(r, cow).Yaw * 360.0 / 65536;
        Assert.InRange(degrees, Math.Atan2(3, 6) * 180 / Math.PI - 1, Math.Atan2(3, 6) * 180 / Math.PI + 1);
        r.AssertNoRuntimes();
    }
}

/// <summary>Counts what a creature bumps into.</summary>
[DmPath("/datum/test_creature_bumps")]
public class datum_test_creature_bumps : datum
{
    public int bumps;

    public override DmTask New(params object[] __extra) => DmTask.CompletedTask;

    public virtual void on_bump(atom source = null, atom bumped = null) => bumps++;
}
