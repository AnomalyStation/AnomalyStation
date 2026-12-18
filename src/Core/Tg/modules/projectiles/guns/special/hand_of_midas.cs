// Translated from tgstation (snapshot 1d99bd7f): code/modules/projectiles/guns/special/hand_of_midas.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the Hand of Midas, a one-shot magic pistol reloaded by draining the gold from a victim's blood (or with a gold
// coin), and its gold pellet that gives Midas Blight. The var blocks are generated (D111).

// Hand of Midas

// tg: code/modules/projectiles/guns/special/hand_of_midas.dm:3
public partial class obj_item_gun_magic_midas_hand : obj_item_gun_magic
{
    // tg: code/modules/projectiles/guns/special/hand_of_midas.dm:28
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        float gold_time_converted = gold_time_convert();
        Dm.append(ref dot, span_notice(I18n.T("Your next shot will inflict [] second[] of Midas Blight.", gold_time_converted, gold_time_converted == 1 ? "" : "s")));
        Dm.append(ref dot, span_notice(I18n.T("Right-Click on enemies to drain gold from their bloodstreams to reload [].", this)));
        Dm.append(ref dot, span_notice(I18n.T("[] can be reloaded using gold coins in a pinch.", this)));
        return dot;
    }

    // tg: code/modules/projectiles/guns/special/hand_of_midas.dm:35
    public override async DmTask shoot_with_empty_chamber(mob_living user = null)
    {
        await base.shoot_with_empty_chamber(user);
        balloon_alert(user, I18n.T("not enough gold"));
    }

    // Siphon gold from a victim, recharging our gun & removing their Midas Blight debuff in the process.
    // tg: code/modules/projectiles/guns/special/hand_of_midas.dm:40
    public override async DmTask<object> interact_with_atom_secondary(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!isliving(interacting_with))
            return ITEM_INTERACT_BLOCKING;
        return await suck_gold((mob_living)interacting_with, user);
    }

    // tg: code/modules/projectiles/guns/special/hand_of_midas.dm:45
    public override async DmTask<object> ranged_interact_with_atom_secondary(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!isliving(interacting_with) || !IN_GIVEN_RANGE(user, interacting_with, gold_suck_range))
            return ITEM_INTERACT_BLOCKING;
        return await suck_gold((mob_living)interacting_with, user);
    }

    // tg: code/modules/projectiles/guns/special/hand_of_midas.dm:50
    public virtual async DmTask<object> suck_gold(mob_living victim = null, mob_living user = null)
    {
        if (victim == user)
        {
            balloon_alert(user, I18n.T("can't siphon from self!"));
            return ITEM_INTERACT_BLOCKING;
        }
        if (victim.reagents == null)
            return ITEM_INTERACT_BLOCKING;
        float gold_amount = Dm.num(((datum_reagents)victim.reagents).get_reagent_amount(typeof(datum_reagent_gold), type_check: REAGENT_SUB_TYPE));
        if (!Dm.truthy(gold_amount))
        {
            balloon_alert(user, I18n.T("no gold in bloodstream!"));
            return ITEM_INTERACT_BLOCKING;
        }
        object gold_beam = user.Beam(victim, icon_state: "drain_gold");
        if (!Dm.truthy(await do_after(
            user: user,
            delay: 1 * SECONDS,
            target: victim,
            timed_action_flags: Dm.bitor(IGNORE_USER_LOC_CHANGE, IGNORE_TARGET_LOC_CHANGE),
            extra_checks: Dm.@new<datum_callback>(this, nameof(check_gold_range), user, victim))))
        {
            qdel(gold_beam);
            balloon_alert(user, I18n.T("link broken!"));
            return ITEM_INTERACT_BLOCKING;
        }
        handle_gold_charges(user, gold_amount);
        await ((datum_reagents)victim.reagents).remove_reagent(typeof(datum_reagent_gold), gold_amount, include_subtypes: TRUE);
        victim.remove_status_effect(typeof(datum_status_effect_midas_blight));
        qdel(gold_beam);
        return ITEM_INTERACT_SUCCESS;
    }

    // If we botch a shot, we have to start over again by inserting gold coins into the gun. Can only be done if it has no charges or gold.
    // tg: code/modules/projectiles/guns/special/hand_of_midas.dm:78
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (tool is not obj_item_coin_gold)
            return NONE;
        if (Dm.truthy(charges) || Dm.truthy(gold_timer))
        {
            balloon_alert(user, I18n.T("already loaded"));
            return ITEM_INTERACT_BLOCKING;
        }
        handle_gold_charges(user, 1.5f * SECONDS);
        qdel(tool);
        return ITEM_INTERACT_SUCCESS;
    }

    /// Handles recharging & inserting gold amount
    // tg: code/modules/projectiles/guns/special/hand_of_midas.dm:89
    public virtual void handle_gold_charges(object user = null, float gold_amount = 0)
    {
        gold_timer += gold_amount;
        float gold_time_converted = gold_time_convert();
        balloon_alert(user as mob, I18n.T("[] second[]", gold_time_converted, gold_time_converted == 1 ? "" : "s"));
        if (!Dm.truthy(charges))
            instant_recharge();
    }

    /// Converts our gold_timer to time in seconds, for various ballons/examines
    // tg: code/modules/projectiles/guns/special/hand_of_midas.dm:97
    public virtual float gold_time_convert()
    {
        return Dm.min(30 * SECONDS, Dm.round(gold_timer, 0.2f)) / 10;
    }

    /// Checks our range to the person we're sucking gold out of. Double the initial range, so you need to get in close to start.
    // tg: code/modules/projectiles/guns/special/hand_of_midas.dm:101
    public virtual object check_gold_range(mob_living user = null, mob_living victim = null)
    {
        return IN_GIVEN_RANGE(user, victim, gold_suck_range * 2) ? TRUE : FALSE;
    }

    // tg: code/modules/projectiles/guns/special/hand_of_midas.dm:104
    public override async DmTask<object> suicide_act(mob_living user = null)
    {
        if (!ishuman(user))
            return null;

        var victim = (mob_living_carbon_human)user;
        victim.visible_message(span_suicide(I18n.T("[] holds the barrel of [] to [] head, lighting the fuse. It looks like [] trying to commit suicide!", victim, this, victim.p_their(), user.p_theyre())));
        if (!Dm.truthy(await do_after(victim, 1.5f * SECONDS)))
            return SHAME;
        playsound(this, Dm.resource("sound/items/weapons/gun/rifle/shot.ogg"), 75, TRUE);
        to_chat(victim, span_danger(I18n.T("You don't even have the time to register the gunshot by the time your body has completely converted into a golden statue.")));
        DmList newcolors = Dm.list(rgb(206, 164, 50), rgb(146, 146, 139), rgb(28, 28, 28), rgb(0, 0, 0));
        await victim.petrify(INFINITY, FALSE, newcolors);
        playsound(victim, Dm.resource("sound/effects/coin2.ogg"), 75, TRUE);
        charges = 0;
        gold_timer = 0;
        return OXYLOSS;
    }
}

