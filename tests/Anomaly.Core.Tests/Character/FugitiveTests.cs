using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Character;

/// <summary>
/// The fugitives and their hunters (antagonists/fugitive/): the fugitive with its five backstories and their outfits, the invisible
/// man's camouflage implant; the hunters woken from their ships' pods with their outfits; the bluespace capture machine and the
/// psykers' cell, the bounty locator, the bounty trap, the psykerboost armour; the hunters' round end result; the "Fugitive"
/// midround ruleset.
/// </summary>
public class FugitiveTests
{
    /// A joined player made a fugitive of that backstory, as the ruleset's equip_fugitive makes it.
    private static (mob_living_carbon_human Body, datum_antagonist_fugitive Antag) Fugitive(AudioRoom r, int x, int y, string key, string backstory, datum_dynamic_ruleset_midround_from_ghosts_fugitives ruleset = null)
    {
        var body = r.Join(x, y, key);
        ruleset ??= r.In(() => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_fugitives>());
        var team = r.In(() => Dm.@new<datum_team_fugitive>());
        r.In(() => ruleset.fugitive_backstory = backstory);
        r.Command(() => Waiting.Detach(ruleset.equip_fugitive(body, team)));
        r.Step(Second);
        var antag = Assert.IsType<datum_antagonist_fugitive>(r.In(() => body.mind.has_antag_datum(typeof(datum_antagonist_fugitive))));
        return (body, antag);
    }

