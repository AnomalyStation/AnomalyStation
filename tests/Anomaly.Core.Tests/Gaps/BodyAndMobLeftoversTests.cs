using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Gaps;

/// <summary>
/// What the human, carbon, basic mob, brain and bodypart types add to their parents: the threat assessment security bots use, lost
/// legs and hands, hunger from walking, washing worn clothes, a basic mob's stamina crit, a severed head's looks, a washed brain.
/// </summary>
public class BodyAndMobLeftoversTests
{
    private static (AudioRoom R, Feed Feed, mob_living_carbon_human Bob) Room(ulong seed)
    {
        var r = new AudioRoom(13, 9, seed: seed);
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        r.Step(Second);
        return (r, feed, bob);
    }

    private static T Make<T>(AudioRoom r, int x, int y) where T : atom
    {
        T thing = r.In(() => Dm.@new<T>(locate(x, y, 1)));
        r.Step(2);
        return thing;
    }

    [Fact]
    public void Security_bots_see_weapons_and_arrest_warrants()
    {
        var (r, _, bob) = Room(42001);
        float Threat(int criteria) => r.In(() => Dm.num(bob.assess_threat(criteria)));
        float clean = Threat(JUDGE_WEAPONCHECK | JUDGE_RECORDCHECK);
        Assert.Equal(10, Threat(JUDGE_EMAGGED));

        var gun = Make<obj_item_gun_ballistic_automatic_pistol>(r, 4, 4);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_hands(gun)))));
        Assert.Equal(clean + 4, Threat(JUDGE_WEAPONCHECK | JUDGE_RECORDCHECK));
        r.In(() => qdel(gun));

        r.In(() =>
        {
            var record = Dm.@new<datum_record_crew>();
            record.name = Dm.str(bob.get_face_name(bob.get_id_name() as string));
            record.wanted_status = WANTED_ARREST;
            if (!Dm.@in(record, GLOB.manifest.general))
                Dm.append(GLOB.manifest.general, record);
        });
        Assert.Equal(clean + 5, Threat(JUDGE_WEAPONCHECK | JUDGE_RECORDCHECK));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Losing_both_hands_blocks_them_and_losing_both_legs_floors()
    {
        var (r, _, _) = Room(42002);
        mob_living_carbon_human victim = r.Dummy(6, 4);
        void Sever(string zone) => r.In(() => Waiting.NoSleep(((obj_item_bodypart)victim.get_bodypart(zone)).dismember(silent: TRUE)));
        Sever(BODY_ZONE_L_ARM);
        Assert.False(r.In(() => HAS_TRAIT(victim, TRAIT_HANDS_BLOCKED)));
        Sever(BODY_ZONE_R_ARM);
        Assert.True(r.In(() => HAS_TRAIT(victim, TRAIT_HANDS_BLOCKED)));
        Assert.False(r.In(() => HAS_TRAIT(victim, TRAIT_FLOORED)));
        Sever(BODY_ZONE_L_LEG);
        Sever(BODY_ZONE_R_LEG);
        Assert.True(r.In(() => HAS_TRAIT(victim, TRAIT_FLOORED)));
        Assert.True(r.In(() => HAS_TRAIT(victim, TRAIT_IMMOBILIZED)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Walking_makes_hungry_and_running_twice_as_much()
    {
        var (r, _, _) = Room(42003);
        mob_living_carbon_human walker = r.Dummy(6, 4);
        float Cost(object intent)
        {
            r.In(() => { walker.move_intent = Dm.str(intent); walker.nutrition = 300; Waiting.NoSleep(walker.Move(get_step(walker, EAST) as turf, (float)EAST)); });
            return 300 - r.In(() => walker.nutrition);
        }
        float walked = Cost(MOVE_INTENT_WALK);
        Assert.Equal(HUNGER_FACTOR / 10f, walked, 0.001f);
        Assert.Equal(walked * 2, Cost(MOVE_INTENT_RUN), 0.001f);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Washing_a_person_washes_the_clothes_they_wear()
    {
        var (r, _, bob) = Room(42004);
        r.In(() => Waiting.NoSleep(bob.equipOutfit(typeof(datum_outfit_job_assistant))));
        r.In(() => Waiting.NoSleep(bob.w_uniform.add_mob_blood(bob)));
        r.In(() => bob.blood_in_hands = 3);
        Assert.True(r.In(() => Dm.truthy(GET_ATOM_BLOOD_DNA(bob.w_uniform))));
        r.In(() => Waiting.NoSleep(bob.wash(CLEAN_WASH)));
        Assert.False(r.In(() => Dm.truthy(GET_ATOM_BLOOD_DNA(bob.w_uniform))));
        Assert.Equal(0, bob.blood_in_hands);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_basic_mob_drops_from_exhaustion_and_gets_up()
    {
        var (r, _, _) = Room(42005);
        var carp = Make<mob_living_basic_carp>(r, 6, 4);
        r.In(() => carp.stamina_recovery = 0);
        r.In(() => Waiting.NoSleep(carp.adjust_stamina_loss(carp.max_stamina, forced: TRUE)));
        Assert.NotNull(r.In(() => carp.has_status_effect(typeof(datum_status_effect_incapacitating_stamcrit))));
        r.In(() => Waiting.NoSleep(carp.set_stamina_loss(0)));
        r.Step(2 * Second);
        Assert.Null(r.In(() => carp.has_status_effect(typeof(datum_status_effect_incapacitating_stamcrit))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_severed_head_keeps_its_face_and_says_whose_it_is()
    {
        var (r, _, _) = Room(42006);
        mob_living_carbon_human victim = r.Dummy(6, 4);
        var head = r.In(() => (obj_item_bodypart_head)victim.get_bodypart(BODY_ZONE_HEAD));
        int attached = r.In(() => Dm.length(Waiting.NoSleep(head.get_limb_icon(FALSE)))) is var a ? (int)a : 0;
        r.In(() => Waiting.NoSleep(head.dismember(silent: TRUE)));
        r.Step(2);
        Assert.True(r.In(() => Dm.length(Waiting.NoSleep(head.get_limb_icon(TRUE)))) > attached, "the severed head is bald and blind");
        Assert.StartsWith("The head of ", r.In(() => Dm.str(head.get_voice())));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_washed_brain_is_smooth_and_a_scanner_names_its_traumas()
    {
        var (r, _, _) = Room(42007);
        mob_living_carbon_human patient = r.Dummy(6, 4);
        var brain = r.In(() => (obj_item_organ_brain)patient.get_organ_slot(ORGAN_SLOT_BRAIN));
        Assert.Null(r.In(() => brain.get_status_appendix()));
        r.In(() => Waiting.NoSleep(patient.gain_trauma(typeof(datum_brain_trauma_mild_stuttering), TRAUMA_RESILIENCE_LOBOTOMY)));
        Assert.Contains("Deep-rooted", r.In(() => Dm.str(brain.get_status_appendix())));

        var loose = Make<obj_item_organ_brain>(r, 7, 4);
        var machine = Make<obj_machinery_washing_machine>(r, 8, 4);
        r.In(() => Waiting.NoSleep(loose.machine_wash(machine)));
        r.Step(2);
        Assert.EndsWith("-smooth", r.In(() => loose.icon_state));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Indestructible_floors_ignore_terraforming_and_an_engineer_reads_airlock_wires()
    {
        var (r, _, bob) = Room(42008);
        r.In(() => Waiting.NoSleep(locate(8, 4, 1).ChangeTurf(typeof(turf_open_indestructible))));
        r.In(() => Waiting.NoSleep(locate(8, 4, 1).TerraformTurf(typeof(turf_open_floor_iron))));
        Assert.IsType<turf_open_indestructible>(r.In(() => locate(8, 4, 1)));

        var door = Make<obj_machinery_door_airlock>(r, 6, 4);
        bool Reveals() => r.In(() => ((datum_wires)door.wires).can_reveal_wires(bob));
        Assert.False(Reveals());
        r.In(() => ADD_TRAIT(bob, TRAIT_KNOW_ENGI_WIRES, "test"));
        Assert.True(Reveals());
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_light_breaker_puts_out_a_tablets_lamp()
    {
        var (r, _, _) = Room(42009);
        var pda = Make<obj_item_modular_computer_pda>(r, 5, 4);
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(pda.on_saboteur(null, 10 * SECONDS)))));
        Assert.False(r.In(() => Dm.truthy(pda.light_on)));
        Assert.True(pda.disabled_time > r.In(() => Dm.num(world.time)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Jet_boots_lift_their_wearer_and_set_them_down()
    {
        var (r, _, bob) = Room(42010);
        var boots = Make<obj_item_clothing_shoes_bhop_rocket_jet>(r, 4, 4);
        r.In(() => Waiting.NoSleep(bob.equip_to_slot_if_possible(boots, ITEM_SLOT_FEET, TRUE, TRUE, TRUE, TRUE)));
        var flight = r.In(() => Dm.each<datum_action_item_action_toggle_flight>(bob.actions).Single());
        r.In(() => Waiting.NoSleep(flight.do_effect()));
        r.Step(2);
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_MOVE_FLOATING)));
        Assert.Equal("jetboots_active", boots.icon_state);
        Assert.NotNull(r.In(() => bob.GetComponent(typeof(datum_component_jetpack))));

        // a stun shuts the jets off
        r.In(() => Waiting.NoSleep(bob.Knockdown(2 * SECONDS)));
        r.Step(2);
        Assert.False(r.In(() => HAS_TRAIT_FROM(bob, TRAIT_MOVE_FLOATING, SHOES_TRAIT)));
        Assert.Equal("jetboots", boots.icon_state);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Recipes_refuse_the_subtypes_of_their_ingredients()
    {
        var (r, _, _) = Room(42011);
        r.In(() =>
        {
            var lamp = Dm.@new<datum_crafting_recipe_lamp_green>();
            Assert.True(Dm.@in(typeof(obj_item_flashlight_flare), lamp.blacklist));
            Assert.False(Dm.@in(typeof(obj_item_flashlight), lamp.blacklist));
            var shield = Dm.@new<datum_crafting_recipe_strobeshield>();
            Assert.True(Dm.@in(typeof(obj_item_shield_riot_flash), shield.blacklist));
            Assert.False(Dm.@in(typeof(obj_item_shield_riot), shield.blacklist));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Anonymous_names_follow_the_theme()
    {
        var (r, _, bob) = Room(42012);
        r.In(() =>
        {
            var theme = Dm.@new<datum_anonymous_theme_employees>(FALSE, FALSE);
            Assert.Matches("^(Employee|Manager) [A-Z][A-Z0-9]{5}$", Dm.str(theme.anonymous_name(bob)));
            Assert.StartsWith("Employee Core ", Dm.str(theme.anonymous_ai_name(TRUE)));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Cerulean_bodies_spawn_with_a_tail_and_frills()
    {
        var (r, _, _) = Room(42013);
        foreach (Type body in new[] { typeof(mob_living_carbon_human_species_cerulean), typeof(mob_living_carbon_human_species_cerulean_abyss), typeof(mob_living_carbon_human_species_skeleton_cerulean) })
        {
            var made = r.In(() => (mob_living_carbon_human)Dm.@new(body, locate(6, 4, 1)));
            r.Step(2);
            Assert.NotNull(r.In(() => made.get_organ_by_type(typeof(obj_item_organ_tail_fish_cerulean))));
            Assert.NotNull(r.In(() => made.get_organ_by_type(typeof(obj_item_organ_frills))));
        }
        r.AssertNoRuntimes();
    }
}
