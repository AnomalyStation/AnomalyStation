using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// DV422 on tg's multi-z debug map through the real server: the up and down keys fly whoever is not on their feet, held, from level to level; on foot they are a ladder's, and
/// nothing away from one (DV1091: Space never holds throw mode).
/// </summary>
public class LevelKeyGameplayTests
{
    [Fact]
    public void TheUpAndDownKeysFlyAndDoNothingOnFoot()
    {
        string maps = MultizDebugBreachTests.RepoMaps();
        if (maps == null)
            return; // the converted maps are not here (tools/convert-maps.sh)
        using RealHeadlessWorld w = MultizDebugBreachTests.Boot(maps);
        RealHeadlessWorld.Player p = w.Join("Lev");
        mob_living body = w.MobOf(p);
        float Z(mob m) { using (w.World.Enter()) return m.z; }
        using (w.World.Enter())
        {
            // under the station's inner open space of level 8 (MultizDebugBreachTests), on level 7's floor
            Assert.IsType<turf_open_openspace>(locate(13, 30, 8));
            Assert.IsAssignableFrom<turf_open_floor>(locate(13, 30, 7));
            Waiting.NoSleep(body.forceMove(locate(13, 30, 7)));
        }
        w.Run(20);

        p.Session.Keybinding(KeybindingCode.ZLevelUp);
        p.Keys = MoveKeys.Up;
        w.Run(20);
        p.Session.Keybinding(KeybindingCode.ZLevelDown);
        p.Keys = MoveKeys.Down;
        w.Run(20);
        using (w.World.Enter())
            Assert.Equal(THROW_MODE_DISABLED, Dm.num(body.throw_mode));
        Assert.Equal((7, 0), (w.ServerState(p).Z, w.ServerState(p).Height));

        // one with wings goes up through the open space and back down to the floor
        using (w.World.Enter())
            DevCommands.Fly(body);
        w.Run(10);
        p.Keys = MoveKeys.Up;
        w.Run(40);
        Assert.Equal(8, Z(body));
        p.Keys = MoveKeys.Down;
        w.Run(40);
        Assert.Equal((7, 0), (w.ServerState(p).Z, w.ServerState(p).Height));

        // a ghost goes through the floors, down to the lowest level and, with the forward key alone, up to the highest
        using (w.World.Enter())
            body.ghostize(Dm.TRUE);
        w.Run(10);
        var ghost = Assert.IsType<mob_dead_observer>(w.World.Objects.TryGet(p.Client.OwnEntity, out object o) ? o : null);
        long before = p.Counters.Corrections + p.Counters.Mismatches + p.Counters.Snaps;
        w.Run(50);
        Assert.Equal(1, Z(ghost));
        p.Keys = MoveKeys.Forward;
        p.Pitch = Math.PI / 2;
        w.Run(60);
        Assert.Equal(13, Z(ghost));
        Assert.Equal(before, p.Counters.Corrections + p.Counters.Mismatches + p.Counters.Snaps);
    }

    [Fact]
    public void ThePullKeysCtrlClickWithTheCrosshairsPixelAndAimPullsACrate()
    {
        // DV422: the Pull key (H) sends what a Ctrl+left click at the crosshair sent: the target with its icon pixel and the camera's aim
        string maps = MultizDebugBreachTests.RepoMaps();
        if (maps == null)
            return;
        using RealHeadlessWorld w = MultizDebugBreachTests.Boot(maps);
        RealHeadlessWorld.Player p = w.Join("Puller");
        mob_living me = w.MobOf(p);
        using (w.World.Enter())
            Waiting.NoSleep(me.forceMove(locate(13, 30, 7)));
        w.Run(20);
        w.Host.EnqueueConsoleLine("spawn /obj/structure/closet/crate 12 30 7");
        w.Run(5);
        obj_structure_closet_crate crate;
        using (w.World.Enter())
            crate = Dm.each_cast<atom>(((turf)locate(12, 30, 7)).contents).OfType<obj_structure_closet_crate>().First();
        Assert.True(p.Session.Click(new ClickTarget(TargetKind.Entity, crate.dm_id, 0, 0, 0, 17, 12), ClickButton.Left, ClickModifiers.Ctrl,
            new ShotAim(13 * 32, 30 * 32, 21, 49152, -2000)));
        w.Run(5);
        using (w.World.Enter())
            Assert.Same(crate, me.pulling);
    }
}
