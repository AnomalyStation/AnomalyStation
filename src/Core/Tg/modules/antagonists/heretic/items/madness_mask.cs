// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/madness_mask.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The abyssal mask the Mask of Madness ritual makes: worn, it drains the sanity and stamina of the heathens in view, and
// forced onto a heathen's face it cannot be taken off.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The spooky "void" / "abyssal" / "madness" mask for heretics.
// tg: code/modules/antagonists/heretic/items/madness_mask.dm:2
public partial class obj_item_clothing_mask_madness_mask : obj_item_clothing_mask
{
    // tg: code/modules/antagonists/heretic/items/madness_mask.dm:15
    public override object Destroy(float? force = null)
    {
        local_user = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/items/madness_mask.dm:19
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        DmList dot = await base.examine(user, __extra) as DmList ?? Dm.list();
        if (IS_HERETIC_OR_MONSTER(user))
        {
            Dm.append(ref dot, span_notice(I18n.T("Actively drains the sanity and stamina of nearby non-heretics when worn.")));
            Dm.append(ref dot, span_notice(I18n.T("If forced onto the face of a non-heretic, they will be unable to remove it willingly.")));
        }
        else
            Dm.append(ref dot, span_danger(I18n.T("The eyes fill you with dread... You best avoid it.")));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/madness_mask.dm:27
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (!Dm.truthy(Dm.bitand(slot, ITEM_SLOT_MASK)))
            return;
        if (!ishuman(user) || user.mind == null)
            return;

        local_user = (mob_living_carbon_human)user;
        START_PROCESSING(SSobj, this);

        if (IS_HERETIC_OR_MONSTER(user))
            return;

        ADD_TRAIT(this, TRAIT_NODROP, CLOTHING_TRAIT);
        to_chat(user, span_userdanger(I18n.T("[] clamps tightly to your face as you feel your soul draining away!", this)));
    }

    // tg: code/modules/antagonists/heretic/items/madness_mask.dm:42
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        local_user = null;
        STOP_PROCESSING(SSobj, this);
        REMOVE_TRAIT(this, TRAIT_NODROP, CLOTHING_TRAIT);
        return await base.dropped(user, silent, __extra);
    }

    // tg: code/modules/antagonists/heretic/items/madness_mask.dm:48
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (local_user == null)
            return PROCESS_KILL;

        if (IS_HERETIC_OR_MONSTER(local_user) && HAS_TRAIT(this, TRAIT_NODROP))
            REMOVE_TRAIT(this, TRAIT_NODROP, CLOTHING_TRAIT);

        foreach (mob_living_carbon_human human_in_range in Dm.each<mob_living_carbon_human>(view(local_user)))
        {
            if (IS_HERETIC_OR_MONSTER(human_in_range) || IS_UNCONSCIOUS(human_in_range) || Dm.truthy(human_in_range.is_blind()))
                continue;

            if (Dm.truthy(human_in_range.can_block_magic(Dm.bitor(MAGIC_RESISTANCE, MAGIC_RESISTANCE_MIND))))
                continue;

            Waiting.NoSleep(human_in_range.mob_mood.direct_sanity_drain(rand(-2, -20) * Dm.num(seconds_per_tick)));

            if (SPT_PROB(60, seconds_per_tick))
                Waiting.NoSleep(human_in_range.adjust_hallucinations_up_to(10 * SECONDS, 120 * SECONDS));

            if (SPT_PROB(40, seconds_per_tick))
                Waiting.NoSleep(human_in_range.set_jitter_if_lower(10 * SECONDS));

            if (Dm.num(human_in_range.get_stamina_loss()) <= 85 && SPT_PROB(30, seconds_per_tick))
            {
                Waiting.Detach(human_in_range.emote(pick("giggle", "laugh")));
                Waiting.NoSleep(human_in_range.adjust_stamina_loss(10));
            }

            if (SPT_PROB(25, seconds_per_tick))
                Waiting.NoSleep(human_in_range.set_dizzy_if_lower(10 * SECONDS));
        }
        return null;
    }
}