    [Fact]
    public void The_fugitives_types_are_live_and_the_ruleset_has_tg_numbers()
    {
        var r = new AudioRoom(9, 9, seed: 19950);
        foreach (Type t in new[]
        {
            typeof(datum_antagonist_fugitive), typeof(datum_antagonist_fugitive_hunter), typeof(datum_team_fugitive), typeof(datum_team_fugitive_hunters),
            typeof(datum_dynamic_ruleset_midround_from_ghosts_fugitives), typeof(obj_machinery_fugitive_capture_psyker), typeof(obj_machinery_fugitive_locator),
            typeof(obj_item_bountytrap), typeof(obj_structure_trap_stun_hunter), typeof(obj_item_clothing_suit_armor_reactive_psykerboost),
            typeof(obj_effect_mob_spawn_ghost_role_human_fugitive_mi13_chef), typeof(datum_outfit_psyker_captain), typeof(obj_item_implant_camouflage),
            typeof(obj_item_storage_belt_holster_psyker), typeof(obj_item_radio_headset_psyker_seer),
        })
            Assert.False(InertSeam.IsInertType(t), t.Name + " is inert");
        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_fugitives>());
        Assert.Equal(3f, Convert.ToSingle(ruleset.weight));
        Assert.Equal(20f, Convert.ToSingle(ruleset.min_pop));
        Assert.Equal(4f, Convert.ToSingle(ruleset.max_antag_cap));
        Assert.Equal(3f, Convert.ToSingle(ruleset.min_antag_cap));
        // the room has no maintenance to hide in: it cannot be picked
        Assert.False(Dm.truthy(r.In(() => ruleset.can_be_selected())));
        var holster = r.In(() => Dm.@new<obj_item_storage_belt_holster_psyker>(locate(2, 2, 1)));
        Assert.Equal(5f, holster.atom_storage.max_slots);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Each_backstory_greets_the_fugitive_and_dresses_it()
    {
        var r = new AudioRoom(13, 9, seed: 19951);
        Feed feed = Listen(r);
        var (prisoner, antag) = Fugitive(r, 2, 2, "Escapee", FUGITIVE_BACKSTORY_PRISONER);
        Assert.StartsWith("NTP #CC-0", Dm.str(prisoner.real_name));
        Assert.IsType<obj_item_clothing_under_rank_prisoner>(prisoner.w_uniform);
        Assert.IsType<datum_job_fugitive>(prisoner.mind.assigned_role);
        Assert.Contains("Avoid capture from the fugitive hunters.", r.In(() => Dm.each<datum_objective>(antag.objectives).Select(o => Dm.str(o.explanation_text)).ToList()));
        Assert.True(feed.Any("superjail"));

        var (waldo, _) = Fugitive(r, 4, 2, "Hiker", FUGITIVE_BACKSTORY_WALDO);
        Assert.Equal("Waldo", waldo.real_name);
        Assert.IsType<obj_item_clothing_head_waldo>(waldo.head);
        Assert.True(r.In(() => HAS_TRAIT(waldo.head, TRAIT_NODROP)));
        Assert.Contains(r.In(() => Dm.each<datum_action>(waldo.actions).ToList()), a => a is datum_action_cooldown_spell_aoe_knock);

        var (synth, _) = Fugitive(r, 6, 2, "Defect", FUGITIVE_BACKSTORY_SYNTH);
        Assert.IsType<obj_item_organ_eyes_robotic_glow>(r.In(() => synth.get_organ_slot(ORGAN_SLOT_EYES)));
        Assert.True(feed.Any("FREE THEM FREE THEM"));

        var (cultist, _) = Fugitive(r, 8, 2, "Faithful", FUGITIVE_BACKSTORY_CULTIST);
        Assert.IsType<obj_item_clothing_mask_gas_tiki_mask_yalp_elor>(cultist.wear_mask);

        var (invisible, _) = Fugitive(r, 10, 2, "Borrower", FUGITIVE_BACKSTORY_INVISIBLE);
        Assert.Contains(r.In(() => Dm.each<obj_item_implant>(invisible.implants).ToList()), i => i is obj_item_implant_camouflage);
        Assert.Equal(3, r.In(() => Dm.each<obj_item_reagent_containers_hypospray_medipen_invisibility>(invisible.back.contents).Count()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_camouflage_implant_fades_its_owner_to_35_alpha_and_back()
    {
        var r = new AudioRoom(9, 9, seed: 19952);
        var (man, _) = Fugitive(r, 4, 4, "Borrower", FUGITIVE_BACKSTORY_INVISIBLE);
        var action = r.In(() => Dm.each<datum_action>(man.actions).OfType<datum_action_item_action_camouflage>().Single());
        r.Command(() => Waiting.Detach(action.Trigger()));
        r.Step(2);
        Assert.Equal(35f, man.alpha);
        r.Command(() => Waiting.Detach(action.Trigger()));
        r.Step(2);
        Assert.Equal(255f, man.alpha);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_capture_machine_takes_a_dragged_fugitive_after_five_seconds_and_refuses_anyone_else()
    {
        var r = new AudioRoom(11, 9, seed: 19953);
        Feed feed = Listen(r);
        var machine = Place<obj_machinery_fugitive_capture>(r, 5, 5);
        var hunter = r.Join(4, 5, "Hunter");
        var crewman = r.Join(5, 4, "Crewman");
        var (fugitive, antag) = Fugitive(r, 6, 5, "Escapee", FUGITIVE_BACKSTORY_PRISONER);

        r.Command(() => Waiting.Detach(machine.mouse_drop_receive(crewman, hunter)));
        r.Step(2);
        Assert.True(feed.Any("This is not a wanted fugitive!"));
        Assert.NotSame(machine, crewman.loc);

        r.Command(() => Waiting.Detach(machine.mouse_drop_receive(fugitive, hunter)));
        r.Step(4 * Second);
        Assert.NotSame(machine, fugitive.loc);
        r.Step(2 * Second);
        Assert.Same(machine, fugitive.loc);
        Assert.Equal(1f, antag.is_captured);
        Assert.Null(fugitive.client);
        Assert.True(feed.Any("You have failed to avoid capture."));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_psyker_cell_sucks_in_a_fugitive_beside_it()
    {
        var r = new AudioRoom(11, 9, seed: 19954);
        var cell = Place<obj_machinery_fugitive_capture_psyker>(r, 5, 5);
        var bystander = r.Join(4, 5, "Bystander");
        var (fugitive, antag) = Fugitive(r, 6, 6, "Escapee", FUGITIVE_BACKSTORY_PRISONER);
        r.In(() => cell.process(1));
        r.Step(2);
        Assert.Same(cell, fugitive.loc);
        Assert.Equal(1f, antag.is_captured);
        Assert.NotSame(cell, bystander.loc);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_bounty_locator_names_a_living_free_fugitive_every_forty_seconds()
    {
        var r = new AudioRoom(11, 9, seed: 19955);
        Feed feed = Listen(r);
        var locator = Place<obj_machinery_fugitive_locator>(r, 5, 5);
        var hunter = r.Join(4, 5, "Hunter");
        r.Command(() => Waiting.Detach(locator.interact(hunter)));
        r.Step(Second);
        Assert.True(feed.Any("No bounty targets detected."));
        r.Step(41 * Second);
        var (fugitive, antag) = Fugitive(r, 8, 7, "Escapee", FUGITIVE_BACKSTORY_PRISONER);
        Assert.Same(fugitive, r.In(() => locator.locate_fugitive()));
        r.Command(() => Waiting.Detach(locator.interact(hunter)));
        r.Step(Second);
        Assert.True(feed.Any("Bounty Target Located. Bounty ID: " + fugitive.real_name));
        r.Command(() => Waiting.Detach(locator.interact(hunter)));
        r.Step(Second);
        Assert.True(feed.Any("balloon: locator recharging!"));
        r.In(() => antag.is_captured = TRUE);
        Assert.Null(r.In(() => locator.locate_fugitive()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_set_bounty_trap_only_snaps_on_a_fugitive_stuns_them_and_folds_back()
    {
        var r = new AudioRoom(11, 9, seed: 19956);
        var hunter = r.Join(3, 5, "Hunter");
        var crewman = r.Join(3, 3, "Crewman");
        var (fugitive, _) = Fugitive(r, 7, 5, "Escapee", FUGITIVE_BACKSTORY_PRISONER);
        var trap = r.In(() => Dm.@new<obj_item_bountytrap>(hunter.loc));
        Assert.Matches(@"^bounty trap #\d+$", trap.name);
        r.In(() => Waiting.NoSleep(hunter.put_in_hands(trap)));
        r.Command(() => Waiting.Detach(trap.attack_self(hunter)));
        r.Step(2);
        obj_structure_trap_stun_hunter set = trap.stored_trap;
        Assert.Same(hunter.loc, set.loc);
        Assert.Same(set, trap.loc);
        turf spot = r.In(() => get_turf(set));

        r.Command(() => Waiting.Detach(crewman.forceMove(spot)));
        r.Step(Second);
        Assert.Same(spot, set.loc);
        Assert.False(r.In(() => HAS_TRAIT(crewman, TRAIT_INCAPACITATED)));

        r.Command(() => Waiting.Detach(fugitive.forceMove(spot)));
        r.Step(Second);
        Assert.True(r.In(() => fugitive.IsParalyzed() != null && Dm.truthy(fugitive.IsParalyzed())));
        Assert.Same(spot, trap.loc);
        Assert.Same(trap, set.loc);
        Assert.NotEmpty(r.Sounds.Heard.Where(h => h.File == "sound/machines/ding.ogg"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_psykerboost_armour_resets_the_wearers_psychic_spells()
    {
        var r = new AudioRoom(9, 9, seed: 19957);
        var psyker = r.Join(4, 4, "Psyker");
        var armour = r.In(() => Dm.@new<obj_item_clothing_suit_armor_reactive_psykerboost>(psyker.loc));
        var spell = r.In(() => Dm.@new<datum_action_cooldown_spell_forcewall_psychic_wall>(psyker));
        r.In(() => Waiting.NoSleep(spell.Grant(psyker)));
        r.In(() => spell.StartCooldown());
        Assert.True(r.In(() => spell.next_use_time > world.time));
        r.In(() => Waiting.NoSleep(armour.reactive_activation(psyker)));
        Assert.True(r.In(() => spell.next_use_time <= world.time));
        Assert.True(armour.reactivearmor_cooldown > r.In(() => world.time));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_ghost_woken_in_a_hunters_pod_becomes_a_hunter_of_its_backstory()
    {
        var r = new AudioRoom(11, 9, seed: 19958);
        Feed feed = Listen(r);
        var cop = r.Join(3, 3, "Cop");
        var pod = Place<obj_effect_mob_spawn_ghost_role_human_fugitive_spacepol>(r, 5, 5);
        r.Command(() => pod.create(cop));
        r.Step(2 * Second);
        var officer = r.In(() => Dm.each<mob_living_carbon_human>(locate(5, 5, 1)).Single(h => h != cop));
        var antag = Assert.IsType<datum_antagonist_fugitive_hunter>(r.In(() => officer.mind?.has_antag_datum(typeof(datum_antagonist_fugitive_hunter))));
        Assert.Equal(HUNTER_PACK_COPS, antag.backstory);
        Assert.Equal(HUNTER_PACK_COPS, antag.hunter_team.backstory);
        var card = Assert.IsType<obj_item_card_id_advanced_bountyhunter>(officer.wear_id);
        Assert.Equal("card_black", card.icon_state);
        Assert.Equal(officer.real_name, Dm.str(card.registered_name));
        Assert.True(feed.Any("Justice has arrived. I am a member of the Spacepol!"));

        var russian = r.Join(3, 6, "Russian");
        var russianPod = Place<obj_effect_mob_spawn_ghost_role_human_fugitive_russian_leader>(r, 7, 5);
        r.Command(() => russianPod.create(russian));
        r.Step(2 * Second);
        var smuggler = r.In(() => Dm.each<mob_living_carbon_human>(locate(7, 5, 1)).Single());
        Assert.True(r.In(() => Dm.truthy(smuggler.has_language(typeof(datum_language_spinwarder)))));
        Assert.IsType<obj_item_clothing_head_costume_ushanka>(smuggler.head);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_hunters_result_runs_from_a_badass_victory_to_a_major_fugitive_victory()
    {
        var r = new AudioRoom(11, 9, seed: 19959);
        var (first, firstAntag) = Fugitive(r, 2, 2, "First", FUGITIVE_BACKSTORY_PRISONER);
        var (second, secondAntag) = Fugitive(r, 4, 2, "Second", FUGITIVE_BACKSTORY_PRISONER);
        var hunter = r.Join(6, 6, "Hunter");
        var hunterAntag = r.In(() => Dm.@new<datum_antagonist_fugitive_hunter>());
        r.In(() => hunterAntag.backstory = HUNTER_PACK_BOUNTY);
        r.Command(() => Waiting.Detach(hunter.mind.add_antag_datum(hunterAntag)));
        r.Step(Second);
        datum_team_fugitive_hunters team = hunterAntag.hunter_team;

        Assert.Equal(FUGITIVE_RESULT_MAJOR_FUGITIVE, r.In(() => team.get_result()));
        r.In(() => firstAntag.is_captured = TRUE);
        Assert.Equal(FUGITIVE_RESULT_HUNTER_VICTORY, r.In(() => team.get_result()));
        r.In(() => secondAntag.is_captured = TRUE);
        Assert.Equal(FUGITIVE_RESULT_BADASS_HUNTER, r.In(() => team.get_result()));
        r.In(() => { firstAntag.is_captured = FALSE; secondAntag.is_captured = FALSE; });
        r.Command(() => Waiting.Detach(second.death()));
        r.Step(2);
        Assert.Equal(FUGITIVE_RESULT_FUGITIVE_VICTORY, r.In(() => team.get_result()));
        string report = Dm.str(r.In(() => team.roundend_report()));
        Assert.Contains("Fugitive Victory", report);
        Assert.Contains("Bounty Fugitive Hunterss tried to hunt them down!", report);
        r.AssertNoRuntimes();
    }
}
