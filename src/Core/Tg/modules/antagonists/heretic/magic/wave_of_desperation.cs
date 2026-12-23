// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/wave_of_desperation.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_wave_of_desperation;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/wave_of_desperation.dm:1
public partial class datum_action_cooldown_spell_aoe_wave_of_desperation : datum_action_cooldown_spell_aoe
{
    // tg: code/modules/antagonists/heretic/magic/wave_of_desperation.dm:20
    public override async DmTask<object> is_valid_target(atom cast_on = null)
    {
        return Dm.truthy(await base.is_valid_target(cast_on)) && cast_on is mob_living_carbon carbon
            && length(carbon.get_all_attached_restraints()) > 0 ? TRUE : FALSE;
    }

    // Before the cast, we do some small AOE damage around the caster
    // tg: code/modules/antagonists/heretic/magic/wave_of_desperation.dm:24
    public override async DmTask<object> before_cast(atom cast_on = null)
    {
        object dot = await base.before_cast(cast_on);
        if (Dm.truthy(Dm.bitand(dot, SPELL_CANCEL_CAST)))
            return dot;

        var caster = (mob_living_carbon)cast_on;
        foreach (obj_item restraint in Dm.each<obj_item>(caster.get_all_attached_restraints()))
        {
            caster.visible_message(span_danger(I18n.T(Tx.on_shatter, restraint, caster)));
            qdel(restraint);
        }

        await caster.apply_status_effect(typeof(datum_status_effect_heretic_lastresort));
        Dm.@new<obj_effect_temp_visual_knockblast>(get_turf(caster));

        foreach (mob_living victim in Dm.each<mob_living>(things_to_cast_on(caster, 1)))
        {
            await victim.AdjustKnockdown(3 * SECONDS);
            await victim.AdjustParalyzed(0.5f * SECONDS);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/wave_of_desperation.dm:40
    public override DmList get_things_to_cast_on(atom center = null) => things_to_cast_on(center, null);

    /// tg's get_things_to_cast_on with its radius_override argument, which before_cast passes for the adjacent knockdown.
    public virtual DmList things_to_cast_on(atom center, float? radius_override)
    {
        DmList dot = Dm.list();
        foreach (atom nearby in Dm.each<atom>(orange(Dm.truthy(radius_override) ? radius_override : aoe_radius, center)))
        {
            if (nearby == owner || nearby == center || nearby is area)
                continue;
            if (nearby is not mob)
            {
                Dm.append(dot, nearby);
                continue;
            }
            if (nearby is not mob_living nearby_mob || nearby_mob.loc is not turf)
                continue;
            if (IS_HERETIC_OR_MONSTER(nearby_mob))
                continue;
            if (Dm.truthy(nearby_mob.can_block_magic(antimagic_flags)))
                continue;

            Dm.append(dot, nearby_mob);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/wave_of_desperation.dm:58
    public override async DmTask cast_on_thing_in_aoe(atom victim = null, atom caster = null)
    {
        if (victim is not mob)
            owner.SEND_SIGNAL(COMSIG_HERETIC_MANSUS_GRASP_ATTACK_SECONDARY, Dm.list(owner, victim));

        if (victim is not atom_movable mover)
            return;

        if (Dm.truthy(mover.anchored))
            return;
        var our_turf = get_turf(caster);
        var throwtarget = get_edge_target_turf(our_turf as atom, get_dir(our_turf, get_step_away(mover, our_turf))) as atom;
        await mover.safe_throw_at(throwtarget, 3, 1, force: MOVE_FORCE_STRONG);
    }
}
