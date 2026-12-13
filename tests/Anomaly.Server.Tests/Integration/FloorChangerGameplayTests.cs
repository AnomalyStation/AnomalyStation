using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// tg's human HUD adds the floor changer to every human (human.dm:12), and the server sends it as <c>floor_change_v</c> at
/// <c>ui_human_floor_changer</c>, where the client draws the button. Through a real server and a headless client: a
/// joined human's HUD holds the vertical floor changer, the replica has its entry, and a click on each half reaches the server.
/// </summary>
public class FloorChangerGameplayTests
{
    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    [Fact]
    public void A_joined_human_holds_the_floor_changer_and_the_client_receives_it_as_floor_change_v()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 1601, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var body = (mob_living_carbon_human)w.MobOf(alice);
        ReplicaWorld replica = alice.Session.Replica;
        int runtimes = w.World.RuntimeErrorCount;

        atom_movable_screen_floor_changer changer = In(w, () => body.hud_used.screen_objects[HUD_MOB_FLOOR_CHANGER] as atom_movable_screen_floor_changer);
        Assert.IsType<atom_movable_screen_floor_changer_vertical>(changer);
        Assert.Equal(ui_human_floor_changer, In(w, () => Dm.str(changer.screen_loc)));

        ScreenEntry entry = replica.Screen.Values.Single(e => e.Id == changer.dm_id);
        Assert.Equal(ui_human_floor_changer, entry.ScreenLoc);
        Assert.Equal(HudGroup.Static, entry.Group);
        Assert.Equal("floor_change_v", CrewOutfitTests.Icons(replica, entry.Appearance).Single(i => i.State.StartsWith("floor_change")).State);
        Assert.Single(replica.Screen.Values, e => CrewOutfitTests.Icons(replica, e.Appearance).Any(i => i.State == "floor_change_v"));

        // a click on its upper half and on its lower half: the server takes both (a one-level room has nowhere to climb, tg says so) and runs clean
        foreach (byte iconY in new byte[] { 24, 8 })
        {
            Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Screen, changer.dm_id, 0, 0, 0, 16, iconY), ClickButton.Left, ClickModifiers.None));
            w.Run(10);
        }
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }
}
