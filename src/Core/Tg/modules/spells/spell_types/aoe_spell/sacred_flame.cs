// Translated from tgstation (snapshot 1d99bd7f): code/modules/spells/spell_types/aoe_spell/sacred_flame.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_spells_spell_types_aoe_spell_sacred_flame;

namespace Anomaly.Core.Tg;

// tg: code/modules/spells/spell_types/aoe_spell/sacred_flame.dm:2
public partial class datum_action_cooldown_spell_aoe_sacred_flame : datum_action_cooldown_spell_aoe
{
    // tg: code/modules/spells/spell_types/aoe_spell/sacred_flame.dm:19
    public override DmList get_things_to_cast_on(atom center = null)
    {
        DmList things = Dm.list();
        foreach (var nearby_mob in Dm.each<mob_living>(view(aoe_radius, center)))
            Dm.append(ref things, nearby_mob);
        return things;
    }

    // tg: code/modules/spells/spell_types/aoe_spell/sacred_flame.dm:26
    public override async DmTask cast_on_thing_in_aoe(atom victim = null, atom caster = null)
    {
        var living_victim = (mob_living)victim;
        if (Dm.truthy(living_victim.can_block_magic(antimagic_flags)))
            return;

        await living_victim.adjust_fire_stacks(firestacks_to_give);
        // Let people who got afflicted know they're suddenly a matchstick, but skip the caster.
        if (victim != caster)
            to_chat(victim, span_warning(I18n.T(Tx.you_suddenly_feel_very_flammable)));
    }

    // tg: code/modules/spells/spell_types/aoe_spell/sacred_flame.dm:36
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);
        ((mob_living)cast_on).ignite_mob();
        to_chat(cast_on, span_danger(I18n.T(Tx.you_feel_a_roaring_flame_build_up)));
        return dot;
    }
}
