// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/space_dragon/dragon_breath.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_space_fauna_space_dragon_dragon_breath;

namespace Anomaly.Core.Tg;

// The whole file: the space dragon's fire breath, which invigorates the carp it burns, and the invigoration's status. The var
// blocks are generated.

/// A space dragon's fire breath, toasts lunch AND buffs your friends
// tg: code/modules/mob/living/basic/space_fauna/space_dragon/dragon_breath.dm:2
public partial class datum_action_cooldown_mob_cooldown_fire_breath_carp : datum_action_cooldown_mob_cooldown_fire_breath
{
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/dragon_breath.dm:10
    public override void on_burn_mob(mob_living barbecued = null, mob_living source = null)
    {
        if (!Dm.truthy(source.faction_check_atom(barbecued)))
        {
            base.on_burn_mob(barbecued, source);
            return;
        }
        to_chat(barbecued, span_notice(I18n.T(Tx.s_fiery_breath_fills_you_with_energy, source)));
        Waiting.NoSleep(barbecued.apply_status_effect(typeof(datum_status_effect_carp_invigoration)));
    }
}

/// Makes you run faster for the duration
// tg: code/modules/mob/living/basic/space_fauna/space_dragon/dragon_breath.dm:17
public partial class datum_status_effect_carp_invigoration : datum_status_effect
{
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/dragon_breath.dm:22
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        if (!Dm.truthy(dot))
            return dot;
        owner.add_filter("anger_glow", 3, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", COLOR_CARP_RIFT_RED), Dm.kv("size", 2)));
        await owner.add_movespeed_modifier(typeof(datum_movespeed_modifier_dragon_rage));
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/dragon_breath.dm:29
    public override async DmTask<object> on_remove()
    {
        owner.remove_filter("anger_glow");
        owner.remove_movespeed_modifier(typeof(datum_movespeed_modifier_dragon_rage));
        return null;
    }
}
