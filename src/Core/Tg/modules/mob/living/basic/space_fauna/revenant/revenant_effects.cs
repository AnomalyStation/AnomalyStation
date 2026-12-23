// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/revenant/revenant_effects.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_space_fauna_revenant_revenant_effects;

namespace Anomaly.Core.Tg;

// The whole file: the revenant's statuses. Revealed makes it visible to everyone and hurtable and stops its walking through
// walls; inhibited stops its essence regenerating and its spells; its paralysis roots it in place. The var blocks are generated
// (D111).
// tg's on_apply calls `owner.orbiting?.end_orbit(src)` with the status effect as the orbiter: the orbiter component finds no
// such orbiter and ends nothing, so the call is left out here (the revenant's own on_move ends an orbit that would carry it onto
// salt or a blessed tile).

/// Parent type for all unique revenant status effects
// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_effects.dm:2
public partial class datum_status_effect_revenant : datum_status_effect
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_effects.dm:7
    [DmParams("new_owner", "duration")]
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        object duration = Dm.arg(__extra, 0);
        if (isnum(duration))
            this.duration = Dm.num(duration);
        return await base.on_creation(new_owner, __extra);
    }
}

// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_effects.dm:12
public partial class datum_status_effect_revenant_revealed : datum_status_effect_revenant
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_effects.dm:15
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        if (!Dm.truthy(dot))
            return FALSE;
        // owner.orbiting?.end_orbit(src): ends nothing (the header)

        ADD_TRAIT(owner, TRAIT_REVENANT_REVEALED, TRAIT_STATUS_EFFECT(id));
        owner.SetInvisibility(INVISIBILITY_NONE, GetType(), INVISIBILITY_PRIORITY_BASIC_ANTI_INVISIBILITY);
        owner.incorporeal_move = FALSE;
        owner.update_appearance(UPDATE_ICON);
        await owner.update_mob_action_buttons();
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_effects.dm:27
    public override async DmTask<object> on_remove()
    {
        REMOVE_TRAIT(owner, TRAIT_REVENANT_REVEALED, TRAIT_STATUS_EFFECT(id));

        owner.incorporeal_move = INCORPOREAL_MOVE_JAUNT;
        owner.RemoveInvisibility(GetType());
        owner.update_appearance(UPDATE_ICON);
        await owner.update_mob_action_buttons();
        return await base.on_remove();
    }
}

// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_effects.dm:36
public partial class datum_status_effect_revenant_inhibited : datum_status_effect_revenant
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_effects.dm:39
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        if (!Dm.truthy(dot))
            return FALSE;
        // owner.orbiting?.end_orbit(src): ends nothing (the header)

        ADD_TRAIT(owner, TRAIT_REVENANT_INHIBITED, TRAIT_STATUS_EFFECT(id));
        owner.update_appearance(UPDATE_ICON);

        owner.balloon_alert(owner, I18n.T(Tx.inhibited));
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_effects.dm:50
    public override async DmTask<object> on_remove()
    {
        REMOVE_TRAIT(owner, TRAIT_REVENANT_INHIBITED, TRAIT_STATUS_EFFECT(id));
        owner.update_appearance(UPDATE_ICON);

        owner.balloon_alert(owner, I18n.T(Tx.uninhibited));
        return await base.on_remove();
    }
}

// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_effects.dm:57
public partial class datum_status_effect_incapacitating_paralyzed_revenant : datum_status_effect_incapacitating_paralyzed
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_effects.dm:60
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        if (!Dm.truthy(dot))
            return FALSE;
        // owner.orbiting?.end_orbit(src): ends nothing (the header)

        ADD_TRAIT(owner, TRAIT_NO_TRANSFORM, TRAIT_STATUS_EFFECT(id));
        owner.balloon_alert(owner, I18n.T(Tx.cant_move));
        await owner.update_mob_action_buttons();
        owner.update_appearance(UPDATE_ICON);
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_effects.dm:71
    public override async DmTask<object> on_remove()
    {
        REMOVE_TRAIT(owner, TRAIT_NO_TRANSFORM, TRAIT_STATUS_EFFECT(id));
        await owner.update_mob_action_buttons();
        owner.balloon_alert(owner, I18n.T(Tx.can_move_again));

        return await base.on_remove();
    }
}
