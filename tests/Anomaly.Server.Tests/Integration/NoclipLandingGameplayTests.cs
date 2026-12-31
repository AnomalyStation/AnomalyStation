using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// Somebody who flies through the floors stops doing so with the feet a little under one and the eyes over it: they stand on that floor, where they look from, and do not drop
/// under it. With the eyes under it too they stay below.
/// </summary>
public class NoclipLandingGameplayTests(ITestOutputHelper output)
{
    private static readonly Lazy<string> Maps = new(() => LevelFlightGameplayTests.HallMap("noclip-hall", gravity: true));

    public enum Off { NoclipFirst, FlyFirst, Both, NoclipOnly }

    [Theory]
    [InlineData(Off.NoclipFirst, 0)]
    [InlineData(Off.NoclipFirst, 3)]
    [InlineData(Off.FlyFirst, 3)]
    [InlineData(Off.Both, 3)]
    [InlineData(Off.NoclipOnly, 3)]
    public void Who_looks_over_a_floor_stands_on_it(Off how, int latency)
    {
        using RealHeadlessWorld w = Hall(latency);
        RealHeadlessWorld.Player p = w.Join("Flier", inputBufferTarget: latency > 0 ? 2 : 1);
        mob_living me = w.MobOf(p);
        On(w, p, how);
        foreach (int feet in new[] { 200, 110 }) // of the 256 between two floors: 0.4 m and 1.1 m under the upper one, with the eyes 1.3 m over the feet
        {
            Under(w, p, feet);
            Switch(w, p, how);
            MotionState now = State(w, p);
            output.WriteLine($"from {feet}: level {now.Z}, {now.Height} over its floor, {now.Driver}");
            Assert.Equal((2, 0), (now.Z, now.Height));
            Assert.Equal((2, 0), (p.Session.Prediction.Predicted.Z, p.Session.Prediction.Predicted.Height));
            Assert.Equal(2f, In(w, () => Dm.num(me.z)));
            Switch(w, p, how); // and through everything again
        }
        Assert.Equal(0f, In(w, () => Dm.num(me.get_brute_loss())));
        Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
    }

    [Theory]
    [InlineData(Off.NoclipFirst)]
    [InlineData(Off.Both)]
    public void Who_looks_from_under_it_stays_below(Off how)
    {
        using RealHeadlessWorld w = Hall(2);
        RealHeadlessWorld.Player p = w.Join("Flier", inputBufferTarget: 2);
        On(w, p, how);
        Under(w, p, 40);
        Switch(w, p, how);
        Assert.Equal((1, 0), (State(w, p).Z, State(w, p).Height));
        Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
    }

    [Fact]
    public void At_the_lowest_floor_of_a_station_one_does_not_come_out_in_space_under_it()
    {
        using RealHeadlessWorld w = HullHoleGameplayTests.Station(2);
        RealHeadlessWorld.Player p = w.Join("Flier", inputBufferTarget: 2);
        On(w, p, Off.Both);
        Under(w, p, 150, (11, 9, OpenSpaceGameplayTests.LowerDeck - 1), pitch: 0.35);
        Switch(w, p, Off.Both);
        MotionState now = State(w, p);
        Assert.Equal((OpenSpaceGameplayTests.LowerDeck, 0, MotionDriver.Grounded), (now.Z, now.Height, now.Driver));
        Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
    }

    [Fact]
    public void A_new_body_for_a_ghost_stands_on_the_floor_the_ghost_looks_over()
    {
        using RealHeadlessWorld w = Hall(2);
        RealHeadlessWorld.Player p = w.Join("Ghost", inputBufferTarget: 2);
        mob_living body = w.MobOf(p);
        In(w, () =>
        {
            Assert.NotNull(body.ghostize(Dm.TRUE));
            qdel(body);
        });
        w.Run(20);
        Under(w, p, 200);
        p.Session.DevCommand("revive me");
        w.Run(40);
        MotionState now = State(w, p);
        Assert.Equal((2, 0), (now.Z, now.Height));
        Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
    }

    private static RealHeadlessWorld Hall(int latency) => new(
        new LoopbackOptions { Seed = 5, TimeoutSteps = 4000, MinLatencySteps = latency, MaxLatencySteps = latency },
        new ServerConfig { Seed = 7, Console = false, StatusEveryTicks = 100000, Map = "hall", MapsFolder = Maps.Value, DevCommands = true }, strict: false);

    private static void On(RealHeadlessWorld w, RealHeadlessWorld.Player p, Off how)
    {
        w.Run(20);
        Switch(w, p, how);
    }

    // The switches, one after the other as somebody presses them.
    private static void Switch(RealHeadlessWorld w, RealHeadlessWorld.Player p, Off how)
    {
        foreach (string command in how switch { Off.NoclipFirst => ["noclip me", "fly me"], Off.FlyFirst => ["fly me", "noclip me"], Off.Both => ["god me"], _ => new[] { "noclip me" } })
        {
            p.Session.DevCommand(command);
            w.Run(20);
        }
    }

    // Flies north from a tile, so far up that the feet are at that height, slowly enough to stop there.
    private void Under(RealHeadlessWorld w, RealHeadlessWorld.Player p, int feet, (int X, int Y, int Z)? tile = null, double pitch = 0.12)
    {
        (int x, int y, int z) = tile ?? (12, 4, 1);
        In(w, () => Waiting.NoSleep(Now(p).forceMove(locate(x, y, z))));
        w.Run(20);
        (p.Yaw, p.Pitch, p.Keys) = (0, pitch, MoveKeys.Forward);
        int left = 400;
        while (State(w, p).Height < feet - 10 && State(w, p).Z == z && left-- > 0)
            w.Run(1);
        p.Keys = MoveKeys.None;
        w.Run(20);
        MotionState at = State(w, p);
        output.WriteLine($"wanted {feet}, came to level {at.Z}, {at.Height} over its floor at {at.TileX},{at.TileY}");
        Assert.Equal(z, at.Z);
        Assert.InRange(at.Height, feet - 20, feet + 80);
    }

    // What the player is now: the body they joined in, a ghost, a new body.
    private static mob Now(RealHeadlessWorld.Player p) => ((client)GLOB.directory[p.Name.ToLowerInvariant()]).mob;

    private static MotionState State(RealHeadlessWorld w, RealHeadlessWorld.Player p)
    {
        long id = In(w, () => Now(p).dm_id);
        Assert.True(LocomotionSeam.TryGetState(w.World, id, out MotionState state, out _));
        return state;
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
