// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/moon_lore.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The Path of Moon: the starting knowledge whose grasp hides the heretic and drives the victim mad, the moon blade's upgrade and
// the ascension that turns the crew into lunatics. The column, Mind Gate, the amulet's recipe, the robes, Lunar Parade and
// Ringleader's Rise are data only and live from the generated block (their items and spells are in their own files).
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/knowledge/moon_lore.dm:55
public partial class datum_heretic_knowledge_limited_amount_starting_base_moon : datum_heretic_knowledge_limited_amount_starting
{
    // tg: code/modules/antagonists/heretic/knowledge/moon_lore.dm:70
    public override async DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_gain(user, our_heretic);
        await user.AddComponentFrom(REF(this), typeof(datum_component_empathy), TRUE, ALL, FALSE, FALSE, TRUE, FALSE);
    }

    // tg: code/modules/antagonists/heretic/knowledge/moon_lore.dm:74
    public override object on_mansus_grasp(mob_living source = null, mob_living target = null)
    {
        object dot = base.on_mansus_grasp(source, target);

        if (Dm.truthy(target.can_block_magic(MAGIC_RESISTANCE_MOON)))
        {
            to_chat(target, span_danger(I18n.T("You hear echoing laughter from above..but it is dull and distant.")));
            return dot;
        }

        Waiting.NoSleep(source.apply_status_effect(typeof(datum_status_effect_moon_grasp_hide)));

        if (target is not mob_living_carbon carbon_target)
            return dot;
        to_chat(carbon_target, span_danger(I18n.T("You hear echoing laughter from above")));
        Waiting.NoSleep(carbon_target.cause_hallucination(typeof(datum_hallucination_delusion_preset_moon), "delusion/preset/moon hallucination caused by mansus grasp"));
        Waiting.NoSleep(carbon_target.mob_mood.adjust_sanity(-30));
        return dot;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/moon_lore.dm:131
public partial class datum_heretic_knowledge_blade_upgrade_moon : datum_heretic_knowledge_blade_upgrade
{
    // tg: code/modules/antagonists/heretic/knowledge/moon_lore.dm:138
    public override async DmTask do_melee_effects(mob_living source = null, mob_living target = null, obj_item_melee_sickly_blade blade = null)
    {
        if (source == target || !isliving(target))
            return;

        if (Dm.truthy(target.can_block_magic(MAGIC_RESISTANCE_MOON)))
            return;

        await target.cause_hallucination(
            get_random_valid_hallucination_subtype(typeof(datum_hallucination_body)),
            "upgraded path of moon blades");
        Waiting.Detach(target.emote(pick("giggle", "laugh")));
        if (target.mob_mood != null)
            await target.mob_mood.adjust_sanity(-10);
        if (!IS_UNCONSCIOUS_OR_CRIT(target) && Dm.num(target.mob_mood?.sanity) >= SANITY_NEUTRAL)
        {
            await target.adjust_organ_loss(ORGAN_SLOT_BRAIN, 10);
            return;
        }
        await target.adjust_organ_loss(ORGAN_SLOT_BRAIN, 25);
    }
}

// tg: code/modules/antagonists/heretic/knowledge/moon_lore.dm:179
public partial class datum_heretic_knowledge_ultimate_moon_final : datum_heretic_knowledge_ultimate
{
    // tg: code/modules/antagonists/heretic/knowledge/moon_lore.dm:195
    public override object is_valid_sacrifice(mob_living_carbon_human sacrifice = null)
    {
        float brain_damage = Dm.num(sacrifice.get_organ_loss(ORGAN_SLOT_BRAIN));
        // Checks if our target has enough brain damage
        if (brain_damage < 50)
            return FALSE;

        return base.is_valid_sacrifice(sacrifice);
    }

    // tg: code/modules/antagonists/heretic/knowledge/moon_lore.dm:204
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.on_finished_recipe(user, selected_atoms, loc);
        ADD_TRAIT(user, TRAIT_MADNESS_IMMUNE, type);
        await user.mind.add_antag_datum(typeof(datum_antagonist_lunatic_master));
        RegisterSignal(user, COMSIG_LIVING_LIFE, nameof(on_life));

        float amount_of_lunatics = 0;
        DmList lunatic_candidates = Dm.list();
        foreach (mob_living_carbon_human crewmate in Dm.each<mob_living_carbon_human>(shuffle(GLOB.human_list)))
        {
            if (QDELETED(crewmate) || crewmate.client == null || crewmate.mind == null || IS_UNCONSCIOUS_OR_CRIT(crewmate) || Dm.truthy(crewmate.can_block_magic(MAGIC_RESISTANCE_MIND)))
                continue;
            turf crewmate_turf = get_turf(crewmate);
            float? crewmate_z = crewmate_turf?.z;
            if (!Dm.truthy(is_station_level(crewmate_z)))
                continue;
            Dm.append(lunatic_candidates, crewmate);
        }

        // Roughly 1/5th of the station will rise up as lunatics to the heretic.
        // We use either the (locked) manifest for the maximum, or the amount of candidates, whichever is larger.
        // If there's more eligible humans than crew, more power to them I guess.
        float max_lunatics = Dm.ceil(max(Dm.num(LAZYLEN(GLOB.manifest.locked)), Dm.num(LAZYLEN(lunatic_candidates))) * 0.2f);

        foreach (mob_living_carbon_human crewmate in Dm.each<mob_living_carbon_human>(lunatic_candidates))
        {
            if (amount_of_lunatics > max_lunatics)
            {
                to_chat(crewmate, span_boldwarning(I18n.T("You feel uneasy, as if for a brief moment something was gazing at you.")));
                continue;
            }
            if (Dm.truthy(await attempt_conversion(crewmate, user)))
                amount_of_lunatics++;
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/knowledge/moon_lore.dm:243
    public virtual async DmTask<object> attempt_conversion(mob_living_carbon convertee = null, mob user = null)
    {
        // Heretics, lunatics and monsters shouldn't become lunatics because they either have a master or have a mansus grasp
        if (IS_HERETIC_OR_MONSTER(convertee))
        {
            to_chat(convertee, span_boldwarning(I18n.T("[]'s rise is influencing those who are weak willed. Their minds shall rend.", user)));
            return FALSE;
        }
        // Mindshielded and anti-magic folks are immune against this effect because this is a magical mind effect
        if (HAS_MIND_TRAIT(convertee, TRAIT_UNCONVERTABLE) || Dm.truthy(convertee.can_block_magic(MAGIC_RESISTANCE)))
        {
            to_chat(convertee, span_boldwarning(I18n.T("You feel shielded from something.")));
            return FALSE;
        }

        if (convertee.mind == null)
            return FALSE;

        var lunatic = await convertee.mind.add_antag_datum(typeof(datum_antagonist_lunatic)) as datum_antagonist_lunatic;
        lunatic.set_master(user.mind, user as mob_living_carbon_human);
        var amulet = Dm.@new<obj_item_clothing_neck_moon_amulet>(convertee.drop_location());
        DmList slots = Dm.list(
            LOCATION_NECK,
            LOCATION_HANDS,
            LOCATION_RPOCKET,
            LOCATION_LPOCKET,
            LOCATION_BACKPACK);
        await convertee.equip_in_one_of_slots(amulet, slots, qdel_on_fail: FALSE);
        Waiting.Detach(convertee.emote("laugh"));
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/moon_lore.dm:271
    [SignalHandler]
    public virtual void on_life(mob_living source = null, object seconds_per_tick = null)
    {
        Waiting.NoSleep(ascension_pulse(source, Dm.num(seconds_per_tick)));
    }

    // The body of on_life: the hallucination and mood procs are async
    private async DmTask ascension_pulse(mob_living source, float seconds_per_tick)
    {
        await visible_hallucination_pulse(
            center: get_turf(source),
            radius: 7,
            hallucination_duration: 60 * SECONDS);

        foreach (mob_living_carbon carbon_view in Dm.each<mob_living_carbon>(range(7, source)))
        {
            float carbon_sanity = Dm.num(carbon_view.mob_mood.sanity);
            if (IS_UNCONSCIOUS_OR_CRIT(carbon_view))
                continue;
            if (IS_HERETIC_OR_MONSTER(carbon_view))
                continue;
            if (Dm.truthy(carbon_view.can_block_magic(MAGIC_RESISTANCE_MOON))) //Somehow a shitty piece of tinfoil is STILL able to hold out against the power of an ascended heretic.
                continue;
            Dm.@new<obj_effect_temp_visual_moon_ringleader>(get_turf(carbon_view));
            if (carbon_view.has_status_effect(typeof(datum_status_effect_confusion)) != null)
                to_chat(carbon_view, span_big(span_hypnophrase(I18n.T("YOUR HEAD RATTLES WITH A THOUSAND VOICES JOINED IN A MADDENING CACOPHONY OF SOUND AND MUSIC. EVERY FIBER OF YOUR BEING SAYS 'RUN'."))));
            await carbon_view.adjust_confusion(2 * SECONDS);
            await carbon_view.mob_mood.adjust_sanity(-20);

            if (carbon_sanity >= 10)
                continue;
            // So our sanity is dead, time to fuck em up
            if (SPT_PROB(20, seconds_per_tick))
                to_chat(carbon_view, span_warning(I18n.T("it echoes through you!")));
            await visible_hallucination_pulse(
                center: get_turf(carbon_view),
                radius: 7,
                hallucination_duration: 50 * SECONDS);
            await carbon_view.adjust_temp_blindness(5 * SECONDS);
            if (should_mind_explode(carbon_view))
            {
                to_chat(carbon_view, span_boldbig(span_red(I18n.T(
                    "YOUR SENSES REEL AS YOUR MIND IS ENVELOPED BY AN OTHERWORLDLY FORCE ATTEMPTING TO REWRITE YOUR VERY BEING. YOU CANNOT EVEN BEGIN TO SCREAM BEFORE YOUR IMPLANT ACTIVATES ITS PSIONIC FAIL-SAFE PROTOCOL, TAKING YOUR HEAD WITH IT."))));
                var head = carbon_view.get_bodypart(BODY_ZONE_HEAD) as obj_item_bodypart_head;
                if (head == null || !Dm.truthy(await head.dismember()))
                    await carbon_view.gib(DROP_ALL_REMAINS);
                var explosion = Dm.@new<datum_effect_system_reagents_explosion>(get_turf(carbon_view), 1, 1, 1);
                await explosion.start(this);
            }
            else
                await attempt_conversion(carbon_view, source);
        }
    }

    // tg: code/modules/antagonists/heretic/knowledge/moon_lore.dm:322
    public virtual bool should_mind_explode(mob_living_carbon target = null)
    {
        if (HAS_TRAIT(target, TRAIT_MINDSHIELD))
            return true;
        if (Dm.truthy(IS_CULTIST(target)) || Dm.truthy(target.has_faction(FACTION_CULT)))
            return true;
        return false;
    }
}
