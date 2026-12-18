// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/structures/mawed_crucible.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The mawed crucible, a heretic structure that can create potions from bodyparts and organs.
// tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:2
public partial class obj_structure_destructible_eldritch_crucible : obj_structure_destructible
{
    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:22
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        break_message = span_warning(I18n.T("[] falls apart with a thud!", this));
        START_PROCESSING(SSobj, this);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:27
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (refill_cooldown > world.time) // COOLDOWN_TIMELEFT(src, refill_cooldown)
            return null;
        if (current_mass >= max_mass)
            return null;
        refill_cooldown = world.time + 30 * SECONDS; // COOLDOWN_START(src, refill_cooldown, 30 SECONDS)
        current_mass++;
        playsound(this, Dm.resource("sound/items/eatfood.ogg"), 100, TRUE);
        update_appearance(UPDATE_ICON_STATE);
        return null;
    }

    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:37
    public override async DmTask atom_deconstruct(float? disassembled = null)
    {
        disassembled ??= TRUE;
        // Create a spillage if we were destroyed with leftover mass
        if (current_mass != 0)
        {
            break_message = span_warning(I18n.T("[] falls apart with a thud, spilling shining extract everywhere!", this));
            turf our_turf = get_turf(this);

            Dm.@new<obj_effect_decal_cleanable_greenglow>(our_turf);
            foreach (turf nearby_turf in Dm.each<turf>(get_adjacent_open_turfs(our_turf)))
            {
                if (prob(10 * current_mass))
                    Dm.@new<obj_effect_decal_cleanable_greenglow>(nearby_turf);
            }
            playsound(our_turf, Dm.resource("sound/effects/bubbles/bubbles2.ogg"), 50, TRUE);
        }

        await base.atom_deconstruct(disassembled);
    }

    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:51
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        var dot = await base.examine(user, __extra) as DmList;
        if (!IS_HERETIC_OR_MONSTER(user) && !isobserver(user))
            return dot;

        if (current_mass > 0)
            Dm.append(dot, span_notice(I18n.T("You can refill an eldritch flask with this")));

        if (current_mass < max_mass)
        {
            float to_fill = max_mass - current_mass;
            Dm.append(dot, span_notice(to_fill == 1
                ? I18n.T("[] requires <b>[]</b> more organ or bodypart.", this, to_fill)
                : I18n.T("[] requires <b>[]</b> more organs or bodyparts.", this, to_fill)));
        }
        else
        {
            Dm.append(dot, span_boldnotice(I18n.T("[] is bubbling to the brim with viscous liquid, and is ready to use.", this)));
        }

        Dm.append(dot, span_notice(Dm.truthy(anchored)
            ? I18n.T("You can <b>unanchor and move</b> [] with a <b>Codex Cicatrix</b> or <b>Mansus Grasp</b>.", this)
            : I18n.T("You can <b>anchor in place</b> [] with a <b>Codex Cicatrix</b> or <b>Mansus Grasp</b>.", this)));
        Dm.append(dot, span_info(I18n.T("The following potions can be brewed:")));
        foreach (Type potion in Dm.each<Type>(subtypesof(typeof(obj_item_eldritch_potion))))
        {
            string potion_string = span_info("\tThe " + Dm.initial(potion, (obj_item_eldritch_potion p) => p.name) + " - " + Dm.initial(potion, (obj_item_eldritch_potion p) => p.crucible_tip));
            Dm.append(dot, potion_string);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:71
    public override object examine_status(mob user = null)
    {
        if (IS_HERETIC_OR_MONSTER(user) || isobserver(user))
            return span_notice(I18n.T("It's at <b>[]%</b> stability.", round(Dm.num(atom_integrity) * 100 / Dm.num(max_integrity))));
        return base.examine_status(user);
    }

    // no breaky herety thingy
    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:77
    public override DmTask<object> rust_heretic_act(object rust_strength = null) => DmTask<object>.FromResult(FALSE);

    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:80
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (tool is obj_item_codex_cicatrix || tool is obj_item_melee_touch_attack_mansus_fist)
        {
            playsound(this, Dm.resource("sound/items/deconstruct.ogg"), 30, TRUE, ignore_walls: FALSE);
            await set_anchored(!Dm.truthy(anchored) ? TRUE : FALSE);
            balloon_alert(user, Dm.truthy(anchored) ? I18n.T("anchored") : I18n.T("unanchored"));
            return ITEM_INTERACT_SUCCESS;
        }
        if (tool is obj_item_reagent_containers_cup_beaker_eldritch to_fill)
        {
            if (current_mass < max_mass)
            {
                balloon_alert(user, I18n.T("not full enough!"));
                return ITEM_INTERACT_SUCCESS;
            }
            var flask_reagents = (datum_reagents)to_fill.reagents;
            if (flask_reagents.total_volume >= flask_reagents.maximum_volume)
            {
                balloon_alert(user, I18n.T("flask is full!"));
                return ITEM_INTERACT_SUCCESS;
            }
            await flask_reagents.add_reagent(typeof(datum_reagent_eldritch), 50);
            do_item_attack_animation(this, used_item: tool, animation_type: ATTACK_ANIMATION_BLUNT);
            current_mass--;
            balloon_alert(user, I18n.T("refilled flask"));
            return ITEM_INTERACT_SUCCESS;
        }

        if (tool is obj_item_bodypart consumed_part)
        {
            if (!Dm.truthy(IS_ORGANIC_LIMB(consumed_part)))
            {
                balloon_alert(user, I18n.T("not organic!"));
                return ITEM_INTERACT_BLOCKING;
            }
            if (!IS_HERETIC_OR_MONSTER(user))
            {
                if (Dm.truthy(user.combat_mode))
                    return ITEM_INTERACT_SKIP_TO_ATTACK;
                await bite_the_hand(user as mob_living_carbon);
                return ITEM_INTERACT_SUCCESS;
            }
            consume_fuel(user, consumed_part);
            return ITEM_INTERACT_SUCCESS;
        }

        if (tool is obj_item_organ consumed_organ)
        {
            if (!Dm.truthy(IS_ORGANIC_ORGAN(consumed_organ)))
            {
                balloon_alert(user, I18n.T("not organic!"));
                return ITEM_INTERACT_BLOCKING;
            }
            if (Dm.truthy(Dm.bitand(consumed_organ.organ_flags, ORGAN_VITAL))) // Basically, don't eat organs like brains
            {
                balloon_alert(user, I18n.T("invalid organ!"));
                return ITEM_INTERACT_BLOCKING;
            }
            if (!IS_HERETIC_OR_MONSTER(user))
            {
                if (Dm.truthy(user.combat_mode))
                    return ITEM_INTERACT_SKIP_TO_ATTACK;
                await bite_the_hand(user as mob_living_carbon);
                return ITEM_INTERACT_SUCCESS;
            }
            consume_fuel(user, consumed_organ);
            return ITEM_INTERACT_SUCCESS;
        }

        return NONE;
    }

    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:131
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_hand(user, modifiers, __extra);
        if (Dm.truthy(dot))
            return dot;

        if (user is not mob_living living_user)
            return dot;

        if (!IS_HERETIC_OR_MONSTER(user))
        {
            if (user is mob_living_carbon carbon_user)
                await bite_the_hand(carbon_user);
            return TRUE;
        }

        if (Dm.truthy(in_use))
        {
            balloon_alert(user, I18n.T("in use!"));
            return TRUE;
        }

        if (current_mass < max_mass)
        {
            balloon_alert(user, I18n.T("not full enough!"));
            return TRUE;
        }

        Waiting.Detach(show_radial(living_user)); // INVOKE_ASYNC
        return TRUE;
    }

    /*
     * Wrapper for show_radial() to ensure in_use is enabled and disabled correctly.
     */
    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:158
    public virtual async DmTask show_radial(mob_living user = null)
    {
        in_use = TRUE;
        await create_potion(user);
        in_use = FALSE;
    }

    /*
     * Shows the user of radial of possible potions,
     * and create the potion they chose.
     */
    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:167
    public virtual async DmTask create_potion(mob_living user = null)
    {
        // tg caches these two lists in statics; they are cheap to build, so they are built per use here.
        DmList choices = Dm.list();
        DmList names_to_path = Dm.list();
        foreach (Type potion in Dm.each<Type>(subtypesof(typeof(obj_item_eldritch_potion))))
        {
            string potion_name = Dm.initial(potion, (obj_item_eldritch_potion p) => p.name);
            names_to_path[potion_name] = potion;
            choices[potion_name] = image(icon: Dm.initial(potion, (obj_item_eldritch_potion p) => p.icon), icon_state: Dm.initial(potion, (obj_item_eldritch_potion p) => p.icon_state));
        }

        object picked_choice = await show_radial_menu(user, this, choices, require_near: TRUE, tooltips: TRUE);

        if (picked_choice == null)
            return;

        var spawned_type = names_to_path[picked_choice] as Type;
        if (!ispath(spawned_type, typeof(obj_item_eldritch_potion)))
            CRASH(Dm.text("[] attempted to create a potion that wasn't an eldritch potion! (got: [])", type, spawned_type));

        var spawned_pot = Dm.@new(spawned_type, drop_location()) as obj_item;

        playsound(this, Dm.resource("sound/effects/desecration/desecration-02.ogg"), 75, TRUE);
        visible_message(span_notice(I18n.T("[]'s shining liquid drains into a flask, creating a []!", this, spawned_pot.name)));
        balloon_alert(user, I18n.T("potion created"));

        current_mass = 0;
        update_appearance(UPDATE_ICON_STATE);
    }

    /*
     * "Bites the hand that feeds it", except more literally.
     * Called when a non-heretic interacts with the crucible,
     * causing them to lose their active hand to it.
     */
    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:207
    public virtual async DmTask bite_the_hand(mob_living_carbon user = null)
    {
        if (user == null || HAS_TRAIT(user, TRAIT_NODISMEMBER))
            return;

        if (user.get_active_hand() is not obj_item_bodypart arm || QDELETED(arm))
            return;

        to_chat(user, span_userdanger(I18n.T("[] grabs your []!", this, arm.plaintext_zone)));
        await arm.dismember();
        consume_fuel(consumed: arm);
    }

    /*
     * Consumes an organ or bodypart and increases the mass of the crucible.
     * If feeder is supplied, gives some feedback.
     */
    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:223
    public virtual void consume_fuel(mob_living feeder = null, obj_item consumed = null)
    {
        if (current_mass >= max_mass)
        {
            if (feeder != null)
                balloon_alert(feeder, I18n.T("crucible full!"));
            return;
        }

        current_mass++;
        playsound(this, Dm.resource("sound/items/eatfood.ogg"), 100, TRUE);
        visible_message(span_notice(I18n.T("[] devours [] and fills itself with a little bit of liquid!", this, consumed)));

        if (feeder != null)
            balloon_alert(feeder, I18n.T("crubile fed ([] / [])", current_mass, max_mass));

        qdel(consumed);
        update_appearance(UPDATE_ICON_STATE);
    }

    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:239
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        icon_state = Dm.text("[][]", base_icon_state, current_mass == max_mass ? null : "_empty");
        return await base.update_icon_state(__extra);
    }
}

