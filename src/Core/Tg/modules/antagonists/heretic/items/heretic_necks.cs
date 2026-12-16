// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/heretic_necks.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The amber focus and the eldritch medallions. The crimson medallion (flesh) and the moon amulet (moon) wait for their paths.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/items/heretic_necks.dm:1
public partial class obj_item_clothing_neck_heretic_focus : obj_item_clothing_neck
{
    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:12
    [DmParams("user", "slot")]
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (!Dm.truthy(Dm.bitand(slot, ITEM_SLOT_NECK)) || !IS_HERETIC(user))
            return;
        START_PROCESSING(SSobj, this);
        spell_recharge_cd = world.time + cooldown_period; // COOLDOWN_START(src, spell_recharge_cd, cooldown_period)
    }

    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:19
    [DmParams("user")]
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        STOP_PROCESSING(SSobj, this);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:23
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (!(spell_recharge_cd <= world.time)) // !COOLDOWN_FINISHED(src, spell_recharge_cd)
            return null;

        if (loc is not mob_living wearer || !IS_HERETIC(wearer))
            return PROCESS_KILL;

        datum_antagonist_heretic our_heretic = GET_HERETIC(wearer);
        foreach (datum_heretic_knowledge_spell spell in Dm.each<datum_heretic_knowledge_spell>(our_heretic?.get_researched_knowledge()))
            Waiting.Detach(spell.add_charges(Dm.ceil(spell.max_charges * spell.focus_recharge_amount)));

        spell_recharge_cd = world.time + cooldown_period; // COOLDOWN_START(src, spell_recharge_cd, cooldown_period)
        return null;
    }
}

// tg: code/modules/antagonists/heretic/items/heretic_necks.dm:133
public partial class obj_item_clothing_neck_eldritch_amulet : obj_item_clothing_neck
{
    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:144
    [DmParams("user", "slot")]
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (!Dm.truthy(Dm.bitand(slot, ITEM_SLOT_NECK)))
            return;
        if (!ishuman(user) || !IS_HERETIC_OR_MONSTER(user))
            return;

        ADD_TRAIT(user, heretic_only_trait, Dm.text("[]_[]", CLOTHING_TRAIT, REF(this)));
    }

    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:153
    [DmParams("user")]
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        REMOVE_TRAIT(user, heretic_only_trait, Dm.text("[]_[]", CLOTHING_TRAIT, REF(this)));
        return dot;
    }
}
