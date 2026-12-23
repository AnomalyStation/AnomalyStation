// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/voidwalker/voidwalker_loot.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_voidwalker_voidwalker_loot;

namespace Anomaly.Core.Tg;

// The whole file: what a dead voidwalker leaves, the cosmic skull that gives its starer the stable voided trauma (and a second stare
// the void eater arm), the void eater, and the glass shards spawner. The var blocks and the glass debris spawner are generated.

/// Gives someone the stable voided trauma and then self destructs
// tg: code/modules/antagonists/voidwalker/voidwalker_loot.dm:2
public partial class obj_item_clothing_head_helmet_skull_cosmic : obj_item_clothing_head_helmet_skull
{
    // tg: code/modules/antagonists/voidwalker/voidwalker_loot.dm:16
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_self(user, modifiers, __extra);

        if (istype(user, typeof(mob_living_basic_voidwalker)))
        {
            to_chat(user, span_bolddanger(I18n.T(Tx.oh_god_noo_whyyyyyyyyy_who_would_do)));
            return dot;
        }

        if (!Dm.truthy(uses) || !ishuman(user))
            return dot;

        to_chat(user, span_purple(I18n.T(Tx.you_begin_staring_into, this)));

        if (!Dm.truthy(await do_after(user, 10 * SECONDS, this)))
            return dot;

        uses--;
        if (uses <= 0)
        {
            icon_state = drained_icon_state;
            light_on = FALSE;
        }

        var starer = (mob_living_carbon_human)user;

        if (Dm.truthy(starer.has_trauma_type(typeof(datum_brain_trauma_voided_stable))))
        {
            await starer.put_in_hands(Dm.@new<obj_item_void_eater>(), TRUE, forced: TRUE);
            playsound(starer, Dm.resource("sound/effects/blob/blobattack.ogg"), 60, TRUE);
        }
        else
        {
            starer.cure_trauma_type(typeof(datum_brain_trauma_voided)); //this wouldn't make much sense to have anymore
            await starer.gain_trauma(typeof(datum_brain_trauma_voided_stable));
        }

        to_chat(user, span_purple(I18n.T(Tx.and_a_whole_world_opens_up_to)));
        playsound(get_turf(user), Dm.resource("sound/effects/curse/curse5.ogg"), 60);
        return dot;
    }
}

/**
 * An armblade that pops windows
 */
// tg: code/modules/antagonists/voidwalker/voidwalker_loot.dm:51
public partial class obj_item_void_eater : obj_item
{
    // tg: code/modules/antagonists/voidwalker/voidwalker_loot.dm:71
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        ADD_TRAIT(this, TRAIT_NODROP, HAND_REPLACEMENT_TRAIT);
        Waiting.NoSleep(AddComponent(typeof(datum_component_temporary_glass_shatterer)));
        return dot;
    }
}

// tg: code/modules/antagonists/voidwalker/voidwalker_loot.dm:77
public partial class obj_effect_spawner_random_glass_shards : obj_effect_spawner_random
{
    // tg: code/modules/antagonists/voidwalker/voidwalker_loot.dm:86
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        spawn_loot_count = rand(min_spawn, max_spawn);

        return base.Initialize(mapload, __extra);
    }
}
