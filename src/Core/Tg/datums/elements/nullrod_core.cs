// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/nullrod_core.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_elements_nullrod_core;

namespace Anomaly.Core.Tg;

///Proxy element that attaches components, elements and traits that are common to more or less all nullrods.
// tg: code/datums/elements/nullrod_core.dm:2
public partial class datum_element_nullrod_core : datum_element
{
    /**
     * Called when the element is added to a datum. If the 'chaplain_spawnable' arg is TRUE and unit testing is enabled,
     * we check that the target is actually in the nullrod_variants global list
     */
    // tg: code/datums/elements/nullrod_core.dm:8
    [DmParams("target", "chaplain_spawnable", "rune_remove_line")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);
        if (target is not obj_item)
            return ELEMENT_INCOMPATIBLE;

        await target.AddComponent(typeof(datum_component_anti_magic), Dm.bitor(MAGIC_RESISTANCE, MAGIC_RESISTANCE_HOLY));
        object rune_remove_line = __extra.Length > 1 ? __extra[1] : "BEGONE FOUL MAGIKS!!";
        await target.AddComponent(typeof(datum_component_effect_remover),
            Dm.named("success_feedback", "You disrupt the magic of %THEEFFECT with %THEWEAPON."),
            Dm.named("success_forcesay", rune_remove_line),
            Dm.named("tip_text", I18n.T(Tx.clear_rune)),
            Dm.named("on_clear_callback", Dm.@new<datum_callback>(this, nameof(on_cult_rune_removed), target)),
            Dm.named("effects_we_clear", Dm.list(typeof(obj_effect_rune), typeof(obj_effect_heretic_rune), typeof(obj_effect_cosmic_rune))));
        await target.AddComponent(typeof(datum_component_cult_kill_tracker));
        await target.AddComponent(typeof(datum_component_bane), Dm.named("affected_biotypes", MOB_SPIRIT), Dm.named("added_damage", 25));
        ADD_TRAIT(target, TRAIT_NULLROD_ITEM, ELEMENT_TRAIT(type));
        return dot;
    }

    /// Callback for effect remover, invoked when a cult rune is cleared
    // tg: code/datums/elements/nullrod_core.dm:32
    public virtual void on_cult_rune_removed(obj_item nullrod = null, obj_effect target = null, mob_living user = null)
    {
        if (target is not obj_effect_rune target_rune)
            return;

        if (Dm.truthy(target_rune.log_when_erased))
            user.log_message(Dm.text("erased [] rune using []", target_rune.cultist_name, nullrod), LOG_GAME);
        SSshuttle.shuttle_purchase_requirements_met[SHUTTLE_UNLOCK_NARNAR] = TRUE;
    }
}
