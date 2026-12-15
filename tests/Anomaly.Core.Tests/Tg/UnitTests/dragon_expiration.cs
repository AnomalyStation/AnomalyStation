// Translated from tgstation (snapshot 1d99bd7f): code/modules/unit_tests/dragon_expiration.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.UnitTests;

// ADAPTED: tg runs it on the unit test map; the room is the toy room (TgToyRoom.Install), with NotTranslatedThrows on.

/// Setup of the dragon's tests: the toy room, the strict world.
public abstract class DragonUnitTest : TgUnitTest
{
    public override void New()
    {
        base.New();
        TgToyRoom.Install(this);
        DmWorldState.Of(world_under_test).NotTranslatedThrows = true;
    }
}

/// Unit test for the contents barfer element
// tg: code/modules/unit_tests/dragon_expiration.dm:2 (/datum/unit_test/contents_barfer; class named by rules 2.3)
public sealed class datum_unit_test_contents_barfer : DragonUnitTest
{
    // tg: code/modules/unit_tests/dragon_expiration.dm:4
    public override async DmTask Run()
    {
        mob_living_basic_space_dragon dragon_time = allocate<mob_living_basic_space_dragon>();
        mob_living_carbon_human to_be_consumed = allocate<mob_living_carbon_human_consistent>();
        await to_be_consumed.adjust_fire_stacks(5);
        to_be_consumed.ignite_mob();
        TEST_ASSERT(Dm.truthy(await dragon_time.eat(to_be_consumed)), "The space dragon failed to consume the dummy!");
        TEST_ASSERT(!Dm.truthy(to_be_consumed.has_status_effect(typeof(datum_status_effect_fire_handler_fire_stacks))), "The space dragon failed to extinguish the dummy!");
        TEST_ASSERT_EQUAL(to_be_consumed.loc, dragon_time, "The dummy's location, after being successfuly consumed, was not within the space dragon's contents!");
        await dragon_time.death();
        TEST_ASSERT(isturf(to_be_consumed.loc), "After dying, the space dragon did not eject the consumed dummy content barfer element.");
    }
}

// tg: code/modules/unit_tests/dragon_expiration.dm:16 (/datum/unit_test/space_dragon_expiration) is ported as
// SpaceDragonTests.Tgs_expiration_test_its_rift_timer_running_out_deletes_it_but_not_the_mob_it_ate: its antagonist's hud reads
// the Master's runlevel, which only the booted room has.
