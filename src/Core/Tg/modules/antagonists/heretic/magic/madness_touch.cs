// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/madness_touch.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_madness_touch;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/madness_touch.dm:2  (nothing in tg grants it)
public partial class datum_action_cooldown_spell_touch_mad_touch : datum_action_cooldown_spell_touch
{
    // tg: code/modules/antagonists/heretic/magic/madness_touch.dm:16
    public override DmTask<object> is_valid_target(atom cast_on = null)
    {
        bool valid = cast_on is mob_living_carbon_human human_cast_on
            && human_cast_on.mind != null && human_cast_on.mob_mood != null && !IS_HERETIC_OR_MONSTER(human_cast_on);
        return DmTask<object>.FromResult(valid ? TRUE : FALSE);
    }

    // tg: code/modules/antagonists/heretic/magic/madness_touch.dm:24
    public override DmTask on_antimagic_triggered(obj_item_melee_touch_attack hand = null, atom victim = null, mob_living_carbon caster = null)
    {
        victim.visible_message(
            span_danger(I18n.T(Tx.the_spell_bounces_off_of, victim)),
            span_danger(I18n.T(Tx.the_spell_bounces_off_of_you)));
        return DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/heretic/magic/madness_touch.dm:30
    public override async DmTask<object> cast_on_hand_hit(obj_item_melee_touch_attack hand = null, atom victim_atom = null, mob_living_carbon caster = null)
    {
        var victim = (mob_living_carbon_human)victim_atom;
        to_chat(caster, span_warning(I18n.T(Tx.has_been_cursed, victim.name)));
        await victim.add_mood_event("gates_of_mansus", typeof(datum_mood_event_gates_of_mansus));
        return TRUE;
    }
}
