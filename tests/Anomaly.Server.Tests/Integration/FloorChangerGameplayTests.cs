using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The cyborg's floor changer through the real server on the two-level fixture (tests/fixtures/maps/t2/multiz): a player made a
/// cyborg stands on a ladder with another above it; a click on the right half of the changer on her HUD climbs up, one on its left
/// half climbs back down (screen_objects.dm:423, the ladder's use from mob/up and mob/down, mob_movement.dm:534 and :557). A joined human's
/// HUD holds the vertical floor changer (human.dm:12), sent as <c>floor_change_v</c> at <c>ui_human_floor_changer</c>.
/// </summary>
public class FloorChangerGameplayTests
{
    private const int Second = 20;

    private static string Fixture()
    {
        for (string dir = AppContext.BaseDirectory; dir != null; dir = Path.GetDirectoryName(dir))
        {
            string candidate = Path.Combine(dir, "tests", "fixtures", "maps", "t2", "multiz");
            if (Directory.Exists(candidate)) return candidate;
        }
        throw new InvalidOperationException("tests/fixtures/maps/t2/multiz not found");
    }

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    [Fact]
    public void A_cyborg_climbs_a_ladder_up_and_down_from_her_floor_changer()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19203, TimeoutSteps = 400 }, MapJoinTests.MapConfig("multiz", Fixture()), strict: false);
        RealHeadlessWorld.Player p = w.Join("Climber");
        var human = (mob_living_carbon_human)w.MobOf(p);
        var borg = In(w, () => (mob_living_silicon_robot)Waiting.NoSleep(human.Robotize()));
        w.Run(2 * Second);
        Assert.Same(borg, w.MobOf(p));
        using (w.World.Enter())
        {
            Dm.@new<obj_structure_ladder>(locate(2, 2, 1));
            Dm.@new<obj_structure_ladder>(locate(2, 2, 2));
            Waiting.NoSleep(borg.forceMove(locate(2, 2, 1)));
        }
        w.Run(Second);

        long changer = In(w, () => ((atom)borg.hud_used.screen_objects[HUD_MOB_FLOOR_CHANGER]).dm_id);
        Assert.True(In(w, () => Dm.@in(borg.hud_used.screen_objects[HUD_MOB_FLOOR_CHANGER], borg.client.screen)), "the changer is on her screen");
        // the cyborg's changer is tg's wide one: icon-x past the middle is up
        Assert.True(p.Session.Click(new ClickTarget(TargetKind.Screen, changer, 0, 0, 0, 24, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(4 * Second);
        Assert.Equal(2, In(w, () => (int)Dm.num(borg.z)));

        Assert.True(p.Session.Click(new ClickTarget(TargetKind.Screen, changer, 0, 0, 0, 8, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(4 * Second);
        Assert.Equal(1, In(w, () => (int)Dm.num(borg.z)));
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
