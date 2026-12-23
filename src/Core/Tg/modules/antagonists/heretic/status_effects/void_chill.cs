// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/status_effects/void_chill.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_status_effects_void_chill;

namespace Anomaly.Core.Tg;

/*!
 * Contains the "Void Chill" status effect. Harmful debuff which freezes and slows down non-heretics
 * Cannot affect silicons (How are you gonna freeze a robot?)
 */
// tg: code/modules/antagonists/heretic/status_effects/void_chill.dm:5
public partial class datum_status_effect_void_chill : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/void_chill.dm:19
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        object dot = await base.on_creation(new_owner, __extra);
        // on_apply refused (a heretic, a silicon, an anti-magic wearer): the effect is already gone.
        // tg keeps going here and tints whoever refused it.
        if (QDELETED(this) || owner == null)
            return dot;

        RegisterSignal(owner, COMSIG_ATOM_UPDATE_OVERLAYS, nameof(update_stacks_overlay));
        set_stacks(Dm.arg(__extra, 0));
        await owner.add_atom_colour(COLOR_BLUE_LIGHT, TEMPORARY_COLOUR_PRIORITY);
        await owner.update_icon(UPDATE_OVERLAYS);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/void_chill.dm:26
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        if (Dm.truthy(owner.can_block_magic()))
            return FALSE;
        if (issilicon(owner))
            return FALSE;
        if (IS_HERETIC_OR_MONSTER(owner))
            return FALSE;
        await DmTask.CompletedTask;
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/status_effects/void_chill.dm:34
    public override async DmTask<object> on_remove()
    {
        await owner.update_icon(UPDATE_OVERLAYS);
        await owner.remove_atom_colour(TEMPORARY_COLOUR_PRIORITY, COLOR_BLUE_LIGHT);
        owner.remove_movespeed_modifier(typeof(datum_movespeed_modifier_void_chill));
        owner.remove_alt_appearance("heretic_status");
        REMOVE_TRAIT(owner, TRAIT_HYPOTHERMIC, TRAIT_STATUS_EFFECT(id));
        UnregisterSignal(owner, COMSIG_ATOM_UPDATE_OVERLAYS);
        return await base.on_remove();
    }

    // tg: code/modules/antagonists/heretic/status_effects/void_chill.dm:43
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        object dot = await base.tick(seconds_between_ticks);
        owner.adjust_bodytemperature(-12 * Dm.num(stacks) * Dm.num(seconds_between_ticks));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/void_chill.dm:46
    [DmParams("effect", "new_stacks", "forced")]
    public override async DmTask refresh(object effect = null, params object[] __extra)
    {
        object new_stacks = Dm.arg(__extra, 0);
        await base.refresh(effect, __extra);
        if (Dm.truthy(Dm.arg(__extra, 1)))
            set_stacks(new_stacks);
        else
            adjust_stacks(new_stacks);
        await owner.update_icon(UPDATE_OVERLAYS);
    }

    /// Updates the overlay that gets applied on our victim
    // tg: code/modules/antagonists/heretic/status_effects/void_chill.dm:54
    public virtual void update_stacks_overlay(atom parent_atom = null, DmList overlays = null)
    {
        linked_alert?.update_appearance(Dm.bitor(UPDATE_ICON_STATE, UPDATE_DESC));
        owner.remove_alt_appearance("heretic_status");
        stacks_overlay = Dm.image(Dm.resource("icons/effects/effects.dmi"), owner, "void_chill_partial");
        if (Dm.num(stacks) >= 5)
            stacks_overlay = Dm.image(Dm.resource("icons/effects/effects.dmi"), owner, "void_chill_oh_fuck");
        owner.add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_heretic), "heretic_status", stacks_overlay, NONE);
    }

    // tg: code/modules/antagonists/heretic/status_effects/void_chill.dm:69
    public virtual void set_stacks(object new_stacks = null)
    {
        stacks = max(0, min(stack_limit, Dm.num(new_stacks)));
        update_movespeed(stacks);
    }

    // tg: code/modules/antagonists/heretic/status_effects/void_chill.dm:73
    public virtual void adjust_stacks(object new_stacks = null)
    {
        stacks = max(0, min(stack_limit, Dm.num(stacks) + Dm.num(new_stacks)));
        update_movespeed(stacks);
        if (Dm.num(stacks) >= 5)
            ADD_TRAIT(owner, TRAIT_HYPOTHERMIC, TRAIT_STATUS_EFFECT(id));
    }

    /// Updates the movespeed of owner based on the amount of stacks of the debuff
    // tg: code/modules/antagonists/heretic/status_effects/void_chill.dm:80
    public virtual void update_movespeed(object stacks = null)
    {
        Waiting.NoSleep(owner.add_movespeed_modifier(typeof(datum_movespeed_modifier_void_chill), update: TRUE));
        Waiting.NoSleep(owner.add_or_update_variable_movespeed_modifier(typeof(datum_movespeed_modifier_void_chill), update: TRUE, multiplicative_slowdown: 0.5f * Dm.num(stacks)));
        if (linked_alert != null)
            linked_alert.maptext = MAPTEXT_TINY_UNICODE(Dm.text("<span style='text-align:center'>[]</span>", stacks));
    }
}

// tg: code/modules/antagonists/heretic/status_effects/void_chill.dm:90
public partial class datum_status_effect_void_chill_lasting : datum_status_effect_void_chill
{
}

//---- Screen alert
// tg: code/modules/antagonists/heretic/status_effects/void_chill.dm:99
public partial class atom_movable_screen_alert_status_effect_void_chill : atom_movable_screen_alert_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/void_chill.dm:105
    public override async DmTask<object> update_overlays(params object[] __extra)
    {
        if (attached_effect is not datum_status_effect_void_chill chill_effect)
            return await base.update_overlays(__extra);
        if (Dm.num(chill_effect.stacks) >= 5)
            overlay_state = "void_chill_oh_fuck";
        return await base.update_overlays(__extra);
    }

    // tg: code/modules/antagonists/heretic/status_effects/void_chill.dm:110
    public override object update_desc(float? updates = null)
    {
        object dot = base.update_desc(updates);
        if (attached_effect is not datum_status_effect_void_chill chill_effect)
            return dot;
        if (Dm.num(chill_effect.stacks) >= 5)
            desc = I18n.T(Tx.you_had_your_chance_to_run_now);
        return dot;
    }
}
