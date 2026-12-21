// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/status_effects/mark_effects.dm
// (the base mark; each path's mark comes with its path)
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:1
public partial class datum_status_effect_eldritch
{
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:14
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        marked_underlay = mutable_appearance(effect_icon, effect_icon_state, BELOW_MOB_LAYER) as mutable_appearance;
        return await base.on_creation(new_owner, __extra);
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:18
    public override object Destroy(float? force = null)
    {
        qdel(marked_underlay);
        marked_underlay = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:22
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        if (owner.mob_size >= MOB_SIZE_HUMAN)
        {
            RegisterSignal(owner, COMSIG_ATOM_UPDATE_OVERLAYS, nameof(update_owner_underlay));
            await owner.update_icon(UPDATE_OVERLAYS);
            return TRUE;
        }
        return FALSE;
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:29
    public override async DmTask<object> on_remove()
    {
        UnregisterSignal(owner, COMSIG_ATOM_UPDATE_OVERLAYS);
        await owner.update_icon(UPDATE_OVERLAYS);
        return await base.on_remove();
    }

    // We WANT to call on_remove when replaced, else effects might not be cleaned up in the case where a mark is applied while a
    // different mark is active.
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:35
    public override async DmTask be_replaced()
    {
        qdel(this);
        await DmTask.CompletedTask;
    }

    /// Signal proc for COMSIG_ATOM_UPDATE_OVERLAYS: adds the generated mark overlay to the afflicted.
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:43
    public virtual void update_owner_underlay(atom source = null, DmList overlays = null)
    {
        Dm.append(overlays, marked_underlay);
    }

    /// Called when the mark is activated by the heretic.
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:51
    public virtual async DmTask on_effect()
    {
        playsound(owner, Dm.resource("sound/effects/magic/repulse.ogg"), 75, TRUE);
        qdel(this); //what happens when this is procced.
    }
}

// MARK OF ASH
// tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:74
public partial class datum_status_effect_eldritch_ash : datum_status_effect_eldritch
{
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:79
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        object dot = await base.on_creation(new_owner, __extra);
        repetitions = max(1, Dm.num(Dm.arg(__extra, 0) ?? 5));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:83
    public override async DmTask on_effect()
    {
        if (owner is mob_living_carbon carbon_owner)
        {
            await carbon_owner.adjust_stamina_loss(6 * repetitions); // first one = 30 stam
            await carbon_owner.adjust_fire_loss(3 * repetitions); // first one = 15 burn
            foreach (mob_living_carbon victim in Dm.each<mob_living_carbon>(shuffle(range(1, carbon_owner))))
            {
                if (IS_HERETIC(victim) || victim == carbon_owner)
                    continue;
                await victim.apply_status_effect(type, repetitions - 1);
                break;
            }
        }

        await base.on_effect();
    }
}

// MARK OF VOID
// tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:108
public partial class datum_status_effect_eldritch_void : datum_status_effect_eldritch
{
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:111
    public override async DmTask on_effect()
    {
        await owner.apply_status_effect(typeof(datum_status_effect_void_chill), 3);
        await owner.adjust_silence(10 * SECONDS);
        await base.on_effect();
    }
}

// MARK OF RUST
// tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:98
public partial class datum_status_effect_eldritch_rust : datum_status_effect_eldritch
{
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:101
    public override async DmTask on_effect()
    {
        owner.adjust_disgust(100);
        await owner.adjust_confusion(10 * SECONDS);
        await base.on_effect();
    }
}

// MARK OF FLESH
// tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:61
public partial class datum_status_effect_eldritch_flesh : datum_status_effect_eldritch
{
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:64
    public override async DmTask on_effect()
    {
        if (ishuman(owner))
        {
            var human_owner = (mob_living_carbon_human)owner;
            var bodypart = pick(human_owner.get_bodyparts()) as obj_item_bodypart;
            await human_owner.cause_wound_of_type_and_severity(WOUND_SLASH, bodypart, WOUND_SEVERITY_SEVERE);
        }

        await base.on_effect();
    }
}
