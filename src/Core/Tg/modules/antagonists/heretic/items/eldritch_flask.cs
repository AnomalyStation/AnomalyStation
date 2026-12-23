// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/eldritch_flask.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The flask of eldritch essence is data only (its type is live from the generated block); this file holds the phylactery of
// damnation, the ether of the newborn and its slumber.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_items_eldritch_flask;

namespace Anomaly.Core.Tg;

// Unique bottle that lets you instantly draw blood from a victim
// tg: code/modules/antagonists/heretic/items/eldritch_flask.dm:12
public partial class obj_item_reagent_containers_cup_phylactery : obj_item_reagent_containers_cup
{
    // tg: code/modules/antagonists/heretic/items/eldritch_flask.dm:24
    public override async DmTask<object> interact_with_atom_secondary(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        atom target = interacting_with;
        if (!(drain_cooldown <= world.time)) // !COOLDOWN_FINISHED(src, drain_cooldown)
        {
            user.balloon_alert(user, I18n.T(Tx.cant_steal_so_fast));
            return NONE;
        }
        if (target is not mob_living living_target)
            return NONE;
        user.changeNext_move(CLICK_CD_MELEE);
        if (living_target == user)
            return ITEM_INTERACT_BLOCKING;
        var holder = (datum_reagents)reagents;
        if (holder.total_volume >= holder.maximum_volume)
        {
            to_chat(user, span_notice(I18n.T(Tx.is_full, this)));
            return ITEM_INTERACT_BLOCKING;
        }
        if (Dm.truthy(living_target.can_block_magic(MAGIC_RESISTANCE_HOLY)))
        {
            to_chat(user, span_warning(I18n.T(Tx.you_are_unable_to_draw_any_blood, living_target)));
            drain_cooldown = world.time + 5 * SECONDS; // COOLDOWN_START(src, drain_cooldown, 5 SECONDS)
            to_chat(living_target, span_warning(I18n.T(Tx.you_feel_a_force_attempt_to_steal)));
            return ITEM_INTERACT_BLOCKING;
        }
        float drawn_amount = min(holder.maximum_volume - holder.total_volume, 5);
        if (Dm.truthy(await living_target.transfer_blood_to(this, drawn_amount)))
        {
            to_chat(user, span_notice(I18n.T(Tx.you_take_a_blood_sample_from, living_target)));
            to_chat(living_target, span_warning(I18n.T(Tx.you_feel_a_tiny_prick)));
            drain_cooldown = world.time + 5 * SECONDS; // COOLDOWN_START(src, drain_cooldown, 5 SECONDS)
            playsound(this, Dm.resource("sound/effects/chemistry/catalyst.ogg"), 20, TRUE, extrarange: SILENCED_SOUND_EXTRARANGE, falloff_exponent: 10);
        }
        else
        {
            to_chat(user, span_warning(I18n.T(Tx.you_are_unable_to_draw_any_blood, living_target)));
        }
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/antagonists/heretic/items/eldritch_flask.dm:52
    public override async DmTask<object> ranged_interact_with_atom_secondary(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (get_dist(user, interacting_with) <= 30)
            return await interact_with_atom_secondary(interacting_with, user, modifiers);
        return await base.ranged_interact_with_atom_secondary(interacting_with, user, modifiers);
    }

    // tg: code/modules/antagonists/heretic/items/eldritch_flask.dm:57
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        object dot = await base.update_icon_state(__extra);
        float total = ((datum_reagents)reagents).total_volume;
        if (total == 0)
            icon_state = Dm.str(base_icon_state);
        else if (total >= 0.1f && total <= 5)
            icon_state = Dm.str(base_icon_state) + "_1";
        else if (total >= 5.1f && total <= 10)
            icon_state = Dm.str(base_icon_state) + "_2";
        return dot;
    }
}

// Funny potion that is basically an aheal. The downside is that it puts you to sleep for a minute.
// tg: code/modules/antagonists/heretic/items/eldritch_flask.dm:68
public partial class obj_item_ether : obj_item
{
    // tg: code/modules/antagonists/heretic/items/eldritch_flask.dm:74
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_self(user, modifiers, __extra);
        var living_user = (mob_living)user;
        await living_user.revive(HEAL_ALL);
        foreach (obj_item_implant to_remove in Dm.each<obj_item_implant>(living_user.implants))
            await to_remove.removed(living_user);

        await living_user.apply_status_effect(typeof(datum_status_effect_eldritch_sleep));
        await living_user.SetSleeping(60 * SECONDS);
        qdel(this);
        return dot;
    }
}

// tg: code/modules/antagonists/heretic/items/eldritch_flask.dm:84
public partial class datum_status_effect_eldritch_sleep : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/items/eldritch_flask.dm:94
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        owner.add_traits(sleeping_traits, TRAIT_STATUS_EFFECT(id));
        await owner.apply_status_effect(typeof(datum_status_effect_grouped_stasis), STASIS_ELDRITCH_ETHER);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/eldritch_flask.dm:99
    public override async DmTask<object> on_remove()
    {
        await owner.SetSleeping(0); // Wake up bookworm, we have some heathens to burn
        owner.remove_traits(sleeping_traits, TRAIT_STATUS_EFFECT(id));
        if (owner.reagents is datum_reagents owner_reagents)
            await owner_reagents.remove_all(100); // If someone gives you over 100 units of poison while you sleep then you deserve this L
        owner.remove_status_effect(typeof(datum_status_effect_grouped_stasis), STASIS_ELDRITCH_ETHER);
        return null;
    }
}
