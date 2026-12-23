// Translated from tgstation (snapshot 1d99bd7f): code/modules/events/wizard/aid.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_events_wizard_aid;

namespace Anomaly.Core.Tg;

// tg: code/modules/events/wizard/aid.dm:14
public partial class datum_round_event_wizard_robelesscasting : datum_round_event_wizard
{
    // tg: code/modules/events/wizard/aid.dm:14
    public override async DmTask<object> start()
    {
        foreach (var caster in Dm.each<mob_living>(GLOB.mob_living_list))
        {
            if (!Dm.truthy(length(caster.actions)))
                continue;
            float spell_improved = FALSE;
            foreach (var spell in Dm.each<datum_action_cooldown_spell>(caster.actions))
            {
                if (!Dm.truthy(Dm.bitand(spell.spell_requirements, SPELL_REQUIRES_WIZARD_GARB)))
                    continue;
                spell.spell_requirements = Dm.num(Dm.bitand(spell.spell_requirements, ~SPELL_REQUIRES_WIZARD_GARB));
                spell_improved = TRUE;
            }
            if (Dm.truthy(spell_improved))
                to_chat(caster, span_notice(I18n.T(Tx.you_suddenly_feel_like_you_never_needed)));
        }
        return null;
    }
}

// tg: code/modules/events/wizard/aid.dm:42
public partial class datum_round_event_wizard_improvedcasting : datum_round_event_wizard
{
    // tg: code/modules/events/wizard/aid.dm:42
    public override async DmTask<object> start()
    {
        foreach (var caster in Dm.each<mob_living>(GLOB.mob_living_list))
        {
            if (!Dm.truthy(length(caster.actions)))
                continue;
            object upgraded_a_spell = FALSE;
            foreach (var spell in Dm.each<datum_action_cooldown_spell>(caster.actions))
            {
                if (spell.spell_level >= spell.spell_max_level + 1)
                    continue;
                upgraded_a_spell = await spell.level_spell(TRUE);
            }
            if (Dm.truthy(upgraded_a_spell))
                to_chat(caster, span_notice(I18n.T(Tx.you_suddenly_feel_more_competent_with_yo)));
        }
        return null;
    }
}