// Potions created by the mawed crucible.
// tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:244
public partial class obj_item_eldritch_potion : obj_item
{
    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:258
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        var dot = await base.examine(user, __extra) as DmList;
        if (!IS_HERETIC_OR_MONSTER(user) && !isobserver(user))
            return dot;

        Dm.append(dot, span_notice(crucible_tip));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:265
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_self(user, modifiers, __extra);
        if (Dm.truthy(dot))
            return dot;

        if (!iscarbon(user))
            return dot;

        if (!Dm.truthy(can_refresh) && Dm.truthy(((mob_living)user).has_status_effect(status_effect)))
            return dot;

        playsound(this, Dm.resource("sound/effects/bubbles/bubbles.ogg"), 50, TRUE);

        if (!IS_HERETIC_OR_MONSTER(user))
        {
            to_chat(user, span_danger(I18n.T("You down some of the liquid from []. The taste causes you to retch, and the glass vanishes.", this)));
            if (user.reagents is datum_reagents user_reagents)
                await user_reagents.add_reagent(typeof(datum_reagent_eldritch), 10);
            ((mob_living_carbon)user).adjust_disgust(50);
            qdel(this);
            return TRUE;
        }

        to_chat(user, span_notice(I18n.T("You drink the viscous liquid from [], causing the glass to dematerialize.", this)));
        await potion_effect(user);
        qdel(this);
        return TRUE;
    }

    /**
     * The effect of the potion, if it has any special one.
     * In general try not to override this
     * and utilize the status_effect var to make custom effects.
     */
    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:295
    public virtual async DmTask potion_effect(mob user = null)
    {
        var carbon_user = (mob_living_carbon)user;
        await carbon_user.apply_status_effect(status_effect);
    }
}

// tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:299
public partial class obj_item_eldritch_potion_crucible_soul : obj_item_eldritch_potion
{
    // tg: code/modules/antagonists/heretic/structures/mawed_crucible.dm:307
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        if (Dm.truthy(((mob_living)user).has_status_effect(typeof(datum_status_effect_crucible_soul_cooldown))))
        {
            balloon_alert(user, I18n.T("on cooldown!"));
            return TRUE;
        }
        return await base.attack_self(user, modifiers, __extra);
    }
}
