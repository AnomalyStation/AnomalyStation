// Translated from tgstation (snapshot 1d99bd7f): code/modules/spells/spell_types/pointed/dominate.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_spells_spell_types_pointed_dominate;

namespace Anomaly.Core.Tg;

// tg: code/modules/spells/spell_types/pointed/dominate.dm:2
public partial class datum_action_cooldown_spell_pointed_dominate : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/spells/spell_types/pointed/dominate.dm:22
    public override DmTask<object> is_valid_target(atom cast_on = null)
    {
        bool valid = cast_on is mob_living animal
            && animal.mind == null
            && animal.stat != DEAD
            && Dm.truthy(animal.compare_sentience_type(SENTIENCE_ORGANIC)) // false for anything but basic and simple mobs
            && !Dm.truthy(animal.has_faction(FACTION_CULT))
            && !HAS_TRAIT(animal, TRAIT_HOLY);
        return DmTask<object>.FromResult(valid ? TRUE : FALSE);
    }

    // tg: code/modules/spells/spell_types/pointed/dominate.dm:40
    public override async DmTask<object> cast(atom cast_on = null)
    {
        await base.cast(cast_on);
        var animal = (mob_living)cast_on;
        if (Dm.truthy(animal.can_block_magic(antimagic_flags)))
        {
            to_chat(animal, span_warning(I18n.T(Tx.your_feel_someone_attempting_to_subject)));
            to_chat(owner, span_warning(I18n.T(Tx.resists_your_domination, animal)));
            return FALSE;
        }

        turf cast_turf = get_turf(animal);
        await animal.add_atom_colour("#990000", FIXED_COLOUR_PRIORITY);
        animal.add_faction(FACTION_CULT);
        playsound(cast_turf, Dm.resource("sound/effects/ghost.ogg"), 100, TRUE);
        Dm.@new<obj_effect_temp_visual_cult_sac>(cast_turf);
        return TRUE;
    }
}
