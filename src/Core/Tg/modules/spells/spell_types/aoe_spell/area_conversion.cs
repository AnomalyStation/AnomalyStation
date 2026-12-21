// Translated from tgstation (snapshot 1d99bd7f): code/modules/spells/spell_types/aoe_spell/area_conversion.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/spells/spell_types/aoe_spell/area_conversion.dm:1
public partial class datum_action_cooldown_spell_aoe_area_conversion : datum_action_cooldown_spell_aoe
{
    // tg: code/modules/spells/spell_types/aoe_spell/area_conversion.dm:18
    public override DmList get_things_to_cast_on(atom center = null)
    {
        return RANGE_TURFS(aoe_radius, center);
    }

    // tg: code/modules/spells/spell_types/aoe_spell/area_conversion.dm:21
    public override async DmTask cast_on_thing_in_aoe(atom victim = null, atom caster = null)
    {
        playsound(victim, Dm.resource("sound/items/tools/welder.ogg"), 75, TRUE);
        await victim.narsie_act(FALSE, TRUE, 100 - (get_dist(victim, caster) * 25));
    }
}
