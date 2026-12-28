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
/// DV1700: the port's folding stepladder on the multi-z fixture (tests/fixtures/maps/t2/multiz.dmm: two linked levels, a 3 x 3 room on
/// each from (2, 2) to (4, 4), open space at (3, 3, 2) over the middle of the lower room).
/// </summary>
public class StepladderTests
{
    private static World Boot(out TgTestWorld.Log log) => T2Maps.Boot("multiz", out log);

    [Fact]
    public void TheStepladderIsCarriedInBothHandsAndUnfoldsOnTheTileAhead()
    {
        World world = Boot(out TgTestWorld.Log log);
        using (world.Enter())
        {
            mob_living_carbon_human bob = Dm.@new<mob_living_carbon_human>(locate(3, 2, 1));
            var tool = Dm.@new<obj_item_wrench>(locate(3, 2, 1));
            var folded = Dm.@new<obj_item_stepladder>(locate(3, 2, 1));
            world.Step(2);

            // one hand taken: it cannot be held (twohanded.dm wield drops it)
            Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_hands(tool))));
            Waiting.NoSleep(bob.put_in_hands(folded));
            world.Step(2);
            Assert.False(Dm.truthy(bob.is_holding(folded)));
            Waiting.NoSleep(bob.dropItemToGround(tool));

            Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_hands(folded))));
            Assert.IsType<obj_item_offhand>(bob.get_inactive_held_item());

            Waiting.NoSleep(bob.setDir(NORTH));
            Waiting.NoSleep(folded.attack_self(bob));
            world.Step(15);
            obj_structure_stepladder ladder = Dm.locate<obj_structure_stepladder>(locate(3, 3, 1));
            Assert.NotNull(ladder);
            Assert.True(QDELETED(folded));
            Assert.Null(bob.get_active_held_item());
            Assert.Null(bob.get_inactive_held_item());
            Assert.Equal(NORTH, Dm.num(ladder.dir));
            Assert.Equal(obj_structure_stepladder.state_unfolding, ladder.icon_state);
            world.Step(25);
            Assert.Equal(obj_structure_stepladder.state_open, ladder.icon_state);
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }

    [Fact]
    public void AClimbFromAStepSideTakesTwoSecondsToTheOpenSpaceAboveWhichHoldsTheClimber()
    {
        World world = Boot(out TgTestWorld.Log log);
        using (world.Enter())
        {
            var ladder = Dm.@new<obj_structure_stepladder>(locate(3, 3, 1));
            mob_living_carbon_human bob = Dm.@new<mob_living_carbon_human>(locate(3, 2, 1));
            mob_living_carbon_human sid = Dm.@new<mob_living_carbon_human>(locate(2, 3, 1));
            world.Step(25); // unfolded

            // from the side of its rails it cannot be climbed
            Waiting.Detach(ladder.climb_up(sid));
            world.Step(45);
            Assert.Same(locate(2, 3, 1), sid.loc);

            Waiting.Detach(ladder.climb_up(bob));
            world.Step(30);
            Assert.Same(locate(3, 2, 1), bob.loc); // still climbing
            world.Step(15);
            Assert.Same(locate(3, 3, 2), bob.loc);
            world.Step(40);
            Assert.Same(locate(3, 3, 2), bob.loc); // the platform holds him over the open space

            // down again, to the side he faces
            Waiting.NoSleep(bob.setDir(SOUTH));
            // the top reaches the ladder under its feet by a click's own reach test (IsReachableBy asks the mob's Adjacent, then the ladder's hook)
            Assert.True(Dm.truthy(Waiting.NoSleep(ladder.IsReachableBy(bob))));
            Waiting.Detach(bob.ClickOn(ladder, "icon-x=16;icon-y=16;left=1"));
            world.Step(45);
            Assert.Same(locate(3, 2, 1), bob.loc);

            // folded under a mob standing on it: he falls to the floor below
            Waiting.Detach(ladder.climb_up(bob));
            world.Step(45);
            Assert.Same(locate(3, 3, 2), bob.loc);
            // it does not turn under him
            float facing = Dm.num(ladder.dir);
            Waiting.NoSleep(sid.base_click_alt(ladder));
            world.Step(2);
            Assert.Equal(facing, Dm.num(ladder.dir));
            Waiting.NoSleep(ladder.fold(sid));
            world.Step(60);
            Assert.True(QDELETED(ladder));
            Assert.Same(locate(3, 3, 1), bob.loc);
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }

    // A lamp hanging on a tall room's upper wall is out of a hand's 3 metres from the floor two tiles off; from the stepladder's top it is in reach.
    [Fact]
    public void ALampOverOpenSpaceAboveIsReachedFromTheLaddersTopNotFromTheFloor()
    {
        World world = Boot(out TgTestWorld.Log log);
        using (world.Enter())
        {
            Waiting.NoSleep(locate(2, 3, 2).ChangeTurf(typeof(turf_open_openspace)));
            var lamp = Dm.@new<obj_machinery_light>(locate(2, 3, 2));
            var wrench = Dm.@new<obj_item_wrench>(locate(3, 4, 2)); // on the upper floor at the hole's edge
            mob_living_carbon_human bob = Dm.@new<mob_living_carbon_human>(locate(3, 3, 1));
            world.Step(2);
            Assert.True(Dm.truthy(Waiting.NoSleep(wrench.IsReachableBy(bob))));
            Waiting.NoSleep(bob.forceMove(locate(4, 3, 1)));
            Assert.False(Dm.truthy(Waiting.NoSleep(lamp.IsReachableBy(bob))));

            Waiting.NoSleep(bob.forceMove(locate(3, 2, 1)));
            var ladder = Dm.@new<obj_structure_stepladder>(locate(3, 3, 1));
            world.Step(25);
            Waiting.Detach(ladder.climb_up(bob));
            world.Step(45);
            Assert.Same(locate(3, 3, 2), bob.loc);
            Assert.True(Dm.truthy(Waiting.NoSleep(lamp.IsReachableBy(bob))));
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }

    [Fact]
    public void ASideClosedByAWindowIsNeitherClimbedFromNorLandedOn()
    {
        World world = Boot(out TgTestWorld.Log log);
        using (world.Enter())
        {
            var ladder = Dm.@new<obj_structure_stepladder>(locate(3, 3, 1));
            Dm.@new<obj_structure_window_reinforced_spawner_directional_south>(locate(3, 3, 1)); // closes the ladder's south side
            mob_living_carbon_human bob = Dm.@new<mob_living_carbon_human>(locate(3, 2, 1));
            mob_living_carbon_human sid = Dm.@new<mob_living_carbon_human>(locate(3, 4, 1));
            world.Step(25);

            Waiting.Detach(ladder.climb_up(bob));
            world.Step(45);
            Assert.Same(locate(3, 2, 1), bob.loc);

            Waiting.Detach(ladder.climb_up(sid));
            world.Step(45);
            Assert.Same(locate(3, 3, 2), sid.loc);
            Waiting.NoSleep(sid.setDir(SOUTH)); // faces the closed side: lands on the open one
            Waiting.Detach(ladder.climb_down(sid));
            world.Step(45);
            Assert.Same(locate(3, 4, 1), sid.loc);
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }

    [Fact]
    public void WithNoOpeningAboveItCannotBeClimbed()
    {
        World world = Boot(out TgTestWorld.Log log);
        using (world.Enter())
        {
            var ladder = Dm.@new<obj_structure_stepladder>(locate(2, 3, 1));
            mob_living_carbon_human bob = Dm.@new<mob_living_carbon_human>(locate(2, 2, 1));
            world.Step(25);
            Waiting.Detach(ladder.climb_up(bob));
            world.Step(45);
            Assert.Same(locate(2, 2, 1), bob.loc);
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }

    [Fact]
    public void FoldingTurnsItBackIntoTheItemWhichDropsToTheFloor()
    {
        World world = Boot(out TgTestWorld.Log log);
        using (world.Enter())
        {
            var ladder = Dm.@new<obj_structure_stepladder>(locate(3, 3, 1));
            mob_living_carbon_human bob = Dm.@new<mob_living_carbon_human>(locate(3, 2, 1));
            world.Step(25);
            Waiting.NoSleep(ladder.fold(bob));
            Assert.Equal(obj_structure_stepladder.state_folding, ladder.icon_state);
            world.Step(25);
            Assert.True(QDELETED(ladder));
            var folded = Dm.locate<obj_item_stepladder>(locate(3, 3, 1));
            Assert.NotNull(folded);
            world.Step(20);
            Assert.Same(locate(3, 3, 1), folded.loc);
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }
}
