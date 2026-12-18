// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/corrupted_organs.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The organs a heretic's sacrifice forces into its victim. The var blocks are generated.

/// Renders you unable to see people who were heretics at the time that this organ is gained
// tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:2
public partial class obj_item_organ_eyes_corrupt : obj_item_organ_eyes
{
    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:15
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_corrupted_organ), FALSE));
        Waiting.NoSleep(AddElement(typeof(datum_element_noticable_organ), I18n.T("%PRONOUN_Their eyes have wide dilated pupils, and no iris. Something is moving in the darkness."), BODY_ZONE_PRECISE_EYES));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:20
    public override async DmTask<object> on_mob_insert(mob_living_carbon organ_owner = null, float? special = null, object movement_flags = null)
    {
        object dot = await base.on_mob_insert(organ_owner, special, movement_flags);
        if (organ_owner.client == null)
            return dot;

        DmList human_mobs = GLOB.human_list.Copy();
        Dm.remove(human_mobs, organ_owner);
        foreach (mob_living_carbon_human check_human in Dm.each_cast<mob_living_carbon_human>(human_mobs))
        {
            if (!IS_HERETIC(check_human) && !prob(5)) // Throw in some false positives
                continue;
            var invisible_man = image(Dm.resource("icons/blanks/32x32.dmi"), check_human, "nothing");
            invisible_man.@override = TRUE;
            LAZYADD(ref hallucinations, invisible_man);
        }

        if (LAZYLEN(hallucinations) > 0)
            Dm.combine(organ_owner.client.images, hallucinations);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:37
    public override async DmTask on_mob_remove(object organ_owner = null, float? special = null, object movement_flags = null)
    {
        await base.on_mob_remove(organ_owner, special, movement_flags);
        if (LAZYLEN(hallucinations) == 0)
            return;
        var former_owner = organ_owner as mob;
        if (former_owner?.client != null)
            Dm.remove(former_owner.client.images, hallucinations);
        hallucinations = null; // LAZYNULL
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:44
    public override async DmTask<object> penlight_examine(mob_living viewer = null, params object[] __extra)
    {
        viewer.playsound_local(this, Dm.resource("sound/effects/magic/magic_block_mind.ogg"), 75, FALSE);
        if (!Dm.truthy(viewer.is_blind()) && !IS_HERETIC_OR_MONSTER(viewer))
        {
            to_chat(viewer, span_danger(I18n.T("Your eyes sizzle in their sockets as eldritch energies assault them!")));
            Waiting.Detach(viewer.emote("scream"));
            await viewer.add_mood_event("gates_of_mansus", typeof(datum_mood_event_gates_of_mansus));
            await viewer.adjust_timed_status_effect(15 * SECONDS, typeof(datum_status_effect_speech_slurring_heretic));
            await viewer.adjust_timed_status_effect(5 * SECONDS, typeof(datum_status_effect_temporary_blindness)); //debounce basically.
            var parboiled = viewer.get_organ_slot(ORGAN_SLOT_EYES) as obj_item_organ_eyes;
            if (parboiled != null)
                await parboiled.apply_organ_damage(40); //enough to blind, but not enough to blind *permanently*
        }
        return Dm.text("[] eyes []", owner.p_Their(), span_hypnophrase(penlight_message));
    }
}

/// Sometimes speak in incomprehensible tongues
// tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:58
public partial class obj_item_organ_tongue_corrupt : obj_item_organ_tongue
{
    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:63
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_corrupted_organ)));
        Waiting.NoSleep(AddElement(typeof(datum_element_noticable_organ), I18n.T("The inside of %PRONOUN_their mouth is full of stars."), BODY_ZONE_PRECISE_MOUTH));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:68
    public override async DmTask<object> on_mob_insert(mob_living_carbon organ_owner = null, float? special = null, object movement_flags = null)
    {
        object dot = await base.on_mob_insert(organ_owner, special, movement_flags);
        RegisterSignal(organ_owner, COMSIG_MOB_SAY, nameof(on_spoken));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:72
    public override async DmTask on_mob_remove(object organ_owner = null, float? special = null, object movement_flags = null)
    {
        await base.on_mob_remove(organ_owner, special, movement_flags);
        UnregisterSignal(organ_owner as datum, COMSIG_MOB_SAY);
    }

    /// When the mob speaks, sometimes put it in a different language
    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:77
    [SignalHandler]
    public virtual void on_spoken(mob_living organ_owner = null, DmList speech_args = null)
    {
        if (Dm.truthy(organ_owner.has_reagent(typeof(datum_reagent_water_holywater))) || prob(60))
            return;
        speech_args[SPEECH_LANGUAGE] = typeof(datum_language_shadowtongue);
    }
}

