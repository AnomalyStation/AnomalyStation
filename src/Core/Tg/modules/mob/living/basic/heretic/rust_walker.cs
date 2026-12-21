// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/heretic/rust_walker.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// Pretty simple mob which creates areas of rust and has a rust-creating projectile spell
// tg: code/modules/mob/living/basic/heretic/rust_walker.dm:2
public partial class mob_living_basic_heretic_summon_rust_walker : mob_living_basic_heretic_summon
{
    // tg: code/modules/mob/living/basic/heretic/rust_walker.dm:17
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_footstep), FOOTSTEP_MOB_RUST));

        grant_actions_by_list(Dm.list(
            Dm.kv(typeof(datum_action_cooldown_spell_aoe_rust_conversion), BB_GENERIC_ACTION),
            Dm.kv(typeof(datum_action_cooldown_spell_basic_projectile_rust_wave_short), BB_TARGETED_ACTION)));
        return dot;
    }

    // tg: code/modules/mob/living/basic/heretic/rust_walker.dm:27
    public override async DmTask setDir(object newdir = null)
    {
        await base.setDir(newdir);
        update_appearance(UPDATE_ICON_STATE);
    }

    // tg: code/modules/mob/living/basic/heretic/rust_walker.dm:31
    public override async DmTask do_rust_heretic_act(atom target = null)
    {
        await target.rust_heretic_act(RUST_RESISTANCE_TITANIUM);
    }

    // tg: code/modules/mob/living/basic/heretic/rust_walker.dm:34
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        object dot = await base.update_icon_state(__extra);
        if (stat == DEAD) // We usually delete on death but just in case
            return dot;
        if (Dm.truthy(Dm.bitand(dir, NORTH)))
            icon_state = Dm.text("[]_n", base_icon_state);
        else if (Dm.truthy(Dm.bitand(dir, SOUTH)))
            icon_state = Dm.text("[]_s", base_icon_state);
        icon_living = icon_state;
        return dot;
    }

    // tg: code/modules/mob/living/basic/heretic/rust_walker.dm:44
    public override object Life(object seconds_per_tick = null, params object[] __extra)
    {
        object dot = base.Life(seconds_per_tick, __extra);
        if (!Dm.truthy(dot)) //dead or deleted
            return dot;
        var our_turf = get_turf(this);
        if (HAS_TRAIT(our_turf, TRAIT_RUSTY))
            Waiting.NoSleep(adjust_brute_loss(-3 * Dm.num(seconds_per_tick)));
        return dot;
    }
}
