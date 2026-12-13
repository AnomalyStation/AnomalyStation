using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.Tg.Boot;
using Anomaly.Core.Tests.Tg.M3Maps.T2;
using Anomaly.Core.Tg;
using Xunit;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.MultiZ;

/// <summary>
/// tg's floor changer (screen_objects.dm:415-457), added to every human's HUD (human.dm:12), on the multi-z fixture (two linked levels, a
/// ladder pair at (2, 2)): the human HUD holds the vertical changer at tg's place, its upper half (icon y above 16) climbs the ladder under the
/// human and its lower half climbs down (<c>up()</c> and <c>down()</c>), the horizontal changer reads the icon x, and a click from another
/// mob is ignored. A right click (look up and look down in tg) only says the vertical camera is unavailable (DV793).
/// </summary>
public class FloorChangerTests
{
    private static World Boot(out TgTestWorld.Log log) => T2Maps.Boot("multiz", out log);

    // the changer of a HUD made for the human, as a joined player's: the hud needs no client to be built
    private static atom_movable_screen_floor_changer ChangerOf(mob_living_carbon_human who)
    {
        datum_hud hud = Waiting.NoSleep(Dm.new_async(typeof(datum_hud_human), who)) as datum_hud;
        who.hud_used = hud;
        return hud.screen_objects[HUD_MOB_FLOOR_CHANGER] as atom_movable_screen_floor_changer;
    }

    private static void Click(World world, mob user, atom_movable_screen_floor_changer changer, string @params)
    {
        object caller = world.usr;
        world.usr = user;
        try { Waiting.NoSleep(changer.Click(null, null, @params)); }
        finally { world.usr = caller; }
    }

    [Fact]
    public void ATgHumansHudHoldsTheVerticalFloorChangerAtTgsPlace()
    {
        World world = Boot(out TgTestWorld.Log log);
        using (world.Enter())
        {
            mob_living_carbon_human bob = Dm.@new<mob_living_carbon_human>(locate(2, 3, 1));
            world.Step(2);
            atom_movable_screen_floor_changer changer = ChangerOf(bob);
            Assert.IsType<atom_movable_screen_floor_changer_vertical>(changer);
            Assert.Equal(ui_human_floor_changer, Dm.str(changer.screen_loc));
            Assert.Equal("floor_change_v", changer.icon_state);
            Assert.Equal(TRUE, Dm.num(changer.vertical));
            Assert.Same(bob, changer.get_mob());
            Assert.Empty(log.Runtimes);
        }
    }

    [Fact]
    public void ItsUpperHalfClimbsTheLadderUnderTheHumanAndItsLowerHalfClimbsDown()
    {
        World world = Boot(out TgTestWorld.Log log);
        using (world.Enter())
        {
            Dm.@new<obj_structure_ladder>(locate(2, 2, 1));
            Dm.@new<obj_structure_ladder>(locate(2, 2, 2));
            mob_living_carbon_human bob = Dm.@new<mob_living_carbon_human>(locate(2, 2, 1));
            world.Step(2);
            atom_movable_screen_floor_changer changer = ChangerOf(bob);

            Click(world, bob, changer, "icon-x=16;icon-y=8;left=1;button=left"); // the lower half on the lowest level: no way down
            world.Step(25);
            Assert.Same(locate(2, 2, 1), bob.loc);

            Click(world, bob, changer, "icon-x=16;icon-y=24;left=1;button=left"); // the upper half: up()
            world.Step(25);
            Assert.Same(locate(2, 2, 2), bob.loc);

            Click(world, bob, changer, "icon-x=16;icon-y=24;left=1;button=left"); // the upper half on the top level: no way up
            world.Step(25);
            Assert.Same(locate(2, 2, 2), bob.loc);

            Click(world, bob, changer, "icon-x=16;icon-y=8;left=1;button=left"); // the lower half: down()
            world.Step(25);
            Assert.Same(locate(2, 2, 1), bob.loc);
            Assert.Empty(log.Runtimes);
        }
    }

    [Fact]
    public void TheHorizontalChangerReadsTheIconXAndAnotherMobsClickIsIgnored()
    {
        World world = Boot(out TgTestWorld.Log log);
        using (world.Enter())
        {
            Dm.@new<obj_structure_ladder>(locate(2, 2, 1));
            Dm.@new<obj_structure_ladder>(locate(2, 2, 2));
            mob_living_carbon_human bob = Dm.@new<mob_living_carbon_human>(locate(2, 2, 1));
            mob_living_carbon_human eve = Dm.@new<mob_living_carbon_human>(locate(3, 3, 1));
            world.Step(2);
            atom_movable_screen_floor_changer changer = ChangerOf(bob);

            Click(world, eve, changer, "icon-x=16;icon-y=24;left=1;button=left"); // usr is not the HUD's mob
            world.Step(25);
            Assert.Same(locate(2, 2, 1), bob.loc);
            Assert.Same(locate(3, 3, 1), eve.loc);

            changer.vertical = FALSE; // tg's horizontal changer (the ghost's and the borg's): the right half is up
            Click(world, bob, changer, "icon-x=8;icon-y=24;left=1;button=left"); // its left half: down, and there is none
            world.Step(25);
            Assert.Same(locate(2, 2, 1), bob.loc);
            Click(world, bob, changer, "icon-x=24;icon-y=8;left=1;button=left");
            world.Step(25);
            Assert.Same(locate(2, 2, 2), bob.loc);
            Assert.Empty(log.Runtimes);
        }
    }

    // DV793: tg's right click looks up and down; the vertical camera is unavailable, so a right click only says so and does not climb
    [Fact]
    public void ARightClickDoesNotClimbAndDoesNotThrow()
    {
        World world = Boot(out TgTestWorld.Log log);
        using (world.Enter())
        {
            Dm.@new<obj_structure_ladder>(locate(2, 2, 1));
            Dm.@new<obj_structure_ladder>(locate(2, 2, 2));
            mob_living_carbon_human bob = Dm.@new<mob_living_carbon_human>(locate(2, 2, 1));
            world.Step(2);
            atom_movable_screen_floor_changer changer = ChangerOf(bob);

            Click(world, bob, changer, "icon-x=16;icon-y=24;right=1;button=right");
            world.Step(25);
            Assert.Same(locate(2, 2, 1), bob.loc);
            Click(world, bob, changer, "icon-x=16;icon-y=8;right=1;button=right");
            world.Step(25);
            Assert.Same(locate(2, 2, 1), bob.loc);
            Assert.Empty(log.Runtimes);
        }
    }
}
