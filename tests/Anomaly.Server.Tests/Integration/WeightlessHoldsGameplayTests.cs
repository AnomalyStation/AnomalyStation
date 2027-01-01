using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// DV534, DV2048, DV2051: without gravity one holds on to what is within an arm's reach, stops a drift only by touching something, and goes on by hand at once; off a floor or a
/// ceiling one only kicks oneself.
/// </summary>
public class WeightlessHoldsGameplayTests
{
    public enum Ground
    {
        Weightless,
        Lattice,
        Floor,
    }

    private const int Tile = MotionMath.SubunitsPerTile;

    // Open space with a field of the ground from the 13th column on; Bob stands on it, or drifts to it from the west.
    private static (RealHeadlessWorld W, RealHeadlessWorld.Player P, mob Me) Field(Ground ground, int startX, int latency = 1)
    {
        var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 194, TimeoutSteps = 800, MinLatencySteps = latency, MaxLatencySteps = latency }, strict: false);
        RealHeadlessWorld.Player p = w.Join("Bob", inputBufferTarget: 2);
        mob me = w.MobOf(p);
        using (w.World.Enter())
        {
            Decompression.Of(w.World).Set(AirFeel.Default with { Seconds = 0 }); // (the air round the field does not carry him)
            ADD_TRAIT(me, TRAIT_GODMODE, "test");
            for (int x = 2; x <= 22; x++)
                for (int y = 2; y <= 22; y++)
                {
                    Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_space)));
                    if (x < 13)
                        continue;
                    if (ground == Ground.Lattice)
                    {
                        Dm.@new<obj_structure_lattice_catwalk>(locate(x, y, 1));
                        continue;
                    }
                    var floor = (turf_open)Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_indestructible), flags: CHANGETURF_NO_AREA_CHANGE));
                    floor.force_no_gravity = ground == Ground.Weightless ? TRUE : FALSE;
                    floor.air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture;
                }
            Waiting.NoSleep(me.forceMove(locate(startX, 10, 1)));
        }
        w.Run(20);
        p.Yaw = -Math.PI / 2; // east
        return (w, p, me);
    }

    [Fact]
    public void In_the_middle_of_open_space_and_in_mid_air_the_keys_move_nobody()
    {
        var (w, p, me) = Field(Ground.Weightless, 7); // (space, where the map ends right under it)
        using (w)
        {
            Stays();
            using (w.World.Enter())
                Waiting.NoSleep(me.forceMove(locate(17, 10, 1)));
            w.Run(20);
            p.Keys = MoveKeys.Up;
            for (int i = 0; i < 40 && w.ServerState(p).Height <= MotionStep.DriftTouch; i++)
                w.Run(1);
            p.Keys = MoveKeys.None;
            using (w.World.Enter())
                me.drift_handler.glide_to_halt(0); // it hangs between the floor and the ceiling
            w.Run(10);
            int height = w.ServerState(p).Height;
            Assert.True(height > MotionStep.DriftTouch && height < Tile - MotionStep.BodyHeight - MotionStep.DriftTouch, $"at {height}");
            Stays();
        }

        void Stays()
        {
            foreach (MoveKeys keys in new[] { MoveKeys.Up, MoveKeys.Down, MoveKeys.Forward })
            {
                MotionState before = w.ServerState(p);
                p.Keys = keys;
                w.Run(20);
                MotionState after = w.ServerState(p);
                Assert.Equal((before.X, before.Y, before.Height), (after.X, after.Y, after.Height));
                Assert.Equal(after.Height, p.Session.Prediction.Predicted.Height);
            }
            p.Keys = MoveKeys.None;
            w.Run(5);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void Off_a_floor_and_a_ceiling_one_kicks_oneself(int latency)
    {
        var (w, p, _) = Field(Ground.Weightless, 14, latency);
        using (w)
        {
            var before = p.Counters;
            p.Keys = MoveKeys.Down;
            w.Run(20);
            MotionState start = w.ServerState(p);
            Assert.Equal((14 * Tile, 0), (start.X, start.Height)); // not into the floor

            p.Keys = MoveKeys.Forward; // level: along the floor, and off it
            w.Run(3);
            p.Keys = MoveKeys.None;
            w.Run(20);
            MotionState up = w.ServerState(p);
            Assert.True(up.X > start.X + Tile, $"came {MotionMath.ToTiles(up.X - start.X):0.00} far");
            Assert.True(up.Height >= Tile - MotionStep.BodyHeight - MotionStep.DriftTouch, $"at {up.Height}");

            p.Yaw = 0; // north, off the ceiling
            p.Keys = MoveKeys.Forward;
            w.Run(3);
            p.Keys = MoveKeys.None;
            w.Run(10); // (the server has the keys by then)
            int turned = w.ServerState(p).X;
            w.Run(10);
            MotionState down = w.ServerState(p);
            Assert.True(down.Y > up.Y + Tile, $"came {MotionMath.ToTiles(down.Y - up.Y):0.00} far");
            Assert.Equal(turned, down.X); // what it drifted at before is gone
            Assert.True(down.Height <= MotionStep.DriftTouch, $"at {down.Height}");
            Assert.Equal(before.Snaps, p.Counters.Snaps);
            Assert.Equal(before.Corrections, p.Counters.Corrections);
        }
    }

    [Fact]
    public void With_the_key_held_one_glides_along_the_ceiling()
    {
        var (w, p, _) = Field(Ground.Weightless, 14);
        using (w)
        {
            p.Keys = MoveKeys.Forward;
            int fallen = 0, high = 0;
            for (int i = 0; i < 50; i++)
            {
                w.Run(1);
                int height = w.ServerState(p).Height;
                fallen = Math.Max(fallen, high - height);
                high = Math.Max(high, height);
            }
            Assert.True(high >= Tile - MotionStep.BodyHeight - MotionStep.DriftTouch, $"up to {high}");
            Assert.Equal(0, fallen);
        }
    }

    [Theory]
    [InlineData(Ground.Lattice)]
    [InlineData(Ground.Floor)]
    public void Whoever_arrives_with_the_key_held_goes_on(Ground ground)
    {
        var (w, p, me) = Field(ground, 8);
        using (w)
        {
            var before = p.Counters; // (being put there was a jump)
            p.Keys = MoveKeys.Forward;
            using (w.World.Enter())
                Waiting.NoSleep(me.newtonian_move(90));
            int last = w.ServerState(p).X;
            for (int i = 0; i < 60 && last < 17 * Tile; i++)
            {
                w.Run(4);
                int now = w.ServerState(p).X;
                Assert.True(now > last, $"stands still at {MotionMath.ToTiles(now):0.00}");
                last = now;
            }
            Assert.True(last >= 17 * Tile, $"came to {MotionMath.ToTiles(last):0.00}");
            Assert.Equal(before.Snaps, p.Counters.Snaps);
        }
    }

    [Fact]
    public void A_drift_above_a_lattice_goes_on_over_it()
    {
        var (w, p, me) = Field(Ground.Lattice, 6);
        using (w)
        {
            obj_item_tank_jetpack_carbondioxide pack;
            using (w.World.Enter())
            {
                if (me is mob_living_carbon_human { back: not null } human)
                    Waiting.NoSleep(human.dropItemToGround(human.back));
                pack = Dm.@new<obj_item_tank_jetpack_carbondioxide>(me.loc);
                Waiting.NoSleep(me.equip_to_slot_or_del(pack, ITEM_SLOT_BACK));
                Waiting.NoSleep(pack.turn_on(me));
            }
            w.Run(5);
            p.Keys = MoveKeys.Up;
            w.Run(20);
            p.Keys = MoveKeys.None;
            using (w.World.Enter())
            {
                pack.turn_off(me);
                Waiting.NoSleep(me.newtonian_move(90));
            }
            w.Run(5);
            Assert.True(w.ServerState(p).Height > MotionStep.DriftTouch, "it flies above the lattice");
            for (int i = 0; i < 40 && w.ServerState(p).X < 18 * Tile; i++)
                w.Run(5);
            Assert.True(w.ServerState(p).X >= 18 * Tile, $"stopped at {MotionMath.ToTiles(w.ServerState(p).X):0.00}");
        }
    }

    [Theory]
    [InlineData(1, -1.3)]
    [InlineData(4, -1.3)]
    [InlineData(1, 0.9)]
    public void Over_a_catwalk_the_keys_lead_down_to_it_and_along_it_wherever_one_looks(int latency, double pitch)
    {
        var (w, p, me) = Field(Ground.Lattice, 15, latency);
        using (w)
        {
            p.Pitch = pitch;
            p.Keys = MoveKeys.Up;
            for (int i = 0; i < 60 && w.ServerState(p).Height < MotionStep.ArmLift + 20; i++)
                w.Run(1);
            p.Keys = MoveKeys.None;
            w.Run(10);
            MotionState high = w.ServerState(p);
            Assert.InRange(high.Height, MotionStep.ArmLift, MotionStep.LatticeReach); // (it holds on there: higher than an arm reaches for anything else)
            var before = p.Counters;
            p.Keys = MoveKeys.Forward;
            w.Run(40);
            p.Keys = MoveKeys.None;
            w.Run(10);
            MotionState now = w.ServerState(p);
            Assert.True(now.X > high.X + 2 * Tile && now.Height <= MotionStep.DriftTouch && now.Z == high.Z, $"from {PredictionTrace.At(in high)} to {PredictionTrace.At(in now)}");
            Assert.Equal((now.X, now.Y, now.Height), (p.Session.Prediction.Predicted.X, p.Session.Prediction.Predicted.Y, p.Session.Prediction.Predicted.Height));
            Assert.Equal(before.Corrections, p.Counters.Corrections);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void Past_the_end_of_a_catwalk_one_drifts_on_level_wherever_one_looks(int latency)
    {
        var (w, p, me) = Field(Ground.Lattice, 14, latency);
        using (w)
        {
            (p.Yaw, p.Pitch) = (Math.PI / 2, -1.0); // west, at what is under the feet
            MotionState before = w.ServerState(p);
            long corrections = p.Counters.Corrections;
            p.Keys = MoveKeys.Forward;
            w.Run(80);
            p.Keys = MoveKeys.None;
            w.Run(10);
            MotionState now = w.ServerState(p);
            Assert.True(now.TileX < 11 && now.Z == before.Z && now.Height <= MotionStep.DriftTouch, $"from {PredictionTrace.At(in before)} to {PredictionTrace.At(in now)}");
            Assert.Equal(corrections, p.Counters.Corrections);
        }
    }
}
