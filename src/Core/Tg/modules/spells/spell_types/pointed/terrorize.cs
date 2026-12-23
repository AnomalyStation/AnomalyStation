// Translated from tgstation (snapshot 1d99bd7f): code/modules/spells/spell_types/pointed/terrorize.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_spells_spell_types_pointed_terrorize;

namespace Anomaly.Core.Tg;

// The whole file: the nightmare antagonist's Terrorize, which fills a victim standing in the dark with terror. The var block is generated.

// tg: code/modules/spells/spell_types/pointed/terrorize.dm:1
public partial class datum_action_cooldown_spell_pointed_terrorize : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/spells/spell_types/pointed/terrorize.dm:16
    public override async DmTask<object> is_valid_target(atom cast_on = null)
    {
        object dot = await base.is_valid_target(cast_on);
        if (!ishuman(cast_on))
        {
            cast_on.balloon_alert(owner, I18n.T(Tx.cannot_be_terrorized));
            return FALSE;
        }

        float lit_tiles = 0;
        float unlit_tiles = 0;

        foreach (turf_open turf_to_check in Dm.each<turf_open>(Builtins.range(1, cast_on))) //We have to use range for this because fully darkened tiles get blocked by view()'s visibility checks
        {
            if (Dm.truthy(turf_to_check.check_lumcount_above(0.2f)))
                lit_tiles++;
            else
                unlit_tiles++;
        }

        if (lit_tiles > unlit_tiles)
        {
            cast_on.balloon_alert(owner, I18n.T(Tx.must_be_in_the_dark));
            return FALSE; //Having a light on you will usually block this, meaning you'll probably need to get an initial hit on the victim with the light eater
        }
        return dot;
    }

    // tg: code/modules/spells/spell_types/pointed/terrorize.dm:35
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);
        await ((mob_living)cast_on).apply_status_effect(typeof(datum_status_effect_terrified)); //Effect stacks, adding bonus terror to the victim if cast again
        return dot;
    }
}
