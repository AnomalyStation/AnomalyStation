// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/items/granters/magic/mindswap.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_items_granters_magic_mindswap;

namespace Anomaly.Core.Tg;

// The whole file; the var blocks are generated (D111).

// tg: code/game/objects/items/granters/magic/mindswap.dm:1
public partial class obj_item_book_granter_action_spell_mindswap : obj_item_book_granter_action_spell
{
    // tg: code/game/objects/items/granters/magic/mindswap.dm:18
    // The DM override names no parameter and calls ..(), which passes the call's arguments on, so the user is passed here.
    public override async DmTask on_reading_finished(mob_living user = null)
    {
        await base.on_reading_finished(user);
        visible_message(span_notice(I18n.T(Tx.begins_to_shake_and_shift, this)));
        action_name = (string)pick(
            "fireball",
            "smoke",
            "blind",
            "forcewall",
            "knock",
            "barnyard",
            "charge");
        icon_state = Dm.text("book[]", action_name);
        name = I18n.Kept(Tx.spellbook_of, action_name);
    }

    // tg: code/game/objects/items/granters/magic/mindswap.dm:33
    public override async DmTask recoil(mob_living user = null)
    {
        await base.recoil(user);
        var real_stored_swap = stored_swap_ref?.resolve() as mob_living;
        if (QDELETED(real_stored_swap))
        {
            stored_swap_ref = WEAKREF(user) as datum_weakref;
            to_chat(user, span_warning(I18n.T(Tx.for_a_moment_you_feel_like_you)));
            return;
        }
        if (real_stored_swap.stat == DEAD)
        {
            stored_swap_ref = null;
            return;
        }
        if (real_stored_swap == user)
        {
            to_chat(user, span_notice(I18n.T(Tx.you_stare_at_the_book_some_more)));
            return;
        }

        var swapper = Dm.@new<datum_action_cooldown_spell_pointed_mind_transfer>(this);

        if (Dm.truthy(await swapper.swap_minds(user, real_stored_swap)))
        {
            to_chat(user, span_warning(I18n.T(Tx.youre_suddenly_somewhere_else_and_someon)));
            to_chat(real_stored_swap, span_warning(I18n.T(Tx.suddenly_youre_staring_at_again_where_ar, this)));
        }
        else
        {
            // if the mind_transfer failed to transfer mobs (likely due to the target being catatonic).
            user.visible_message(span_warning(I18n.T(Tx.fizzles_slightly_as_it_stops_glowing, this)));
        }

        stored_swap_ref = null;
    }
}
