using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.BloodWorm;

/// <summary>
/// The blood worms (antagonists/blood_worm/): their antagonist datum and team with the four objectives and the info window's data,
/// the three growth stages, the actions, the cocoons, and the hemoparasite tester.
/// </summary>
public class BloodWormTests
{
    private const int Second = 20; // ticks: tg's tick_lag is half a decisecond

    private static (AudioRoom R, mob_living_carbon_human Human, datum_mind Mind) Human(ulong seed)
    {
        var r = new AudioRoom(15, 11, seed: seed);
        Listen(r);
        r.Join(1, 9, "Witness"); // the visible messages reach players only
        var human = r.Dummy(5, 5);
        datum_mind mind = r.In(() => Dm.@new<datum_mind>("Host"));
        r.In(() => Waiting.NoSleep(mind.transfer_to(human)));
        return (r, human, mind);
    }

    [Fact]
    public void The_antagonist_forges_the_teams_objectives_and_marks_its_body()
    {
        var (r, human, mind) = Human(19970);
        r.In(() => Waiting.Detach(mind.add_antag_datum(typeof(datum_antagonist_blood_worm))));
        r.Step(Second);
        var antag = Assert.IsType<datum_antagonist_blood_worm>(r.In(() => mind.has_antag_datum(typeof(datum_antagonist_blood_worm))));
        Assert.False(antag.GetType().IsDefined(typeof(DmInertAttribute), false));
        Assert.Equal("AntagInfoBloodWorm", Dm.str(antag.ui_name));
        Assert.Same(antag.team, r.In(() => GLOB.blood_worm_team));
        Assert.Equal(4, r.In(() => Dm.each(antag.objectives).Count()));
        Assert.Equal(new[] { "KILL", "CONSUME", "MULTIPLY", "CONQUER" }, r.In(() => Dm.each<datum_objective>(antag.objectives).Select(o => Dm.str(o.name)).ToArray()));
        Assert.True(r.In(() => HAS_TRAIT(mind, TRAIT_UNCONVERTABLE)));
        Assert.True(r.In(() => HAS_TRAIT(human, TRAIT_APATHETIC) && HAS_TRAIT(human, TRAIT_FEARLESS)));
        Assert.Contains("blood_worm", r.In(() => Dm.each(human.faction).Select(Dm.str).ToList()));
        // the window's data: the objectives and the team's totals
        antag.team.blood_consumed_total = 1234.9f;
        antag.team.times_reproduced_total = 2;
        var data = Assert.IsType<DmList>(r.In(() => Waiting.NoSleep(antag.ui_static_data(human))));
        var team = Assert.IsType<DmList>(data["team"]);
        Assert.Equal(1234f, Dm.num(team["blood_consumed_total"]));
        Assert.Equal(2f, Dm.num(team["times_reproduced_total"]));
        r.In(() => Waiting.Detach(mind.remove_antag_datum(typeof(datum_antagonist_blood_worm))));
        r.Step(Second);
        Assert.False(r.In(() => HAS_TRAIT(mind, TRAIT_UNCONVERTABLE)));
        Assert.False(r.In(() => HAS_TRAIT(human, TRAIT_APATHETIC)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_objectives_roll_their_goals_and_are_met_by_the_teams_totals()
    {
        var (r, human, mind) = Human(19971);
        r.In(() => Waiting.Detach(mind.add_antag_datum(typeof(datum_antagonist_blood_worm))));
        r.Step(Second);
        var team = r.In(() => GLOB.blood_worm_team);
        var consume = r.In(() => Dm.each<datum_objective_blood_worm_consume>(team.objectives).Single());
        var multiply = r.In(() => Dm.each<datum_objective_blood_worm_multiply>(team.objectives).Single());
        var conquer = r.In(() => Dm.each<datum_objective_blood_worm_conquer>(team.objectives).Single());
        var kill = r.In(() => Dm.each<datum_objective_blood_worm_kill>(team.objectives).Single());
        Assert.InRange(consume.blood_required, 2000f, 3000f);
        Assert.Equal(0f, consume.blood_required % 100);
        Assert.Contains(Dm.str(consume.blood_required), Dm.str(consume.explanation_text));
        Assert.InRange(multiply.times_required, 2f, 3f);
        Assert.InRange(conquer.worms_required, 3f, 4f);
        Assert.Same(team, consume.get_blood_worm_team());

        Assert.False(Dm.truthy(r.In(() => consume.check_completion())));
        team.blood_consumed_total = consume.blood_required;
        Assert.True(Dm.truthy(r.In(() => consume.check_completion())));
        Assert.False(Dm.truthy(r.In(() => multiply.check_completion())));
        team.times_reproduced_total = multiply.times_required;
        Assert.True(Dm.truthy(r.In(() => multiply.check_completion())));
        // nobody of command is on the shuttle, nobody of the team escaped
        Assert.True(Dm.truthy(r.In(() => kill.check_completion())));
        Assert.False(Dm.truthy(r.In(() => conquer.check_completion())));
        Assert.False(Dm.truthy(r.In(() => team.did_we_win())));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_team_counts_the_blood_its_members_eat_and_the_times_they_reproduce()
    {
        var (r, human, mind) = Human(19972);
        r.In(() => Waiting.Detach(mind.add_antag_datum(typeof(datum_antagonist_blood_worm))));
        r.Step(Second);
        var team = r.In(() => GLOB.blood_worm_team);
        Assert.Contains(mind, r.In(() => Dm.each<datum_mind>(team.members).ToList()));
        r.In(() => human._SendSignal(COMSIG_BLOOD_WORM_CONSUMED_BLOOD, Dm.list(human, 100f, 30f, 130f)));
        r.In(() => human._SendSignal(COMSIG_BLOOD_WORM_REPRODUCED, Dm.list(human)));
        Assert.Equal(100f, team.blood_consumed_total);
        Assert.Equal(1f, team.times_reproduced_total);
        // the mind moves to another body: the signals follow it
        var other = r.Dummy(7, 5);
        r.In(() => Waiting.NoSleep(mind.transfer_to(other)));
        Assert.Null(r.In(() => human._listen_lookup?[COMSIG_BLOOD_WORM_REPRODUCED]));
        r.In(() => other._SendSignal(COMSIG_BLOOD_WORM_REPRODUCED, Dm.list(other)));
        Assert.Equal(2f, team.times_reproduced_total);
        var report = Dm.str(r.In(() => team.roundend_report()));
        Assert.Contains("Their collective goals:", report);
        Assert.Contains("have failed!", report);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_tester_jabs_a_human_and_reports_a_host_after_three_seconds()
    {
        var (r, human, mind) = Human(19973);
        var medic = r.Dummy(6, 5);
        var host = r.Dummy(7, 5);
        r.In(() => ADD_TRAIT(host, TRAIT_BLOOD_WORM_HOST, "test"));
        var tester = Place<obj_item_blood_worm_tester>(r, 6, 6);
        Assert.False(r.In(() => InertSeam.IsInert(tester)));
        Assert.Contains("loaded for a single use", Dm.str(tester.desc));
        float before = Dm.num(host.get_brute_loss());
        r.In(() => Waiting.NoSleep(tester.attack__proc(host, medic)));
        Assert.True(Dm.truthy(tester.spent));
        Assert.Equal("tester_spent", Dm.str(tester.icon_state));
        Assert.Contains("This one is spent.", Dm.str(tester.desc));
        Assert.InRange(Dm.num(host.get_brute_loss()) - before, 10f, 15f);
        // a second jab is refused
        float after = Dm.num(host.get_brute_loss());
        r.In(() => Waiting.NoSleep(tester.attack__proc(host, medic)));
        Assert.Equal(after, Dm.num(host.get_brute_loss()));
        r.Step(4 * Second);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Each_stage_has_its_health_actions_and_numbered_name()
    {
        var r = new AudioRoom(15, 11, seed: 19974);
        T Spawn<T>(int x) where T : mob_living_basic_blood_worm => r.In(() => Dm.@new<T>(locate(x, 5, 1)));
        var hatchling = Spawn<mob_living_basic_blood_worm_hatchling>(3);
        var juvenile = Spawn<mob_living_basic_blood_worm_juvenile>(5);
        var adult = Spawn<mob_living_basic_blood_worm_adult>(7);
        var adult_poly = Spawn<mob_living_basic_blood_worm_adult_polymorph>(9);
        foreach (var worm in new mob_living_basic_blood_worm[] { hatchling, juvenile, adult, adult_poly })
            Assert.False(worm.GetType().IsDefined(typeof(DmInertAttribute), false));
        Assert.Equal(new float[] { 80, 120, 180, 180 }, new[] { hatchling.maxHealth, juvenile.maxHealth, adult.maxHealth, adult_poly.maxHealth });
        Assert.Matches(@"^hatchling blood worm \(\d+\)$", Dm.str(hatchling.name));
        Assert.Matches(@"^adult blood worm \(\d+\)$", Dm.str(adult.name));
        Assert.Equal(Dm.str(hatchling.name), Dm.str(hatchling.real_name));
        // innate: [spit] leech invade cocoon; host: [spit] inject eject revive (the adult polymorph has no cocoon)
        Assert.Equal(new[] { 3, 4, 4, 3 }, new mob_living_basic_blood_worm[] { hatchling, juvenile, adult, adult_poly }.Select(w => Dm.each(w.innate_actions).Count()));
        Assert.Equal(new[] { 3, 4, 4, 4 }, new mob_living_basic_blood_worm[] { hatchling, juvenile, adult, adult_poly }.Select(w => Dm.each(w.host_actions).Count()));
        Assert.Null(hatchling.spit_act);
        Assert.NotNull(juvenile.spit_act);
        Assert.NotNull(adult.cocoon_act);
        Assert.Null(adult_poly.cocoon_act);
        Assert.True(r.In(() => HAS_TRAIT(hatchling, TRAIT_VENTCRAWLER_ALWAYS)));
        Assert.False(r.In(() => HAS_TRAIT(juvenile, TRAIT_VENTCRAWLER_ALWAYS)));
        Assert.True(r.In(() => HAS_TRAIT(adult, TRAIT_BLOOD_HUD)));
        // outside a host the worm regenerates its health
        r.In(() => Waiting.NoSleep(hatchling.adjust_brute_loss(40f)));
        float hurt = hatchling.health;
        Assert.True(hurt < 80);
        r.Step(5 * Second);
        Assert.True(hatchling.health > hurt);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Drinking_blood_counts_normal_and_synthetic_blood_with_the_synthetic_cap()
    {
        var r = new AudioRoom(15, 11, seed: 19975);
        var worm = r.In(() => Dm.@new<mob_living_basic_blood_worm_juvenile>(locate(5, 5, 1)));
        r.In(() => worm.consume_blood(100, 0.5f, should_heal: false));
        Assert.Equal(50f, worm.consumed_normal_blood, 3);
        Assert.Equal(35f, worm.consumed_synth_blood, 3); // 50 synthetic at 70% efficiency
        Assert.Equal(85f, worm.get_consumed_blood(), 3);
        r.In(() => worm.consume_blood(5000, 1, should_heal: false));
        Assert.Equal(worm.maximum_synth_blood, worm.consumed_synth_blood); // capped
        Assert.Contains("Total: 1050u", worm.get_info_desc());
        r.In(() => worm.reset_consumed_blood());
        Assert.Equal(0f, worm.get_consumed_blood());
        Assert.Equal("Worm Health: 100%", Dm.str(worm.get_info_title()));
        r.AssertNoRuntimes();
    }

    // The cocoon action asks a player for confirmation in its sizes' Activate; a test has no client, so it goes through the shared base.
    private sealed class CocoonUnderTest : datum_action_cooldown_mob_cooldown_blood_worm_cocoon
    {
        public override async DmTask<object> Activate(atom target = null) => await base.Activate(target);
    }

    private static mob_living_basic_blood_worm_hatchling Worm(AudioRoom r, datum_mind mind, int x = 5)
    {
        var worm = r.In(() => Dm.@new<mob_living_basic_blood_worm_hatchling>(locate(x, 5, 1)));
        r.In(() => Waiting.NoSleep(mind.transfer_to(worm)));
        return worm;
    }

    [Fact]
    public void The_cocoon_needs_the_blood_then_grows_a_worm_a_stage_older_and_splashes_the_bystanders()
    {
        var (r, human, mind) = Human(19976);
        var worm = Worm(r, mind, 8);
        var cocoon_action = r.In(() => Dm.@new<CocoonUnderTest>(worm));
        cocoon_action.cocoon_type = typeof(obj_structure_blood_worm_cocoon_hatchling);
        cocoon_action.new_worm_type = typeof(mob_living_basic_blood_worm_juvenile);
        cocoon_action.total_blood_required = 500;
        r.In(() => Waiting.NoSleep(cocoon_action.Grant(worm)));
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(cocoon_action.IsAvailable(1)))));
        Assert.False(typeof(obj_structure_blood_worm_cocoon_adult).IsDefined(typeof(DmInertAttribute), false));
        worm.consumed_normal_blood = 500;
        worm.id_number = 42;
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(cocoon_action.IsAvailable()))));
        r.In(() => Waiting.Detach(cocoon_action.Activate()));
        r.Step(4 * Second);
        Assert.Null(cocoon_action.cocoon); // still growing it
        r.Step(2 * Second);
        var cocoon = Assert.IsType<obj_structure_blood_worm_cocoon_hatchling>(cocoon_action.cocoon);
        Assert.Same(cocoon, worm.loc);
        Assert.True(r.In(() => HAS_TRAIT(worm, TRAIT_IMMOBILIZED)));
        Assert.Contains("can be broken", string.Join(" ", r.In(() => Dm.each(Waiting.NoSleep(cocoon.examine(human)) as DmList).Select(Dm.str))));
        r.Step(31 * Second);
        var grown = Assert.IsType<mob_living_basic_blood_worm_juvenile>(mind.current);
        Assert.Equal(42f, Dm.num(grown.id_number));
        Assert.Equal(500f, grown.consumed_normal_blood);
        Assert.True(Dm.truthy(grown.cocoon_act?.cooldown_time));
        r.AssertNoRuntimes();
        Assert.True(QDELETED(worm), "worm");
        Assert.True(QDELETED(cocoon), "cocoon");
        Assert.True(Dm.num(human.get_fire_loss()) >= 30, "the bystander in view is burned by the splash");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Breaking_the_cocoon_lets_the_worm_out_with_a_short_cooldown()
    {
        var (r, human, mind) = Human(19977);
        var worm = Worm(r, mind, 8);
        var cocoon_action = r.In(() => Dm.@new<CocoonUnderTest>(worm));
        cocoon_action.cocoon_type = typeof(obj_structure_blood_worm_cocoon_juvenile);
        cocoon_action.new_worm_type = typeof(mob_living_basic_blood_worm_adult);
        r.In(() => Waiting.NoSleep(cocoon_action.Grant(worm)));
        r.In(() => Waiting.Detach(cocoon_action.Activate()));
        r.Step(6 * Second);
        var cocoon = cocoon_action.cocoon;
        Assert.NotNull(cocoon);
        r.In(() => qdel(cocoon));
        r.Step(Second);
        Assert.Null(cocoon_action.cocoon);
        Assert.IsAssignableFrom<turf>(worm.loc);
        Assert.False(r.In(() => HAS_TRAIT(worm, TRAIT_IMMOBILIZED)));
        Assert.False(QDELETED(worm));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Invading_needs_a_dead_body_with_blood_and_enough_of_it_for_the_worm_to_control()
    {
        var (r, human, mind) = Human(19978);
        var worm = r.In(() => Dm.@new<mob_living_basic_blood_worm_hatchling>(locate(6, 5, 1)));
        Assert.False(worm.invade_action.invade_check(worm, human)); // alive
        r.In(() => Waiting.NoSleep(human.death()));
        Assert.True(worm.invade_action.invade_check(worm, human));
        r.In(() => human.adjust_blood_volume(-1000));
        r.In(() => Waiting.NoSleep(worm.adjust_brute_loss(75f))); // a weak worm and an empty body: too little blood to control
        Assert.False(worm.invade_action.invade_check(worm, human)); // not enough blood left
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Leeching_a_blood_pack_drinks_it_and_injecting_heals_the_host_for_the_worms_health()
    {
        var (r, human, mind) = Human(19979);
        var worm = r.In(() => Dm.@new<mob_living_basic_blood_worm_juvenile>(locate(6, 5, 1)));
        var pack = r.In(() => Dm.@new<obj_item_reagent_containers_blood>(locate(7, 5, 1)));
        r.In(() => Waiting.NoSleep(((datum_reagents)pack.reagents).add_reagent(typeof(datum_reagent_blood), 150)));
        float before = ((datum_reagents)pack.reagents).total_volume;
        r.In(() => Waiting.Detach(worm.leech_act.Activate(pack)));
        r.Step(6 * Second);
        Assert.True(((datum_reagents)pack.reagents).total_volume < before);
        Assert.True(worm.consumed_normal_blood + worm.consumed_synth_blood > 0);

        // inject: the worm's health pays, the host's brute damage goes down
        worm.host = human;
        r.In(() => Waiting.NoSleep(human.adjust_brute_loss(60f)));
        float hurt = Dm.num(human.get_brute_loss());
        float worm_health = worm.get_worm_health();
        r.In(() => Waiting.Detach(worm.transfuse_act.Activate(worm)));
        r.Step(5 * Second);
        Assert.True(Dm.num(human.get_brute_loss()) < hurt);
        Assert.True(worm.get_worm_health() < worm_health);
        worm.host = null;
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Spitting_costs_health_and_flies_a_corrosive_projectile()
    {
        var (r, human, mind) = Human(19980);
        var worm = r.In(() => Dm.@new<mob_living_basic_blood_worm_juvenile>(locate(2, 5, 1)));
        float health = worm.health;
        r.In(() => Waiting.Detach(worm.spit_act.fire_normal(worm, Dm.list(), human)));
        r.Step(3 * Second);
        Assert.True(Dm.num(human.get_fire_loss()) > 0 || worm.health < health);
        r.AssertNoRuntimes();
    }

    private static (AudioRoom R, mob_living_carbon_human Human, mob_living_basic_blood_worm Worm, datum_mind WormMind) WormAndCorpse(ulong seed)
    {
        var (r, human, _) = Human(seed);
        var worm = r.In(() => Dm.@new<mob_living_basic_blood_worm_juvenile>(locate(6, 5, 1)));
        datum_mind worm_mind = r.In(() => Dm.@new<datum_mind>("Worm"));
        r.In(() => Waiting.NoSleep(worm_mind.transfer_to(worm)));
        r.In(() => Waiting.NoSleep(human.death()));
        return (r, human, worm, worm_mind);
    }

    [Fact]
    public void A_worm_enters_a_corpse_and_leaves_it_and_the_body_is_left_dead_and_bloodless()
    {
        var (r, human, worm, worm_mind) = WormAndCorpse(19985);
        r.In(() => worm.enter_host(human));
        Assert.Same(human, worm.host);
        Assert.Same(human, worm.loc);
        Assert.True(r.In(() => HAS_TRAIT(human, TRAIT_BLOOD_WORM_HOST)));
        Assert.True(r.In(() => HAS_TRAIT(worm, TRAIT_INCAPACITATED)));
        Assert.NotNull(r.In(() => human.alerts[ALERT_BLOODWORM_INFO]));
        // a dead host is not possessed: the worm keeps its mind and its innate actions are swapped for the host ones
        Assert.False(Dm.truthy(worm.is_possessing_host));
        Assert.Same(worm, worm_mind.current);
        Assert.Null(worm.invade_action.owner);
        Assert.Same(worm, worm.eject_action.owner);
        // the worm's health is the host's blood
        Assert.True(Dm.num(human.get_blood_volume()) > 0);

        r.In(() => worm.leave_host());
        Assert.Null(worm.host);
        Assert.NotSame(human, worm.loc);
        Assert.False(r.In(() => HAS_TRAIT(human, TRAIT_BLOOD_WORM_HOST)));
        Assert.Equal(0f, Dm.num(human.get_blood_volume()));
        Assert.Equal(DEAD, human.stat);
        Assert.Same(worm, worm.invade_action.owner);
        Assert.Null(worm.eject_action.owner);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Reviving_the_host_moves_the_worms_mind_into_it_and_its_death_moves_the_mind_back()
    {
        var (r, human, worm, worm_mind) = WormAndCorpse(19986);
        datum_mind host_mind = human.mind;
        r.In(() => worm.enter_host(human));
        r.In(() => Waiting.NoSleep(human.revive(ADMIN_HEAL_ALL)));
        r.Step(Second);
        Assert.NotEqual(DEAD, human.stat);
        Assert.True(Dm.truthy(worm.is_possessing_host));
        Assert.Same(human, worm_mind.current);
        // the body's own mind waits in the backseat mob
        Assert.NotNull(worm.backseat);
        Assert.Same(worm.backseat, host_mind.current);
        Assert.True(Dm.truthy(r.In(() => human.has_language(typeof(datum_language_wormspeak)))));
        Assert.Same(human, worm.eject_action.owner);

        r.In(() => Waiting.NoSleep(human.death()));
        r.Step(Second);
        Assert.False(Dm.truthy(worm.is_possessing_host));
        Assert.Same(worm, worm_mind.current);
        Assert.Same(human, host_mind.current);
        Assert.Null(worm.backseat);
        Assert.Same(worm, worm.eject_action.owner);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_host_with_no_blood_left_throws_the_worm_out_and_deleting_the_host_deletes_the_worm()
    {
        var (r, human, worm, _) = WormAndCorpse(19987);
        r.In(() => worm.enter_host(human));
        r.In(() => human.set_blood_volume(1)); // below the worm's eject threshold: its next process throws it out
        r.Step(Second);
        Assert.Null(worm.host);
        Assert.NotSame(human, worm.loc);

        var (r2, human2, worm2, _) = WormAndCorpse(19988);
        r2.In(() => worm2.enter_host(human2));
        r2.In(() => qdel(human2));
        r2.Step(Second);
        Assert.True(r2.In(() => QDELETED(worm2)));
        r.AssertNoRuntimes();
        r2.AssertNoRuntimes();
    }

    [Fact]
    public void Entering_a_host_raises_the_blood_display_and_leaving_it_makes_the_worm_helpless_for_a_moment()
    {
        var r = new AudioRoom(15, 11, seed: 19989);
        Listen(r);
        var human = r.Join(5, 5, "Hosty"); // a player's body has a HUD
        var worm = r.In(() => Dm.@new<mob_living_basic_blood_worm_juvenile>(locate(6, 5, 1)));
        r.In(() => Waiting.NoSleep(human.death()));
        r.In(() => worm.enter_host(human, silent: true, gain_progress: false));
        Assert.Equal(0f, worm.consumed_normal_blood); // a silent entry gains no growth
        Assert.NotNull(r.In(() => human.hud_used.screen_objects[HUD_MOB_BLOOD_LEVEL]));
        r.In(() => worm.leave_host());
        Assert.True(r.In(() => HAS_TRAIT(worm, TRAIT_INCAPACITATED) || Dm.truthy(worm.IsImmobilized())));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_changeling_host_expels_the_worm_that_is_riding_it()
    {
        var r = new AudioRoom(15, 11, seed: 19990);
        Listen(r);
        var human = r.Join(5, 5, "Hosty"); // a changeling's player: the body's client moves to the backseat mob
        var worm = r.In(() => Dm.@new<mob_living_basic_blood_worm_juvenile>(locate(6, 5, 1)));
        r.In(() => Waiting.NoSleep(human.mind.add_antag_datum(typeof(datum_antagonist_changeling))));
        r.In(() => Waiting.NoSleep(human.death()));
        r.In(() => worm.enter_host(human));
        r.In(() => Waiting.NoSleep(human.revive(ADMIN_HEAL_ALL)));
        r.Step(Second);
        var backseat = worm.backseat;
        Assert.NotNull(backseat);
        Assert.NotNull(backseat.client); // the changeling's own client sits in the backseat so it can expel
        var expel = r.In(() => Dm.@new<datum_action_changeling_expel_worm>(backseat));
        r.In(() => Waiting.NoSleep(expel.Grant(backseat)));
        Assert.True(Dm.truthy(r.In(() => Waiting.NoSleep(expel.IsAvailable()))));
        r.In(() => Waiting.NoSleep(expel.Trigger(backseat, 0)));
        r.Step(Second);
        Assert.Null(worm.host);
        Assert.NotNull(human.client); // the changeling is back in its body
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_blood_worm_rulesets_are_live_with_tgs_weights_and_the_roundstart_one_hosts_a_hatchling()
    {
        var (r, human, _) = Human(19991);
        var mid = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_blood_worms>());
        var start = r.In(() => Dm.@new<datum_dynamic_ruleset_roundstart_blood_worm>());
        Assert.False(InertSeam.IsInertType(typeof(datum_dynamic_ruleset_midround_from_ghosts_blood_worms)));
        Assert.False(InertSeam.IsInertType(typeof(datum_dynamic_ruleset_roundstart_blood_worm)));
        Assert.Equal((2f, 20f, 1f, 2f), (Dm.num(mid.weight), Dm.num(mid.min_pop), Dm.num(mid.min_antag_cap), Dm.num(mid.max_antag_cap)));
        Assert.Equal((1f, 10f), (Dm.num(start.weight), Dm.num(start.min_pop)));

        datum_mind mind = human.mind;
        r.In(() => Waiting.NoSleep(start.assign_role(mind)));
        // the roundstart worm possesses its living host at once: the player's mind is in the body
        Assert.Same(human, mind.current);
        var worm = r.In(() => Dm.each<mob_living_basic_blood_worm_hatchling>(Dm.world).Single(w => w.host != null));
        Assert.Same(human, worm.host);
        Assert.True(Dm.truthy(worm.is_possessing_host));
        Assert.NotNull(r.In(() => mind.has_antag_datum(typeof(datum_antagonist_blood_worm_infestation))));
        r.AssertNoRuntimes();
    }
}
