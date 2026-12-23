// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/wizard/equipment/chuunibyou_spell.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_wizard_equipment_chuunibyou_spell;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/wizard/equipment/chuunibyou_spell.dm:1
public partial class datum_action_cooldown_spell_chuuni_invocations : datum_action_cooldown_spell
{
    // tg: code/modules/antagonists/wizard/equipment/chuunibyou_spell.dm:15
    public override async DmTask<object> cast(atom cast_on = null)
    {
        var result = await base.cast(cast_on);
        var target = (mob_living)cast_on;
        to_chat(target, span_green(I18n.T(Tx.you_focus_your_arcane_knowledge_into_a)));
        if (!Dm.truthy(await do_after(target, 5 * SECONDS)))
        {
            to_chat(target, span_warning(I18n.T(Tx.your_focus_is_broken_and_the_episodic)));
            return result;
        }
        playsound(target, Dm.resource("sound/effects/bamf.ogg"), 75, TRUE, 5);
        to_chat(target, span_danger(I18n.T(Tx.you_feel_your_very_essense_binding_to)));
        await target.AddComponent(typeof(datum_component_chuunibyou));

        if (target is mob_living_carbon_human human_cast_on)
        {
            await human_cast_on.dropItemToGround(human_cast_on.glasses);
            if (human_cast_on.head is obj_item_clothing_head_wizard wizhat)
            {
                to_chat(human_cast_on, span_notice(I18n.T(Tx.your_transforms_into_an_eyepatch, wizhat)));
                qdel(wizhat);
            }
            else
            {
                to_chat(human_cast_on, span_notice(I18n.T(Tx.an_eyepatch_pops_into_existence_over_one)));
            }
            await human_cast_on.equip_to_slot_or_del(Dm.@new<obj_item_clothing_glasses_eyepatch_medical_chuuni>(human_cast_on), ITEM_SLOT_EYES);
        }
        qdel(this);
        return result;
    }
}
