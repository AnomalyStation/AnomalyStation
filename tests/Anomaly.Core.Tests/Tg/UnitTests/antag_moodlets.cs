// Translated from tgstation (snapshot 1d99bd7f): code/modules/unit_tests/antag_moodlets.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tests.Tools;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.UnitTests;

// ADAPTED: tg runs it beside the loaded station under a running Master. The unit test harness's toy room has no Master (the
// antagonist hud reads its runlevel, antag_hud.dm:62) and no station, so the test runs in a booted room whose area stands in for
// the station (the heretic's influences are placed there). TEST_ASSERT is Assert.True with tg's message.

// tg: code/modules/unit_tests/antag_moodlets.dm:7 (/datum/unit_test/antag_moodlets; class named by rules 2.3)
public sealed class datum_unit_test_antag_moodlets
{
    // tg: code/modules/unit_tests/antag_moodlets.dm:1-5  #define HERETIC_MOODLET_PRESENT (1<<0), TRAITOR_MOODLET_PRESENT (1<<1)
    private const int HERETIC_MOODLET_PRESENT = 1 << 0;
    private const int TRAITOR_MOODLET_PRESENT = 1 << 1;

    private static bool HAS_HERETIC_MOODLET(int result) => (result & HERETIC_MOODLET_PRESENT) != 0;
    private static bool HAS_TRAITOR_MOODLET(int result) => (result & TRAITOR_MOODLET_PRESENT) != 0;

    // Saving the typepaths for each type of moodlet we give out here, for ease of access
    private Type heretic_moodlet;
    private Type traitor_moodlet;

    // tg: code/modules/unit_tests/antag_moodlets.dm:12
    [Fact]
    public void RunUnitTest()
    {
        var r = new AudioRoom(9, 9, seed: 19543);
        r.In(() =>
        {
            TgStrings.Mount(DmWorldState.Of(r.World).Files, TgClone.Root, new[] { "strings/" + HERETIC_INFLUENCE_FILE });
            GLOB.the_station_areas = Dm.list(((area)get_area(locate(4, 4, 1))).type);
            // tg's unit test build never loads the shadow realm (#ifndef UNIT_TESTS in the sacrifice knowledge's on_research)
            datum_heretic_knowledge_hunt_and_sacrifice.heretic_level_generated = TRUE;
        });
        mob_living_carbon_human bad_man = r.In(() => Dm.@new<mob_living_carbon_human_consistent>(locate(4, 4, 1)));
        r.Step(2);

        Type antag_heretic = typeof(datum_antagonist_heretic);
        Type antag_traitor = typeof(datum_antagonist_traitor);
        heretic_moodlet = Dm.initial(antag_heretic, (datum_antagonist p) => p.antag_moodlet) as Type;
        traitor_moodlet = Dm.initial(antag_traitor, (datum_antagonist p) => p.antag_moodlet) as Type;
        Assert.True(heretic_moodlet != traitor_moodlet, "Antag moodlets test was ran with two identical moodlets, they should be different types.");

        r.In(() =>
        {
            Waiting.NoSleep(bad_man.mind_initialize());
            Waiting.NoSleep(bad_man.mind.add_antag_datum(antag_heretic));
        });

        DmList mob_mood_list = bad_man.mob_mood.mood_events;
        int result;

        // Check for heretic moodlet
        result = r.In(() => check_moodlets(mob_mood_list));
        Assert.True(HAS_HERETIC_MOODLET(result), "Upon becoming a heretic, the dummy had no heretic antag moodlet.");
        Assert.True(!HAS_TRAITOR_MOODLET(result), "Upon becoming a heretic, the dummy had a tratior antag moodlet when it shouldn't have.");

        // Check for heretic and traitor moodlet
        r.In(() => Waiting.NoSleep(bad_man.mind.add_antag_datum(antag_traitor)));
        result = r.In(() => check_moodlets(mob_mood_list));
        Assert.True(HAS_HERETIC_MOODLET(result), "Upon becoming a traitor-heretic, the dummy had no heretic antag moodlet.");
        Assert.True(HAS_TRAITOR_MOODLET(result), "Upon becoming a traitor-heretic, the dummy had no traitor antag moodlet.");

        // Remove heretic, we should still have the traitor moodlet
        r.In(() => Waiting.NoSleep(bad_man.mind.remove_antag_datum(antag_heretic)));
        result = r.In(() => check_moodlets(mob_mood_list));
        Assert.True(!HAS_HERETIC_MOODLET(result), "Upon losing heretic, the dummy had the heretic antag moodlet still.");
        Assert.True(HAS_TRAITOR_MOODLET(result), "Upon losing heretic, the dummy also lost their traitor antag moodlet, when it should have remained.");

        // Remove traitor, nothing left
        r.In(() => Waiting.NoSleep(bad_man.mind.remove_antag_datum(antag_traitor)));
        result = r.In(() => check_moodlets(mob_mood_list));
        Assert.True(!HAS_HERETIC_MOODLET(result), "After removing all antag datums, the dummy still had their heretic moodlet.");
        Assert.True(!HAS_TRAITOR_MOODLET(result), "After removing all antag datums, the dummy still had their traitor moodlet.");
        r.AssertNoRuntimes();
    }

    // tg: code/modules/unit_tests/antag_moodlets.dm:50
    private int check_moodlets(DmList in_mood_list)
    {
        int results = NONE;
        foreach (object category in Dm.each<object>(in_mood_list))
        {
            object moodie = in_mood_list[category];
            if (Dm.istype(moodie, heretic_moodlet))
                results |= HERETIC_MOODLET_PRESENT;
            if (Dm.istype(moodie, traitor_moodlet))
                results |= TRAITOR_MOODLET_PRESENT;
        }

        return results;
    }
}
