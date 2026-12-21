// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/cult/constructs/wraith.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/mob/living/basic/cult/constructs/wraith.dm:1
public partial class mob_living_basic_construct_wraith : mob_living_basic_construct
{
    // tg: code/modules/mob/living/basic/cult/constructs/wraith.dm:24
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_SEE_BLESSED_TILES, INNATE_TRAIT);
        datum_action_cooldown_spell_jaunt_ethereal_jaunt_shift jaunt = null;
        foreach (var found in Dm.each<datum_action_cooldown_spell_jaunt_ethereal_jaunt_shift>(actions))
        {
            jaunt = found;
            break;
        }
        if (jaunt == null)
            return dot;
        Waiting.NoSleep(AddComponent(typeof(datum_component_recharging_attacks), jaunt));
        return dot;
    }
}

// tg: code/modules/mob/living/basic/cult/constructs/wraith.dm:40
public partial class mob_living_basic_construct_wraith_angelic : mob_living_basic_construct_wraith
{
    // tg: code/modules/mob/living/basic/cult/constructs/wraith.dm:41
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_ANGELIC, INNATE_TRAIT);
        return dot;
    }
}
