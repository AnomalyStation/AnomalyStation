// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/eldritch_painting.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The eldritch paintings of Unsealed Arts (side_knowledge/tier_two.dm:113). Their wallframes are data only and live from
// the generated block; the hung paintings curse the heathens who come into view and reward the heretic who examines them.
using System;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:12
public partial class obj_structure_sign_painting_eldritch : obj_structure_sign_painting
{
    // tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:31
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (ispath(applied_status_effect))
        {
            // tg keeps this one-entry list in a static; it is built per painting here.
            DmList connections = Dm.list(Dm.kv(COMSIG_ATOM_ENTERED, nameof(apply_status_effect)));
            Waiting.NoSleep(AddComponent(typeof(datum_component_connect_range),
                Dm.named("tracked", this), Dm.named("connections", connections), Dm.named("range", range), Dm.named("works_in_containers", FALSE)));
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:37
    [SignalHandler]
    public virtual void apply_status_effect(datum source = null, atom_movable entered = null)
    {
        if (entered is not mob_living viewer || !Dm.truthy(can_see(viewer, this, Dm.num(range))))
            return;
        if (viewer.mind == null || viewer.mob_mood == null || IS_UNCONSCIOUS_OR_CRIT(viewer) || Dm.truthy(viewer.is_blind()))
            return;
        if (Dm.truthy(viewer.has_status_effect(applied_status_effect as Type)))
            return;
        if (IS_HERETIC(viewer))
            return;
        if (Dm.truthy(viewer.can_block_magic(MAGIC_RESISTANCE_MOON)))
            return;
        if (Dm.truthy(((datum_reagents)viewer.reagents).has_reagent(typeof(datum_reagent_water_holywater))))
            return;
        to_chat(viewer, span_notice(I18n.T(Dm.str(text_to_display))));
        Waiting.NoSleep(viewer.apply_status_effect(applied_status_effect as Type));
        Waiting.Detach(viewer.emote("scream")); // INVOKE_ASYNC
        to_chat(viewer, span_hypnophrase(I18n.T("Your mind is overcome! The painting leaves a mark on your psyche.")));
    }

    // tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:56
    public override async DmTask<object> wirecutter_act(mob_living user = null, obj_item tool = null)
    {
        if (!Dm.truthy(user.can_block_magic(MAGIC_RESISTANCE_MOON)))
        {
            await user.add_mood_event("ripped_eldritch_painting", typeof(datum_mood_event_eldritch_painting));
            to_chat(user, span_hypnophrase(I18n.T("There's an itch in your brain. It's laughing at you...")));
        }
        qdel(this);
        return ITEM_INTERACT_SUCCESS;
    }

    // On examine eldritch paintings give a trait so their effects can not be spammed
    // tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:64
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        if (user is not mob_living_carbon carbon_user)
            return dot;
        if (HAS_TRAIT(carbon_user, TRAIT_ELDRITCH_PAINTING_EXAMINE))
            return dot;

        ADD_TRAIT(carbon_user, TRAIT_ELDRITCH_PAINTING_EXAMINE, REF(this));
        _addtimer(TRAIT_CALLBACK_REMOVE(carbon_user, TRAIT_ELDRITCH_PAINTING_EXAMINE, REF(this)), 3 * MINUTES, file: "code/modules/antagonists/heretic/items/eldritch_painting.dm", line: 73);
        _addtimer(Dm.@new<datum_callback>(this, nameof(examine_effects), carbon_user), 0.2f * SECONDS, file: "code/modules/antagonists/heretic/items/eldritch_painting.dm", line: 74);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:75
    public virtual async DmTask examine_effects(mob_living_carbon examiner = null)
    {
        if (IS_HERETIC(examiner))
            to_chat(examiner, span_notice(I18n.T("What an engrossing painting!")));
        else
            to_chat(examiner, span_notice(I18n.T("What a strange painting...")));
        await DmTask.CompletedTask;
    }
}

// The Sister and He Who Wept eldritch painting
// tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:88
public partial class obj_structure_sign_painting_eldritch_weeping : obj_structure_sign_painting_eldritch
{
    // tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:95
    public override async DmTask examine_effects(mob_living_carbon examiner = null)
    {
        if (!IS_HERETIC(examiner))
        {
            to_chat(examiner, span_hypnophrase(I18n.T("Respite, for now....")));
            Dm.remove(examiner.mob_mood.mood_events, "eldritch_weeping");
            await examiner.add_mood_event("weeping_withdrawal", typeof(datum_mood_event_eldritch_painting_weeping_withdrawal));
            return;
        }

        to_chat(examiner, span_notice(I18n.T("Just gazing upon it clears your mind.")));
        examiner.remove_status_effect(typeof(datum_status_effect_hallucination));
        await examiner.add_mood_event("heretic_eldritch_painting", typeof(datum_mood_event_eldritch_painting_weeping_heretic));
    }
}

// The First Desire painting, using a lot of the painting/eldritch framework
// tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:113
public partial class obj_structure_sign_painting_eldritch_desire : obj_structure_sign_painting_eldritch
{
    // The special examine interaction for this painting
    // tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:121
    public override async DmTask examine_effects(mob_living_carbon examiner = null)
    {
        if (!IS_HERETIC(examiner))
        {
            // Gives them some nutrition
            await examiner.adjust_nutrition(50);
            to_chat(examiner, span_warning(I18n.T("You feel a searing pain in your stomach!")));
            await examiner.adjust_organ_loss(ORGAN_SLOT_STOMACH, 5);
            to_chat(examiner, span_notice(I18n.T("You feel less hungry.")));
            to_chat(examiner, span_warning(I18n.T("You should stockpile raw meat and organs, before you get hungry again.")));
            await examiner.add_mood_event("respite_eldritch_hunger", typeof(datum_mood_event_eldritch_painting_desire_examine));
            return;
        }

        // A list made of the organs and bodyparts the heretic can get (tg keeps it in a static)
        DmList random_bodypart_or_organ = Dm.list(
            typeof(obj_item_organ_brain),
            typeof(obj_item_organ_lungs),
            typeof(obj_item_organ_eyes),
            typeof(obj_item_organ_ears),
            typeof(obj_item_organ_heart),
            typeof(obj_item_organ_liver),
            typeof(obj_item_organ_stomach),
            typeof(obj_item_organ_appendix),
            typeof(obj_item_bodypart_arm_left),
            typeof(obj_item_bodypart_arm_right),
            typeof(obj_item_bodypart_leg_left),
            typeof(obj_item_bodypart_leg_right));
        var organ_or_bodypart_to_spawn = pick(random_bodypart_or_organ) as Type;
        Dm.@new(organ_or_bodypart_to_spawn, drop_location());
        to_chat(examiner, span_notice(I18n.T("A piece of flesh crawls out of the painting and flops onto the floor.")));
        to_chat(examiner, span_warning(I18n.T("The void screams!")));
        // Adds a negative mood event to our heretic
        await examiner.add_mood_event("heretic_eldritch_hunger", typeof(datum_mood_event_eldritch_painting_desire_heretic));
    }
}

// Great chaparral over rolling hills, this one doesn't have the sensor type
// tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:161
public partial class obj_structure_sign_painting_eldritch_vines : obj_structure_sign_painting_eldritch
{
    // tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:180
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Dm.@new<datum_spacevine_controller>(get_turf(this), mutations, 0, 10);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:184
    public override async DmTask examine_effects(mob_living_carbon examiner = null)
    {
        await base.examine_effects(examiner);
        if (!IS_HERETIC(examiner))
        {
            Dm.@new<datum_spacevine_controller>(get_turf(examiner), mutations, 0, 10);
            to_chat(examiner, span_hypnophrase(I18n.T("You are transfixed for a moment by the vines on the painting.")));
            to_chat(examiner, span_notice(I18n.T("You feel something writhing around you.")));
            return;
        }

        var item_to_spawn = pick(items_to_spawn) as Type;
        to_chat(examiner, span_notice(I18n.T("You are transfixed for a moment by the chaotic patterns the vines make.")));
        to_chat(examiner, span_notice(I18n.T("You feel life coalesce and bloom beneath you.")));
        Dm.@new(item_to_spawn, examiner.drop_location());
        await examiner.add_mood_event("heretic_vines", typeof(datum_mood_event_eldritch_painting_heretic_vines));
    }
}

// Lady out of gates, gives a brain trauma causing the person to scratch themselves
// tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:206
public partial class obj_structure_sign_painting_eldritch_beauty : obj_structure_sign_painting_eldritch
{
    // The special examine interaction for this painting
    // tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:216
    public override async DmTask examine_effects(mob_living_carbon examiner = null)
    {
        await base.examine_effects(examiner);
        if (!Dm.truthy(examiner.has_dna()))
            return;

        if (!IS_HERETIC(examiner))
        {
            to_chat(examiner, span_hypnophrase(I18n.T("You are not yet pure.")));
            await examiner.easy_random_mutate(NEGATIVE + MINOR_NEGATIVE);
            return;
        }

        to_chat(examiner, span_notice(I18n.T("Your imperfections are shed.")));
        await ((datum_reagents)examiner.reagents).add_reagent_list(reagents_to_add);
    }
}

// Climb over the rusted mountain, gives a brain trauma causing the person to randomly rust tiles beneath them
// tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:236
public partial class obj_structure_sign_painting_eldritch_rust : obj_structure_sign_painting_eldritch
{
    // The special examine interaction for this painting
    // tg: code/modules/antagonists/heretic/items/eldritch_painting.dm:244
    public override async DmTask examine_effects(mob_living_carbon examiner = null)
    {
        await base.examine_effects(examiner);

        if (!IS_HERETIC(examiner))
        {
            to_chat(examiner, span_hypnophrase(I18n.T("You feel the rust. The rot.")));
            await examiner.add_mood_event("rusted_examine", typeof(datum_mood_event_eldritch_painting_rust_examine));
            return;
        }

        to_chat(examiner, span_notice(I18n.T("The painting fills you with resolve.")));
        await examiner.add_mood_event("rusted_examine", typeof(datum_mood_event_eldritch_painting_rust_heretic_examine));
    }
}
