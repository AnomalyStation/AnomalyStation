using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Replication;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

public class SpaceDriftControlTests(ITestOutputHelper output)
{
    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter()) return f();
    }

    private static (RealHeadlessWorld W, RealHeadlessWorld.Player P, mob_living Me) Prepare(int latency, bool jetpack, bool platform = false, bool adverse = false)
    {
        var w = new RealHeadlessWorld(new LoopbackOptions
        {
            Seed = 194, TimeoutSteps = 800, MinLatencySteps = latency, MaxLatencySteps = latency + (adverse ? 2 : 0),
            LossRate = adverse ? 0.05 : 0,
        }, strict: false);
        var p = w.Join("Bob", inputBufferTarget: latency > 0 ? 2 : 1);
        var me = w.MobOf(p);
        using (w.World.Enter())
        {
            ADD_TRAIT(me, TRAIT_GODMODE, "test");
            Decompression.Of(w.World).Set(AirFeel.Default with { Seconds = 0 }); // (rooms with air stand open to space here: no rush, only the body's own ways)
            for (int x = 2; x <= 22; x++)
                for (int y = 2; y <= 22; y++)
                    if (platform && x >= 15 && x <= 18)
                    {
                        var floor = (turf_open)Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_indestructible), flags: CHANGETURF_NO_AREA_CHANGE));
                        floor.force_no_gravity = TRUE;
                        floor.air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture;
                    }
                    else
                        Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_space)));
            Waiting.NoSleep(me.forceMove(locate(10, 10, 1)));
            if (jetpack)
            {
                if (me is mob_living_carbon_human human && human.back != null)
                    Waiting.NoSleep(human.dropItemToGround(human.back));
                var pack = Dm.@new<obj_item_tank_jetpack_carbondioxide>(me.loc);
                Assert.True(Dm.truthy(Waiting.NoSleep(me.equip_to_slot_or_del(pack, ITEM_SLOT_BACK))));
                Assert.True(Dm.truthy(Waiting.NoSleep(pack.turn_on(me))));
            }
        }
        w.Run(20);
        return (w, p, me);
    }

    private void Report(RealHeadlessWorld w, RealHeadlessWorld.Player p, PredictionCounters before)
    {
        var now = p.Counters;
        output.WriteLine($"corrections {now.Corrections - before.Corrections}, mismatches {now.Mismatches - before.Mismatches}, snaps {now.Snaps - before.Snaps}");
        Assert.Equal(before.Snaps, now.Snaps);
        Assert.Equal(FeedPhase.Playing, p.Client.Phase);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(4, false)]
    [InlineData(2, true)]
    // tg (the owner, 2026-11-18, retiring DV178): a floor without gravity is no handhold, so a lit unstabilized jetpack
    // (TRAIT_NOGRAV_ALWAYS_DRIFT) drifts over a weightless platform, and the client predicts it without a snap.
    public void AnUnstabilizedJetpackDriftsOverAWeightlessPlatform(int latency, bool adverse)
    {
        var (w, p, me) = Prepare(latency, true, platform: true, adverse: adverse);
        using (w)
        {
            p.Keys = MoveKeys.Right;
            w.Run(11);
            p.Keys = MoveKeys.None;
            var before = p.Counters;
            w.Run(100);
            Assert.True(w.ServerState(p).TileX > 18);
            Report(w, p, before);
        }
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(4, false)]
    [InlineData(2, true)]
    public void AOneTickJetpackTapAddsALittleToTheInertiaWithoutCrossingATile(int latency, bool adverse)
    {
        var (w, p, me) = Prepare(latency, true, adverse: adverse);
        using (w)
        {
            In(w, () => Waiting.NoSleep(me.newtonian_move(90)));
            w.Run(10);
            var before = p.Counters;
            p.Keys = MoveKeys.Forward;
            w.Run(1);
            p.Keys = MoveKeys.None;
            w.Run(2 * latency + 8);
            MotionParams Told()
            {
                Assert.True(LocomotionSeam.TryGetState(w.World, me.dm_id, out _, out MotionParams parameters));
                return parameters;
            }
            MotionParams told = Told();
            Assert.Equal(410, told.DriftX); // (one newton, as before the tap)
            Assert.InRange(told.DriftY, 1, 39); // (a tick's thrust; a tap may lie in two frames, each rounded)
            var settled = p.Counters;
            w.Run(20);
            Assert.Equal(told, Told());
            Assert.Equal(settled.Mismatches, p.Counters.Mismatches);
            Report(w, p, before);
        }
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(4, false)]
    [InlineData(2, true)]
    public void RefusedSteeringDuringPassiveDriftDoesNotJerkOrMispredict(int latency, bool adverse)
    {
        var (w, p, me) = Prepare(latency, false, adverse: adverse);
        using (w)
        {
            In(w, () => Waiting.NoSleep(me.newtonian_move(90)));
            w.Run(2 * latency + 12);
            var before = p.Counters;
            var start = w.ServerState(p);
            float lastDrawnX = p.Session.Prediction.RenderPosition().X;
            for (int i = 0; i < 40; i++)
            {
                p.Keys = i % 2 == 0 ? MoveKeys.Forward : MoveKeys.None;
                w.Run(1);
                var drawn = p.Session.Prediction.RenderPosition();
                Assert.InRange(drawn.X - lastDrawnX, 0.05f, 0.16f);
                Assert.Equal(MotionMath.ToTiles(start.Y), drawn.Y);
                lastDrawnX = drawn.X;
            }
            Assert.Equal(start.Y, w.ServerState(p).Y);
            Assert.Equal(before.Mismatches, p.Counters.Mismatches);
            Assert.Equal(before.Corrections, p.Counters.Corrections);
            Report(w, p, before);
        }
    }

    // The owner's play test (2026-11-18): a drift halted beside a wall stopped a whole tile (2 m) short of it, where the capsule crossed
    // into the tile, and the client mispredicted the stop. It goes on until it all but touches the wall (DV534), and the client predicts it.
    [Theory]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(4, false)]
    [InlineData(2, true)]
    public void ADriftEndsAtTheWallWithoutAMispredict(int latency, bool adverse)
    {
        var (w, p, me) = Prepare(latency, false, adverse: adverse);
        using (w)
        {
            using (w.World.Enter())
                for (int y = 2; y <= 22; y++)
                    Waiting.NoSleep(locate(16, y, 1).ChangeTurf(typeof(turf_closed_wall), flags: CHANGETURF_NO_AREA_CHANGE));
            w.Run(2 * latency + 4);
            In(w, () => Waiting.NoSleep(me.newtonian_move(90)));
            w.Run(2 * latency + 12);
            var before = p.Counters;
            w.Run(100);
            var stopped = w.ServerState(p);
            int wall = 16 * MotionMath.SubunitsPerTile - MotionMath.SubunitsPerTile / 2 - MotionMath.Quantize(MotionParams.DefaultRun.Radius);
            Assert.InRange(stopped.X, wall - MotionStep.DriftTouch, wall);
            Assert.Null(In(w, () => me.drift_handler));
            Assert.Equal((stopped.X, stopped.Y), (p.Session.Prediction.Predicted.X, p.Session.Prediction.Predicted.Y));
            if (!adverse)
            {
                // a drift is the server's move (CanMove false): a wrong halt shows as a carried correction, not a mismatch
                Assert.Equal(before.Mismatches, p.Counters.Mismatches);
                Assert.Equal(before.Corrections, p.Counters.Corrections);
                Assert.Equal(before.Carried, p.Counters.Carried);
            }
            Report(w, p, before);
        }
    }

    // DV2066: whoever comes against a wall faster than hands can stop flies back from it, with and without a lit jetpack, and the client foresees it.
    [Theory]
    [InlineData(0, false)]
    [InlineData(3, false)]
    [InlineData(0, true)]
    [InlineData(3, true)]
    public void AHardDriftBouncesOffAWallWithoutAMispredict(int latency, bool jetpack)
    {
        var (w, p, me) = Prepare(latency, jetpack);
        using (w)
        {
            using (w.World.Enter())
                for (int y = 2; y <= 22; y++)
                    Waiting.NoSleep(locate(18, y, 1).ChangeTurf(typeof(turf_closed_wall), flags: CHANGETURF_NO_AREA_CHANGE));
            w.Run(2 * latency + 4);
            In(w, () => Waiting.NoSleep(me.newtonian_move(90, drift_force: 5)));
            w.Run(2 * latency + 8);
            var before = p.Counters;
            short Speed()
            {
                Assert.True(LocomotionSeam.TryGetState(w.World, me.dm_id, out _, out MotionParams parameters));
                return parameters.DriftX;
            }
            short comes = Speed();
            Assert.True(comes > MotionStep.BodyBounces * Flow.Unit, $"it drifts at {comes}");
            int nearest = 0;
            for (int i = 0; i < 60; i++)
            {
                w.Run(1);
                nearest = Math.Max(nearest, w.ServerState(p).X);
            }
            int wall = 18 * MotionMath.SubunitsPerTile - MotionMath.SubunitsPerTile / 2 - MotionMath.Quantize(MotionParams.DefaultRun.Radius);
            Assert.InRange(nearest, wall - 2, wall);
            Assert.InRange(Speed(), -comes * 0.5, -comes * 0.3);
            Assert.True(w.ServerState(p).X < wall - MotionMath.SubunitsPerTile, "it flies off");
            Assert.Equal((before.Mismatches, before.Corrections, before.Carried), (p.Counters.Mismatches, p.Counters.Corrections, p.Counters.Carried));
            Report(w, p, before);
        }
    }

    // The owner (2026-11-19, DV534): without gravity a mob holds on to a wall within a metre: it moves freely along it there, and a step
    // that takes it further away lets go and drifts on, as tg's push off does; the client predicts both.
    [Theory]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(4, false)]
    [InlineData(2, true)]
    public void AWallHoldsWithinAMetreAndAStepFurtherPushesOff(int latency, bool adverse)
    {
        var (w, p, me) = Prepare(latency, false, adverse: adverse);
        using (w)
        {
            using (w.World.Enter())
            {
                for (int y = 2; y <= 22; y++)
                    Waiting.NoSleep(locate(16, y, 1).ChangeTurf(typeof(turf_closed_wall), flags: CHANGETURF_NO_AREA_CHANGE));
                Waiting.NoSleep(me.forceMove(locate(15, 6, 1)));
            }
            w.Run(2 * latency + 10);
            var before = p.Counters;
            var start = w.ServerState(p);
            Assert.Equal(15 * MotionMath.SubunitsPerTile, start.X);

            p.Keys = MoveKeys.Forward; // along the wall, within reach
            w.Run(30);
            p.Keys = MoveKeys.None;
            w.Run(2 * latency + 6);
            var along = w.ServerState(p);
            Assert.True(along.TileY >= 9, $"moved along the wall to y {along.TileY}");
            Assert.Equal(start.X, along.X);
            Assert.Null(In(w, () => me.drift_handler));

            p.Keys = MoveKeys.Left; // away from the wall: out of reach, a push off
            w.Run(6);
            p.Keys = MoveKeys.None;
            w.Run(2 * latency + 4);
            Assert.NotNull(In(w, () => me.drift_handler));
            var off = w.ServerState(p);
            Assert.True(off.X < start.X - MotionMath.SubunitsPerTile / 4);
            w.Run(40);
            var drifted = w.ServerState(p);
            Assert.True(drifted.X < off.X - MotionMath.SubunitsPerTile, $"drifted on west from {off.X} to {drifted.X}");
            Assert.Equal(along.Y, drifted.Y);
            if (!adverse)
            {
                Assert.Equal(before.Mismatches, p.Counters.Mismatches);
                Assert.Equal(before.Carried, p.Counters.Carried); // the push off's drift is the server's move
            }
            Report(w, p, before);
        }
    }

    // The owner's play test (2026-12-05): with the station's gravity off, pushing off from one wall to the other mispredicted. A key held
    // through the drift is refused until the drift halts at the far wall and tg's input block ends; then the key moves on at once, as tg's
    // client/Move tries a refused step again the next tick (the server kept the refusal a whole move delay, past the block the client predicts).
    [Theory]
    [InlineData(0, true)]
    [InlineData(2, true)]
    [InlineData(4, true)]
    [InlineData(2, false)]
    public void CrossingAWeightlessRoomFromWallToWallIsPredicted(int latency, bool held)
    {
        var (w, p, me) = Prepare(latency, false);
        using (w)
        {
            using (w.World.Enter())
            {
                for (int y = 2; y <= 22; y++)
                    for (int x = 4; x <= 16; x++)
                        if (x == 4 || x == 16)
                            Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_closed_wall), flags: CHANGETURF_NO_AREA_CHANGE));
                        else
                            ((turf_open)Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_indestructible), flags: CHANGETURF_NO_AREA_CHANGE))).force_no_gravity = TRUE;
                Waiting.NoSleep(me.forceMove(locate(5, 10, 1)));
            }
            w.Run(2 * latency + 10);
            var before = p.Counters;
            foreach (MoveKeys key in new[] { MoveKeys.Right, MoveKeys.Left, MoveKeys.Right })
            {
                int goal = key == MoveKeys.Right ? 15 : 5;
                p.Keys = key;
                for (int t = 0; t < 200 && w.ServerState(p).TileX != goal; t++)
                {
                    if (!held && t == 6)
                        p.Keys = MoveKeys.None;
                    w.Run(1);
                }
                w.Run(40); // a held key stays down past the halt and the input block
                p.Keys = MoveKeys.None;
                w.Run(2 * latency + 20);
                Assert.Equal(goal, w.ServerState(p).TileX);
                Assert.Null(In(w, () => me.drift_handler));
            }
            Assert.Equal(before.Mismatches, p.Counters.Mismatches);
            Assert.Equal(before.Corrections, p.Counters.Corrections);
            Assert.Equal(before.Carried, p.Counters.Carried);
            Report(w, p, before);
        }
    }

    // A powered public airlock at (10, 12), the mob weightless at the tile south of it; walls beside the door (its jambs, on the mob's diagonals) when
    // it is set in a wall, and a wall west of the mob when it has a handhold.
    private static obj_machinery_door_airlock Doorway(RealHeadlessWorld w, mob_living me, bool handhold, bool jambs = true)
    {
        using (w.World.Enter())
        {
            ((area)get_area(locate(10, 12, 1))).requires_power = FALSE;
            var walls = new List<(int X, int Y)>();
            if (jambs)
                walls.AddRange([(9, 12), (11, 12)]);
            if (handhold)
                walls.Add((9, 11));
            foreach ((int x, int y) in walls)
                Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_closed_wall), flags: CHANGETURF_NO_AREA_CHANGE));
            var door = Dm.@new<obj_machinery_door_airlock>(locate(10, 12, 1));
            door.power_change();
            Waiting.NoSleep(me.forceMove(locate(10, 11, 1)));
            return door;
        }
    }

    // Holds the key north for two seconds; true when the server's door opened.
    private static bool PressNorth(RealHeadlessWorld w, RealHeadlessWorld.Player p, obj_machinery_door_airlock door, int latency)
    {
        bool opened = false;
        p.Yaw = 0;
        p.Keys = MoveKeys.Forward;
        w.Run(40, _ => opened |= In(w, () => !Dm.truthy(door.density)));
        p.Keys = MoveKeys.None;
        w.Run(2 * latency + 10);
        return opened;
    }

    // A delayed unrestricted latch opens only after its do_after: its sides are not sent, so the client guesses no instant opening that the server
    // then shuts.
    [Fact]
    public void ADelayedUnrestrictedLatchSendsNoUnrestrictedSides()
    {
        var (w, _, me) = Prepare(0, false);
        using (w)
        {
            var door = Doorway(w, me, handhold: false);
            door.unres_sides = SOUTH;
            Assert.Equal((byte)SOUTH, ReplicatedFields.WireDoor(door).UnresSides);
            door.delayed_unres_open = 1;
            Assert.Equal((byte)0, ReplicatedFields.WireDoor(door).UnresSides);
        }
    }

    // The owner's report: pressing into a closed airlock without gravity opened it and shut it again at once, with a correction. tg's
    // get_spacemove_backup does not push off a dense thing the mob moves into, so with nothing else in reach (a door standing alone, no wall
    // beside it) the gate refuses the step and the door is never bumped; the client predicts the same refusal, so it guesses no opening.
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void AnAirlockAheadIsNoHandholdForAStepIntoIt(int latency)
    {
        var (w, p, me) = Prepare(latency, false);
        using (w)
        {
            var door = Doorway(w, me, handhold: false, jambs: false);
            w.Run(2 * latency + 10);
            Assert.True((ReplicatedFields.WireDoor(door).Flags & DoorFlags.Openable) != 0);
            var before = p.Counters;
            int made = p.Session.Guesses.Made;
            Assert.False(PressNorth(w, p, door, latency));
            Assert.Equal(made, p.Session.Guesses.Made);
            Assert.Equal(0, p.Session.Guesses.Refused);
            Assert.Equal(before.Mismatches, p.Counters.Mismatches);
            Assert.Equal(before.Corrections, p.Counters.Corrections);

            // the closed door is still a handhold for any other step: along it the mob moves
            int x = w.ServerState(p).X;
            p.Keys = MoveKeys.Right;
            w.Run(8);
            p.Keys = MoveKeys.None;
            w.Run(2 * latency + 10);
            Assert.True(w.ServerState(p).X > x + MotionMath.SubunitsPerTile / 4, $"moved along the door from {x} to {w.ServerState(p).X}");
            Assert.Equal(before.Mismatches, p.Counters.Mismatches);
            Report(w, p, before);
        }
    }

    // DV534: a step reaches the walls on its diagonals as tg's 3x3 block does, so a mob centred in front of an airlock set in a wall (the jambs are
    // on its diagonals) steps forward: the bump opens the door, the mob reaches the doorway, and the client agrees with the server throughout.
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void AMobCentredInFrontOfAnAirlockInAWallStepsUpToItAndThroughTheDoorway(int latency)
    {
        var (w, p, me) = Prepare(latency, false);
        using (w)
        {
            var door = Doorway(w, me, handhold: false);
            w.Run(2 * latency + 10);
            var before = p.Counters;
            int made = p.Session.Guesses.Made;
            Assert.True(PressNorth(w, p, door, latency));
            Assert.True(p.Session.Guesses.Made > made);
            Assert.Equal(0, p.Session.Guesses.Refused);
            Assert.True(w.ServerState(p).Y > 12 * MotionMath.SubunitsPerTile - MotionMath.SubunitsPerTile / 2, $"the mob reached the doorway: {w.ServerState(p).Y}");
            Assert.Equal(before.Mismatches, p.Counters.Mismatches);
            Assert.Equal(before.Corrections, p.Counters.Corrections);
            Report(w, p, before);
        }
    }

    // With a wall in reach beside it the step is allowed: the bump opens the airlock, guessed at once and confirmed, without a correction.
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void AnAirlockBumpedFromAHandholdOpensAsGuessed(int latency)
    {
        var (w, p, me) = Prepare(latency, false);
        using (w)
        {
            var door = Doorway(w, me, handhold: true);
            w.Run(2 * latency + 10);
            var before = p.Counters;
            int made = p.Session.Guesses.Made;
            Assert.True(PressNorth(w, p, door, latency));
            Assert.True(p.Session.Guesses.Made > made);
            Assert.Equal(0, p.Session.Guesses.Refused);
            Assert.Equal(before.Mismatches, p.Counters.Mismatches);
            Report(w, p, before);
        }
    }

    // door.dm Bumped: a hand-blocked mob opens by bumping only a door without requirements (or on emergency access), even from its unrestricted
    // side, so a cuffed player's bump is not guessed.
    [Fact]
    public void ACuffedBumpIntoARestrictedAirlockIsNotGuessed()
    {
        var (w, p, me) = Prepare(2, false);
        using (w)
        {
            var door = Doorway(w, me, handhold: true);
            using (w.World.Enter())
            {
                door.req_access = Dm.list(ACCESS_CAPTAIN);
                door.unres_sides = SOUTH;
                Waiting.NoSleep(me.equip_to_slot(Dm.@new<obj_item_restraints_handcuffs>(me.loc), ITEM_SLOT_HANDCUFFED));
            }
            w.Run(20);
            Assert.True(p.Session.Replica.Own.HandsBlocked);
            int made = p.Session.Guesses.Made;
            Assert.False(PressNorth(w, p, door, 2));
            Assert.Equal(made, p.Session.Guesses.Made);
            Assert.Equal(0, p.Session.Guesses.Refused);
        }
    }
}
