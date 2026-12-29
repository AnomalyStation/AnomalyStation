// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/cosmic_expansion.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// Cosmic Expansion: a 5x5 domain of cosmic fields around the caster and a star mark on every creature within seven tiles.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/cosmic_expansion.dm:2
public partial class datum_action_cooldown_spell_conjure_cosmic_expansion : datum_action_cooldown_spell_conjure
{
    // tg: code/modules/antagonists/heretic/magic/cosmic_expansion.dm:30
    public override async DmTask<object> cast(atom cast_on_atom = null)
    {
        var cast_on = (mob_living)cast_on_atom;
        Dm.@new(expansion_effect, get_turf(cast_on));
        foreach (mob_living nearby_mob in Dm.each<mob_living>(range_through_floors(star_mark_range, cast_on)))
        {
            if (cast_on == nearby_mob || cast_on.buckled == nearby_mob || IS_HERETIC_OR_MONSTER(nearby_mob) || cast_on == summoner?.resolve())
                continue;
            await nearby_mob.apply_status_effect(typeof(datum_status_effect_star_mark), cast_on);
        }
        if (Dm.truthy(ascended) && Dm.length(summon_type) > 0)
        {
            foreach (turf cast_turf in Dm.each<turf>(get_turfs(get_turf(cast_on))))
                create_cosmic_field(cast_turf, owner as mob_living, summon_type[1] as Type);
        }
        return await base.cast(cast_on);
    }

    // tg: code/modules/antagonists/heretic/magic/cosmic_expansion.dm:40
    public virtual DmList get_turfs(turf target_turf = null)
    {
        var target_turfs = Dm.list();
        foreach (object direction in Dm.each(GLOB.cardinals))
        {
            Dm.append(target_turfs, get_ranged_target_turf(target_turf, direction, 2));
            Dm.append(target_turfs, get_ranged_target_turf(target_turf, direction, 3));
        }
        return target_turfs;
    }

    // tg: code/modules/antagonists/heretic/magic/cosmic_expansion.dm:47
    public override async DmTask post_summon(atom summoned_object_atom = null, atom cast_on = null)
    {
        await base.post_summon(summoned_object_atom, cast_on);
        var summoned_object = (obj_effect_forcefield_cosmic_field)summoned_object_atom;
        if (isstargazer(owner))
        {
            summoned_object.slows_projectiles__proc();
            summoned_object.prevents_explosions();
            return;
        }
        var cosmic_passive = owner.has_status_effect(typeof(datum_status_effect_heretic_passive_cosmic)) as datum_status_effect_heretic_passive_cosmic;
        if (cosmic_passive == null)
            return;
        if (Dm.num(cosmic_passive.passive_level) > 1)
            summoned_object.prevents_explosions();
        if (Dm.num(cosmic_passive.passive_level) > 2)
            summoned_object.slows_projectiles__proc();
    }
}
