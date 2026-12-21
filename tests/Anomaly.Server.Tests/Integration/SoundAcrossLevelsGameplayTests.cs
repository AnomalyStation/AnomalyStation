using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// DV1728 through the real server with headless clients, on the fixture tests/fixtures/maps/t2/multiz (two linked levels, a 3 x 3 room each,
/// open space at (3, 3, 2)): Alice stands at (2, 2, 1) under the upper floor, Bob on that floor right over her. A sound that does not pass
/// walls, played on either one's tile, reaches the other through the solid floor (tg's playsound gathers the other level only through
/// see-through open space), muffled by the station graph's occlusion: its air goes round through the hole.
/// </summary>
public class SoundAcrossLevelsGameplayTests
{
    private const string Airlock = "sound/machines/airlock/airlock.ogg";

    [Theory]
    [InlineData(1)] // from below, heard above
    [InlineData(2)] // from above, heard below
    public void ASoundCarriesThroughTheFloorToTheLevelRightAboveOrBelowMuffled(int sourceZ)
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 23, TimeoutSteps = 2000 }, MapJoinTests.MapConfig("multiz", ReachUpGameplayTests.Fixture()), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice"), bob = w.Join("Bob");
        using (w.World.Enter())
        {
            Waiting.NoSleep(w.MobOf(alice).forceMove(locate(2, 2, 1)));
            Waiting.NoSleep(w.MobOf(bob).forceMove(locate(2, 2, 2)));
        }
        w.Run(40);
        RealHeadlessWorld.Player listener = sourceZ == 1 ? bob : alice;
        var heard = new List<SoundEvent>();
        listener.Session.Replica.SoundsReceived += events => heard.AddRange(events.Where(e => e.Kind == SoundKind.Play && e.File != null && e.File.StartsWith(Airlock, StringComparison.Ordinal)));
        using (w.World.Enter())
            playsound(locate(2, 2, sourceZ), Dm.resource(Airlock), 50, FALSE, ignore_walls: FALSE);
        w.Run(4);
        SoundEvent e = Assert.Single(heard);
        Assert.True(e.Positional);
        Assert.Equal(sourceZ, e.Z);
        Assert.InRange(e.Occlusion, 1, 255); // the floor muffles it
    }

    // DV1731: an explosion's shake and boom reach a player on the level right above (tg's shake_the_room keeps to the blast's level).
    [Fact]
    public void AnExplosionsBoomReachesTheLevelAbove()
    {
        const string Boom = "sound/effects/explosion/explosion1.ogg";
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 25, TimeoutSteps = 2000 }, MapJoinTests.MapConfig("multiz", ReachUpGameplayTests.Fixture()), strict: false);
        RealHeadlessWorld.Player bob = w.Join("Bob");
        using (w.World.Enter())
            Waiting.NoSleep(w.MobOf(bob).forceMove(locate(2, 2, 2)));
        w.Run(40);
        var heard = new List<SoundEvent>();
        bob.Session.Replica.SoundsReceived += events => heard.AddRange(events.Where(e => e.Kind == SoundKind.Play && e.File == Boom));
        using (w.World.Enter())
            SSexplosions.shake_the_room((turf)locate(4, 4, 1), 1, 10, 0, 0, FALSE, near_sound: Dm.sound(Dm.resource(Boom)));
        w.Run(4);
        Assert.Single(heard);
    }
}