/// Randomly secretes alcohol or hallucinogens when you're drinking something
// tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:85
public partial class obj_item_organ_liver_corrupt : obj_item_organ_liver
{
    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:103
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_corrupted_organ)));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:107
    public override async DmTask<object> on_mob_insert(mob_living_carbon organ_owner = null, float? special = null, object movement_flags = null)
    {
        object dot = await base.on_mob_insert(organ_owner, special, movement_flags);
        RegisterSignal(organ_owner, COMSIG_ATOM_EXPOSE_REAGENTS, nameof(on_drank));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:111
    public override async DmTask on_mob_remove(object organ_owner = null, float? special = null, object movement_flags = null)
    {
        await base.on_mob_remove(organ_owner, special, movement_flags);
        UnregisterSignal(organ_owner as datum, COMSIG_ATOM_EXPOSE_REAGENTS);
    }

    /// If we drank something, add a little extra
    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:116
    [SignalHandler]
    public virtual void on_drank(mob_living_carbon human = null, DmList reagents = null, datum_reagents source_reagents = null, object methods = null, params object[] __extra)
    {
        if (!Dm.truthy(Dm.bitand(methods, INGEST)))
            return;
        if (Dm.truthy(human.has_reagent(typeof(datum_reagent_water_holywater))) || Dm.locate_type(typeof(datum_reagent_water_holywater), reagents) != null)
            return;
        var extra_reagents = Waiting.NoSleep(Dm.new_async<datum_reagents>());
        Waiting.NoSleep(extra_reagents.add_reagent(pick(extra_ingredients), amount_added));
        // tg passes the organ as transferred_by, which only names who did it in the transfer's log; the organ is not a mob
        Waiting.NoSleep(extra_reagents.trans_to(human, amount_added, transferred_by: null, methods: INJECT));
        if (prob(20))
            to_chat(human, span_warning(I18n.T("As you take a sip, you feel something bubbling in your stomach...")));
    }
}

/// Rapidly become hungry if you are not digesting blood
// tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:130
public partial class obj_item_organ_stomach_corrupt : obj_item_organ_stomach
{
    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:141
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_corrupted_organ)));
        Waiting.NoSleep(AddElement(typeof(datum_element_noticable_organ), I18n.T("%PRONOUN_They %PRONOUN_have an unhealthy pallor.")));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:146
    public override async DmTask<object> on_mob_insert(mob_living_carbon organ_owner = null, float? special = null, object movement_flags = null)
    {
        object dot = await base.on_mob_insert(organ_owner, special, movement_flags);
        RegisterSignal(organ_owner, COMSIG_ATOM_EXPOSE_REAGENTS, nameof(on_drank));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:150
    public override async DmTask on_mob_remove(object organ_owner = null, float? special = null, object movement_flags = null)
    {
        await base.on_mob_remove(organ_owner, special, movement_flags);
        UnregisterSignal(organ_owner as datum, COMSIG_ATOM_EXPOSE_REAGENTS);
    }

    /// Check if we drank a little blood
    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:155
    [SignalHandler]
    public virtual void on_drank(atom source = null, DmList reagents = null, datum_reagents source_reagents = null, object methods = null, params object[] __extra)
    {
        if (!Dm.truthy(Dm.bitand(methods, INGEST)))
            return;

        object contains_blood = Dm.locate_type(typeof(datum_reagent_blood), reagents);
        if (contains_blood == null)
            return;

        if (!Dm.truthy(thirst_satiated))
            to_chat(source, span_cult_italic(I18n.T("The thirst is satisfied... for now.")));
        thirst_satiated = TRUE;
        deltimer(thirst_timer);
        thirst_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(quench_thirst_ends)), 3 * MINUTES, Dm.bitor(TIMER_STOPPABLE, TIMER_DELETE_ME), file: "code/modules/antagonists/heretic/items/corrupted_organs.dm", line: 168);
    }

    /// VARSET_CALLBACK(src, thirst_satiated, FALSE)'s target: the timer sets the var back.
    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:168
    public virtual void quench_thirst_ends()
    {
        thirst_satiated = FALSE;
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:170
    public override async DmTask handle_hunger(mob_living_carbon_human human = null, object seconds_per_tick = null)
    {
        if (Dm.truthy(thirst_satiated) || Dm.truthy(human.has_reagent(typeof(datum_reagent_water_holywater))))
        {
            await base.handle_hunger(human, seconds_per_tick);
            return;
        }

        await human.adjust_nutrition(-1 * Dm.num(seconds_per_tick));

        if (!(message_cooldown <= world.time)) // COOLDOWN_FINISHED, inline (rules 11.1 (a))
        {
            await base.handle_hunger(human, seconds_per_tick);
            return;
        }
        message_cooldown = world.time + 30 * SECONDS; // COOLDOWN_START, inline (rules 11.1 (a))

        to_chat(human, span_cult_italic(Dm.text("[]", pick(blood_messages))));

        await base.handle_hunger(human, seconds_per_tick);
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:181  handle_hunger's var/static/list/blood_messages
    private static DmList blood_messages => TgState.Current.obj_item_organ_stomach_corrupt__handle_hunger__blood_messages ??= Dm.list(
        I18n.T("Blood..."),
        I18n.T("Everyone suddenly looks so tasty."),
        I18n.T("The blood..."),
        I18n.T("There's an emptiness in you that only blood can fill."),
        I18n.T("You could really go for some blood right now."),
        I18n.T("You feel the blood rushing through your veins."),
        I18n.T("You think about biting someone's throat."),
        I18n.T("Your stomach growls and you feel a metallic taste in your mouth."));
}

/// Occasionally bombards you with spooky hands and lets everyone hear your pulse.
// tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:194
public partial class obj_item_organ_heart_corrupt : obj_item_organ_heart
{
    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:205
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_corrupted_organ)));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:209
    public override async DmTask on_life(object seconds_per_tick = null)
    {
        await base.on_life(seconds_per_tick);
        if (!(hand_cooldown <= world.time) || IS_IN_MANSUS(owner) || !Dm.truthy(owner.needs_heart()) || !Dm.truthy(is_beating()) || Dm.truthy(owner.has_reagent(typeof(datum_reagent_water_holywater))))
            return;
        await fire_curse_hand(owner);
        hand_cooldown = world.time + rand(6 * SECONDS, 45 * SECONDS); // Wide variance to put you off guard
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:216
    public override async DmTask<object> hear_beat_noise(mob_living hearer = null)
    {
        hearer.playsound_local(this, Dm.resource("sound/effects/magic/hereticknock.ogg"), 75, FALSE);
        if (!IS_HERETIC_OR_MONSTER(hearer))
        {
            Waiting.Detach(hearer.emote("scream"));
            await hearer.add_mood_event("gates_of_mansus", typeof(datum_mood_event_gates_of_mansus));
            await hearer.adjust_timed_status_effect(15 * SECONDS, typeof(datum_status_effect_speech_slurring_heretic));
            var regret = hearer.get_bodypart(BODY_ZONE_HEAD) as obj_item_bodypart_head;
            if (regret != null)
                await regret.force_wound_upwards(typeof(datum_wound_pierce_bleed_severe_magicalearpain), wound_source: "stethoscoped a corrupted heart");
        }
        return Dm.text("[] heart produces []", owner.p_Their(), span_hypnophrase(beat_noise));
    }
}

