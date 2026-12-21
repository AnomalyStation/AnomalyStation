// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/aggressive_spread.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/aggressive_spread.dm:2
public partial class datum_action_cooldown_spell_aoe_rust_conversion : datum_action_cooldown_spell_aoe
{
    // tg: code/modules/antagonists/heretic/magic/aggressive_spread.dm:22
    public override async DmTask<object> before_cast(atom cast_on = null)
    {
        object dot = await base.before_cast(cast_on);
        if (Dm.truthy(Dm.bitand(dot, SPELL_CANCEL_CAST)))
            return dot;

        return SPELL_NO_IMMEDIATE_COOLDOWN;
    }

    // tg: code/modules/antagonists/heretic/magic/aggressive_spread.dm:29
    public override async DmTask after_cast(atom cast_on = null)
    {
        await base.after_cast(cast_on);
        var rust_passive = owner.has_status_effect(typeof(datum_status_effect_heretic_passive_rust)) as datum_status_effect_heretic_passive_rust;
        if (rust_passive == null)
        {
            StartCooldown(cooldown_time);
            return;
        }

        float new_cooldown = 35 * SECONDS - (Dm.num(rust_passive.passive_level) * 5 * SECONDS);
        StartCooldown(new_cooldown);
    }

    // tg: code/modules/antagonists/heretic/magic/aggressive_spread.dm:38
    public override DmList get_things_to_cast_on(atom center = null)
    {
        DmList things_to_convert = Dm.list();
        foreach (turf t in Dm.each<turf>(RANGE_TURFS(aoe_radius, center)))
            Dm.append(things_to_convert, t);

        // Also converts things right next to you.
        foreach (atom_movable nearby_movable in Dm.each<atom_movable>(view(1, center)))
        {
            if (nearby_movable == owner || !isstructure(nearby_movable))
                continue;
            Dm.append(things_to_convert, nearby_movable);
        }

        return things_to_convert;
    }

    // tg: code/modules/antagonists/heretic/magic/aggressive_spread.dm:50
    public override async DmTask cast_on_thing_in_aoe(atom victim = null, atom caster = null)
    {
        // We have less chance of rusting stuff that's further
        float distance_to_caster = Dm.num(get_dist(victim, caster));
        float chance_of_not_rusting = (max(distance_to_caster, 1) - 1) * 100 / (aoe_radius + 1);

        if (prob(chance_of_not_rusting))
            return;

        if (caster is mob_living living_caster)
            await living_caster.do_rust_heretic_act(victim);
        else
            await victim.rust_heretic_act();
    }
}
