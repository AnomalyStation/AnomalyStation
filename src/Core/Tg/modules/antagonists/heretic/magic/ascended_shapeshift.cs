// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/ascended_shapeshift.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Given to ascended knock heretics, is a form of shapeshift that can turn into all 4 common heretic summons, and is not limited to 1 selection.
// tg: code/modules/antagonists/heretic/magic/ascended_shapeshift.dm:2
public partial class datum_action_cooldown_spell_shapeshift_eldritch_ascension : datum_action_cooldown_spell_shapeshift_eldritch
{
    // tg: code/modules/antagonists/heretic/magic/ascended_shapeshift.dm:18
    public override async DmTask<object> do_shapeshift(mob_living caster = null)
    {
        object dot = await base.do_shapeshift(caster);
        if (!Dm.truthy(dot))
            return dot;
        //buff our forms so this ascension ability isnt shit
        playsound(caster, Dm.resource("sound/effects/magic/demon_consume.ogg"), 50, TRUE);
        var monster = (mob_living)dot;
        // DEVIATION(DV1463): the see-through component is not ported.
        monster.maxHealth *= 1.5f;
        monster.health = monster.maxHealth;
        if (monster is mob_living_basic basic_monster)
        {
            basic_monster.melee_damage_lower = max(basic_monster.melee_damage_lower * 2, 40);
            basic_monster.melee_damage_upper = basic_monster.melee_damage_upper / 2;
        }
        monster.transform = Dm.@new<matrix>(monster.transform).Scale(1.5f);
        await monster.AddElement(typeof(datum_element_wall_tearer));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/ascended_shapeshift.dm:33
    public override object do_unshapeshift(mob_living caster = null)
    {
        object dot = base.do_unshapeshift(caster);
        shapeshift_type = null; //pick another loser
        return dot;
    }
}
