// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/burglar_finesse.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_burglar_finesse;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/burglar_finesse.dm:1
public partial class datum_action_cooldown_spell_pointed_burglar_finesse : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/antagonists/heretic/magic/burglar_finesse.dm:17
    public override async DmTask<object> is_valid_target(atom cast_on = null)
    {
        if (cast_on is not mob_living_carbon_human human)
            return FALSE;
        var back_item = human.get_item_by_slot(ITEM_SLOT_BACK) as obj_item;
        return Dm.truthy(await base.is_valid_target(cast_on)) && back_item?.atom_storage != null ? TRUE : FALSE;
    }

    // tg: code/modules/antagonists/heretic/magic/burglar_finesse.dm:23
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);
        var victim = (mob_living_carbon_human)cast_on;
        if (Dm.truthy(victim.can_block_magic(antimagic_flags)))
        {
            to_chat(victim, span_danger(I18n.T(Tx.you_feel_a_light_tug_but_are)));
            to_chat(owner, span_danger(I18n.T(Tx.is_protected_by_holy_forces, victim)));
            return FALSE;
        }

        var storage_item = victim.get_item_by_slot(ITEM_SLOT_BACK) as obj_item;
        if (storage_item == null)
            return FALSE;

        var item = pick(storage_item.atom_storage.return_inv(recursive: FALSE)) as obj_item;
        if (item == null)
            return FALSE;

        to_chat(victim, span_warning(I18n.T(Tx.your_feels_lighter, storage_item)));
        to_chat(owner, span_notice(I18n.T(Tx.with_a_blink_you_pull_out_of, item, victim, victim.p_s(), storage_item)));
        await (owner as mob).put_in_active_hand(item);
        return dot;
    }
}