/// Sometimes cough out some kind of dangerous gas
// tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:228
public partial class obj_item_organ_lungs_corrupt : obj_item_organ_lungs
{
    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:244
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_corrupted_organ)));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:248
    public override async DmTask<object> check_breath(datum_gas_mixture breath = null, mob_living_carbon_human breather = null)
    {
        object dot = await base.check_breath(breath, breather);
        if (!Dm.truthy(dot) || IS_IN_MANSUS(owner) || Dm.truthy(breather.has_reagent(typeof(datum_reagent_water_holywater))) || !prob(cough_chance))
            return dot;
        Waiting.Detach(breather.emote("cough"));
        object chosen_gas = pick_weight(gas_types);
        var mix_to_spawn = await Dm.new_async<datum_gas_mixture>();
        mix_to_spawn.adjust_gas(pick(chosen_gas), gas_amount);
        mix_to_spawn.temperature = breather.bodytemperature;
        log_atmos(Dm.text("[] coughed some gas into the air due to their corrupted lungs.", owner), mix_to_spawn);
        var our_turf = get_turf(breather) as turf_open;
        await our_turf.assume_air(mix_to_spawn);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:262
    public override async DmTask<object> hear_breath_noise(mob_living hearer = null)
    {
        hearer.playsound_local(this, Dm.resource("sound/effects/magic/voidblink.ogg"), 75, FALSE);
        if (!IS_HERETIC_OR_MONSTER(hearer))
        {
            await hearer.adjust_timed_status_effect(15 * SECONDS, typeof(datum_status_effect_speech_slurring_heretic));
            Waiting.Detach(hearer.emote("scream"));
            await hearer.add_mood_event("gates_of_mansus", typeof(datum_mood_event_gates_of_mansus));
            await hearer.sound_damage(10, 40 * SECONDS);
        }
        return Dm.text("[] lungs emit []", owner.p_Their(), span_hypnophrase(breath_noise));
    }
}

/// It's full of worms
// tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:271
public partial class obj_item_organ_appendix_corrupt : obj_item_organ_appendix
{
    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:278
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_corrupted_organ)));
        Waiting.NoSleep(AddElement(typeof(datum_element_noticable_organ), I18n.T("%PRONOUN_Their abdomen is distended... and wiggling."), BODY_ZONE_PRECISE_GROIN));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:283
    public override async DmTask on_life(object seconds_per_tick = null)
    {
        await base.on_life(seconds_per_tick);
        if (IS_UNCONSCIOUS_OR_CRIT(owner) || Dm.truthy(owner.has_reagent(typeof(datum_reagent_water_holywater))) || IS_IN_MANSUS(owner) || !SPT_PROB(worm_chance, seconds_per_tick))
            return;
        await owner.vomit(Dm.bitor(MOB_VOMIT_MESSAGE, MOB_VOMIT_HARM), vomit_type: typeof(obj_effect_decal_cleanable_vomit_nebula_worms), distance: 0);
        await owner.Knockdown(0.5f * SECONDS);
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/heretic/items/corrupted_organs.dm:181  handle_hunger's var/static/list/blood_messages
    internal DmList obj_item_organ_stomach_corrupt__handle_hunger__blood_messages;
}
