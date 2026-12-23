// Translated from tgstation (snapshot 1d99bd7f): code/modules/projectiles/guns/magic/wands/wand_pax.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_projectiles_guns_magic_wands_wand_pax_self;

namespace Anomaly.Core.Tg;

// tg: code/modules/projectiles/guns/magic/wands/wand_pax.dm:4
public partial class obj_item_gun_magic_wand_pax : obj_item_gun_magic_wand
{
    // tg: code/modules/projectiles/guns/magic/wands/wand_pax.dm:21
    public override async DmTask zap_self(mob_living user = null, float? suicide = null)
    {
        if (!Dm.truthy(suicide))
            user.visible_message(span_notice(I18n.T(Tx.tenderly_kisses_own_wand, user, user.p_their())));
    }

    // tg: code/modules/projectiles/guns/magic/wands/wand_pax.dm:14
    public override async DmTask<object> fire_gun(atom target = null, object user = null, object flag = null, object @params = null)
    {
        var result = await base.fire_gun(target, user, flag, @params);
        if (!Dm.truthy(result))
            return result;
        var shooter = (mob_living)user;
        await shooter.apply_status_effect(typeof(datum_status_effect_pacify_visible), 30 * SECONDS); // Don't miss!
        await shooter.adjust_brute_loss(-30);
        return result;
    }

    // tg: code/modules/projectiles/guns/magic/wands/wand_pax.dm:25
    public override async DmTask<object> do_suicide(mob_living user = null)
    {
        await base.do_suicide(user);
        user.visible_message(span_suicide(I18n.T(Tx.but_cant_bring_to_hurt_anyone, user, user.p_themselves())));
        return SHAME;
    }
}

/// Default pacify status effect has no screen alert but this one does
// tg: code/modules/projectiles/guns/magic/wands/wand_pax.dm:49
public partial class datum_status_effect_pacify_visible : datum_status_effect_pacify
{
    // tg: code/modules/projectiles/guns/magic/wands/wand_pax.dm:52
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        if (!HAS_TRAIT(owner, TRAIT_PACIFISM))
            owner.visible_message(span_notice(I18n.T(Tx.seems_to_relax, owner)), span_notice(I18n.T(Tx.you_feel_your_muscles_loosen_and_your)));
        return await base.on_apply(__extra);
    }

    // tg: code/modules/projectiles/guns/magic/wands/wand_pax.dm:57
    public override async DmTask<object> on_remove()
    {
        object dot = await base.on_remove();
        // Might have it from somewhere else
        if (HAS_TRAIT(owner, TRAIT_PACIFISM))
            return dot;
        owner.visible_message(span_warning(I18n.T(Tx.suddenly_tenses_up, owner)), span_notice(I18n.T(Tx.you_suddenly_remember_that_violence_is_a)));
        return dot;
    }
}