/// Turns people into gold
// tg: code/modules/projectiles/guns/special/hand_of_midas.dm:124
public partial class obj_projectile_magic_midas_round : obj_projectile_magic
{
    // tg: code/modules/projectiles/guns/special/hand_of_midas.dm:138
    public override async DmTask fire(object fire_angle = null, atom direct_target = null)
    {
        /// Transfer the gold energy to our bullet
        var my_gun = (obj_item_gun_magic_midas_hand)fired_from;
        gold_charge = my_gun.gold_timer;
        my_gun.gold_timer = 0;
        await base.fire(fire_angle, direct_target);
    }

    // Gives human targets Midas Blight.
    // tg: code/modules/projectiles/guns/special/hand_of_midas.dm:145
    public override async DmTask<object> on_hit(atom target = null, float? blocked = null, object pierce_hit = null)
    {
        blocked ??= 0;
        object dot = await base.on_hit(target, blocked, pierce_hit);
        if (!ishuman(target))
            return dot;
        var my_guy = (mob_living_carbon_human)target;
        if (!isskeleton(my_guy)) // No cheap farming
            await my_guy.apply_status_effect(typeof(datum_status_effect_midas_blight), Dm.min(30 * SECONDS, Dm.round(gold_charge, 0.2f))); // 100u gives 10 seconds
        return dot;
    }
}
