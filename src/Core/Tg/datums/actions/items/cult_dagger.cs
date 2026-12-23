// Translated from tgstation (snapshot 1d99bd7f): code/datums/actions/items/cult_dagger.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_actions_items_cult_dagger;

namespace Anomaly.Core.Tg;

// The whole file: the ritual dagger's button. The var block is generated.

// tg: code/datums/actions/items/cult_dagger.dm:2
public partial class datum_action_item_action_cult_dagger : datum_action_item_action
{
    // tg: code/datums/actions/items/cult_dagger.dm:13
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        if (!Dm.truthy(IS_CULTIST(grant_to)))
            return null;

        return await base.Grant(grant_to, __extra);
    }

    // tg: code/datums/actions/items/cult_dagger.dm:19
    public override async DmTask<object> do_effect(object trigger_flags = null)
    {
        if (!isliving(owner))
        {
            to_chat(owner, span_warning(I18n.T(Tx.you_lack_the_necessary_living_force_for)));
            return FALSE;
        }

        var target_item = target as obj_item;
        var living_owner = owner as mob_living;
        if (Dm.truthy(Dm.@in(target, owner.held_items)))
        {
            await target_item.attack_self(owner);
            return TRUE;
        }

        if (Dm.truthy(await owner.can_equip(target_item, ITEM_SLOT_HANDS)))
        {
            await owner.temporarilyRemoveItemFromInventory(target_item);
            await owner.put_in_hands(target_item);
            await target_item.attack_self(owner);
            return TRUE;
        }

        if (Dm.num(living_owner.usable_hands) <= 0)
            to_chat(living_owner, span_warning(I18n.T(Tx.you_dont_have_any_usable_hands)));
        else
            to_chat(living_owner, span_warning(I18n.T(Tx.your_hands_are_full)));
        return FALSE;
    }
}
