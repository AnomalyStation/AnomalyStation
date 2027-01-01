using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// A station of two decks with gravity, eaten through from under it to the top: the hole belongs to space. A jetpack takes one through it either way, whoever walks into it
/// floats on, and only what is built in it gives it weight again.
/// </summary>
public class HullHoleGameplayTests(ITestOutputHelper output)
{
    private const int Second = OpenSpaceGameplayTests.Second, LowerDeck = OpenSpaceGameplayTests.LowerDeck, UpperDeck = OpenSpaceGameplayTests.UpperDeck;

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void A_jetpack_takes_one_up_through_the_hole_and_down_again(int latency)
    {
        using RealHeadlessWorld w = Station(latency);
        RealHeadlessWorld.Player p = w.Join("Flier", inputBufferTarget: latency > 0 ? 2 : 1);
        VerticalFlightGameplayTests.Suited(w, p, 11, 11, LowerDeck - 2, "jet");
        In(w, () => Eat(w, 10, 12));
        List<string> said = Heard(p);
        w.Run(Second);
        var trace = new PredictionTrace(p);
        Until(w, p, trace, MoveKeys.Up, "up through both decks", at => at.Z >= UpperDeck + 3);
        Until(w, p, trace, MoveKeys.Down, "down again", at => at.Z <= LowerDeck - 2);
        output.WriteLine(trace.ToString());
        Assert.DoesNotContain(said, Crash);
        Assert.Equal(0, trace.Faults);
        Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Who_walks_into_the_hole_floats_over_it_and_falls_once_a_floor_is_laid_under_it(int latency)
    {
        using RealHeadlessWorld w = Station(latency);
        RealHeadlessWorld.Player p = w.Join("Walker", inputBufferTarget: latency > 0 ? 2 : 1);
        mob me = VerticalFlightGameplayTests.Suited(w, p, 9, 11, UpperDeck, "nothing");
        In(w, () => Eat(w, 10, 12));
        var wrench = In(w, () => Dm.@new<obj_item_wrench>(locate(10, 10, UpperDeck)));
        List<string> said = Heard(p);
        w.Run(Second);
        var trace = new PredictionTrace(p);
        Assert.True(In(w, () => Dm.truthy(me.has_gravity())));
        p.Yaw = -Math.PI / 2; // east
        Until(w, p, trace, MoveKeys.Forward, "over the edge", at => at.TileX == 10);
        Until(w, p, trace, MoveKeys.None, "on across the hole", at => at.TileX == 13);
        w.Run(Second);
        MotionState across = w.ServerState(p);
        Assert.Equal((13, 11, UpperDeck, 0), (across.TileX, across.TileY, across.Z, across.Height));
        Assert.True(In(w, () => Dm.truthy(me.has_gravity())));

        p.Yaw = Math.PI / 2;
        Until(w, p, trace, MoveKeys.Forward, "back over the edge", at => at.TileX == 12);
        Assert.False(In(w, () => Dm.truthy(me.has_gravity())));
        Assert.Equal(UpperDeck, In(w, () => (int)wrench.z));
        output.WriteLine(trace.ToString());
        Assert.Equal(0, trace.Faults);
        Assert.DoesNotContain(said, Crash);

        // rooms under it again
        p.Keys = MoveKeys.None;
        In(w, () =>
        {
            for (int x = 10; x <= 12; x++)
                for (int y = 10; y <= 12; y++)
                    Waiting.Detach(locate(x, y, LowerDeck).ChangeTurf(typeof(turf_open_floor_plating_airless)));
        });
        w.Run(2 * Second);
        MotionState down = w.ServerState(p);
        Assert.Equal((LowerDeck, 0), (down.Z, down.Height));
        Assert.True(In(w, () => Dm.truthy(me.has_gravity())));
        Assert.Equal(LowerDeck, In(w, () => (int)wrench.z));
        Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void From_a_floor_without_weight_one_flies_up_through_an_opening_and_lands_beside_it(int latency)
    {
        using RealHeadlessWorld w = Station(latency);
        RealHeadlessWorld.Player p = w.Join("Flier", inputBufferTarget: latency > 0 ? 2 : 1);
        In(w, () =>
        {
            mob they = w.MobOf(p);
            Eat(w, 10, 12);
            var outside = Dm.@new<area_space_nearstation>();
            for (int x = 10; x <= 12; x++)
                for (int y = 10; y <= 12; y++)
                {
                    Waiting.Detach(locate(x, y, LowerDeck).ChangeTurf(typeof(turf_open_floor_plating_airless)));
                    Assert.True(Dm.truthy(they.has_gravity(locate(x, y, UpperDeck)))); // (a floor of the room below)
                    turf floor = locate(x, y, LowerDeck);
                    floor.change_area((area)floor.loc, outside);
                    Assert.False(Dm.truthy(they.has_gravity(locate(x, y, UpperDeck))));
                    Assert.True(CeilingSystem.Of(w.World).Set(x, y, UpperDeck, CeilingState.Of(CeilingState.Plating)));
                }
        });
        mob me = VerticalFlightGameplayTests.Suited(w, p, 11, 11, LowerDeck, "jet");
        List<string> said = Heard(p);
        w.Run(Second);
        var trace = new PredictionTrace(p);
        Until(w, p, trace, MoveKeys.Up, "up into the room", at => at.Z == UpperDeck && at.Height > 50);
        p.Yaw = Math.PI / 2; // west
        Until(w, p, trace, MoveKeys.Forward | MoveKeys.Up, "on over its floor", at => at.TileX == 9); // (up too: one bounces off the roof, back into the opening)
        p.Keys = MoveKeys.None;
        w.Run(Second);
        output.WriteLine(trace.ToString());
        MotionState on = w.ServerState(p);
        Assert.Equal((UpperDeck, 0), (on.Z, on.Height));
        Assert.True(In(w, () => Dm.truthy(me.has_gravity())));
        Assert.Equal(0, trace.Faults);
        Assert.DoesNotContain(said, Crash);
        Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
    }

    private static bool Crash(string line) => line.Contains("crash", StringComparison.OrdinalIgnoreCase);

    private static List<string> Heard(RealHeadlessWorld.Player p)
    {
        var said = new List<string>();
        p.Client.ServerTextReceived += t => said.Add(t.Html);
        return said;
    }

    // Holds the keys until the player has come where they are to come.
    private static void Until(RealHeadlessWorld w, RealHeadlessWorld.Player p, PredictionTrace trace, MoveKeys keys, string leg, Func<MotionState, bool> there)
    {
        (p.Keys, trace.Leg) = (keys, leg);
        for (int tick = 0; tick < 10 * Second; tick++)
        {
            w.Run(1);
            if (there(w.ServerState(p)))
                return;
        }
        Assert.Fail($"{leg}: got to {PredictionTrace.At(w.ServerState(p))} only");
    }

    // The two decks as rooms of a station with gravity, the upper one with a roof; under a floor of the upper deck, once it is gone, one sees the lower one.
    // The hut as two decks of a station with gravity and without air, under a roof.
    internal static RealHeadlessWorld Station(int latency)
    {
        RealHeadlessWorld w = OpenSpaceGameplayTests.Station(latency, 60, 0.5f);
        In(w, () =>
        {
            var hall = Dm.@new<area_station_hallway_primary_central>();
            for (int z = LowerDeck; z <= UpperDeck; z++)
            {
                SSmapping.gravity_by_z_level[(float)z] = 1f;
                for (int x = 8; x <= 14; x++)
                    for (int y = 8; y <= 14; y++)
                    {
                        Type made = x is 8 or 14 || y is 8 or 14 ? typeof(turf_closed_wall) : typeof(turf_open_floor_iron);
                        Waiting.Detach(locate(x, y, z).ChangeTurf(made, z == UpperDeck ? Dm.list(typeof(turf_open_openspace), typeof(turf_open_floor_plating)) : null));
                        turf there = locate(x, y, z);
                        there.change_area((area)there.loc, hall);
                        if (there is turf_open floor)
                            floor.air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture;
                        if (z == UpperDeck)
                            Assert.True(CeilingSystem.Of(w.World).Set(x, y, z, CeilingState.Of(CeilingState.Plating)));
                    }
            }
        });
        return w;
    }

    // What a singularity does to the tiles from one corner to the other on both decks, in as many bites as it takes.
    private static void Eat(RealHeadlessWorld w, int from, int to)
    {
        for (int bite = 0; bite < 3; bite++)
            for (int z = LowerDeck; z <= UpperDeck; z++)
                for (int x = from; x <= to; x++)
                    for (int y = from; y <= to; y++)
                    {
                        CeilingSystem.Of(w.World).SingularityAct(x, y, z);
                        Waiting.NoSleep(locate(x, y, z).singularity_act());
                    }
        for (int x = from; x <= to; x++)
            for (int y = from; y <= to; y++)
            {
                Assert.IsAssignableFrom<turf_open_space>(locate(x, y, LowerDeck));
                Assert.IsAssignableFrom<turf_open_openspace>(locate(x, y, UpperDeck));
                Assert.False(CeilingSystem.Of(w.World).ShownAt(x, y, LowerDeck).Exists || CeilingSystem.Of(w.World).ShownAt(x, y, UpperDeck).Exists);
            }
    }

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void In(RealHeadlessWorld w, Action f)
    {
        using (w.World.Enter())
            f();
    }
}
