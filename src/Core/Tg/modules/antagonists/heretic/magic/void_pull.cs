// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/void_pull.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/void_pull.dm:1
public partial class datum_action_cooldown_spell_aoe_void_pull : datum_action_cooldown_spell_aoe
{
    // Before the cast, we do some small AOE damage around the caster
    // tg: code/modules/antagonists/heretic/magic/void_pull.dm:18
    public override async DmTask<object> before_cast(atom cast_on = null)
    {
        object dot = await base.before_cast(cast_on);
        if (Dm.truthy(Dm.bitand(dot, SPELL_CANCEL_CAST)))
            return dot;

        Dm.@new<obj_effect_temp_visual_voidin>(get_turf(cast_on));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/void_pull.dm:25
    public override DmList get_things_to_cast_on(atom center = null)
    {
        DmList things = Dm.list();
        foreach (mob_living nearby_mob in Dm.each<mob_living>(view(aoe_radius, center)))
        {
            if (nearby_mob == owner || nearby_mob == center)
                continue;
            // Don't grab people who are tucked away or something
            if (!isturf(nearby_mob.loc))
                continue;
            if (IS_HERETIC_OR_MONSTER(nearby_mob))
                continue;
            if (Dm.truthy(nearby_mob.can_block_magic(antimagic_flags)))
                continue;

            Dm.append(things, nearby_mob);
        }
        return things;
    }

    // For the actual cast, we microstun people nearby and pull them in
    // tg: code/modules/antagonists/heretic/magic/void_pull.dm:42
    public override async DmTask cast_on_thing_in_aoe(atom victim_atom = null, atom caster = null)
    {
        var victim = (mob_living)victim_atom;
        await victim.apply_damage(30, BRUTE, wound_bonus: CANT_WOUND);
        await victim.apply_status_effect(typeof(datum_status_effect_void_chill), 3);
        await victim.AdjustKnockdown(3 * SECONDS);
        await victim.AdjustParalyzed(0.5f * SECONDS);
        for (int i = 1; i <= 3; i++)
            await victim.forceMove(get_step_towards(victim, caster));
    }
}
