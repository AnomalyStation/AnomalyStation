// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/realignment.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// Realignment: like Fleshmend, but for stamina damage and stuns only. The caster cannot attack while it lasts, and every cast in
// quick succession lengthens the cooldown.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_realignment;

namespace Anomaly.Core.Tg;

// Realignment. It's like Fleshmend but solely for stamina damage and stuns. Sec meta
// tg: code/modules/antagonists/heretic/magic/realignment.dm:2
public partial class datum_action_cooldown_spell_realignment : datum_action_cooldown_spell
{
    // tg: code/modules/antagonists/heretic/magic/realignment.dm:23
    public override async DmTask<object> is_valid_target(atom cast_on = null)
    {
        await DmTask.CompletedTask;
        return isliving(cast_on) ? TRUE : FALSE;
    }

    // tg: code/modules/antagonists/heretic/magic/realignment.dm:26
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);
        var living = (mob_living)cast_on;
        await living.apply_status_effect(typeof(datum_status_effect_realignment));
        to_chat(living, span_notice(I18n.T(Tx.we_begin_to_realign_ourselves)));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/realignment.dm:31
    public override async DmTask after_cast(atom cast_on = null)
    {
        await base.after_cast(cast_on);
        // With every cast, our spell level increases for a short time, which goes back down after a period
        // and with every spell level, the cooldown duration of the spell goes up
        if (Dm.truthy(await level_spell()))
        {
            float reduction_timer = Dm.num(max(Dm.num(cooldown_time) * Dm.num(spell_max_level) * 0.5f, 1.5f * MINUTES));
            _addtimer(Dm.@new<datum_callback>(this, nameof(delevel_spell)), reduction_timer, file: "code/modules/antagonists/heretic/magic/realignment.dm", line: 36);
        }
    }

    // tg: code/modules/antagonists/heretic/magic/realignment.dm:39
    public override string get_spell_title()
    {
        switch (Dm.num(spell_level))
        {
            case 1:
            case 2:
                return "Hasty "; // Hasty Realignment
            case 3:
            case 4:
                return ""; // Realignment
            case 5:
            case 6:
            case 7:
                return "Slowed "; // Slowed Realignment
            case 8:
            case 9:
            case 10:
                return "Laborious "; // Laborious Realignment (don't reach here)
        }

        return "";
    }
}

// tg: code/modules/antagonists/heretic/magic/realignment.dm:51
public partial class datum_status_effect_realignment : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/magic/realignment.dm:60
    public override object get_examine_text(mob examiner = null)
    {
        return span_notice(I18n.T(Tx.glowing_a_soft_white, owner.p_Theyre()));
    }

    // tg: code/modules/antagonists/heretic/magic/realignment.dm:63
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        owner.add_traits(realignment_traits, TRAIT_STATUS_EFFECT(id));
        owner.add_filter(id, 2, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", "#d6e3e7"), Dm.kv("size", 2)));
        var filter = owner.get_filter(id);
        animate(filter, Dm.named("alpha", 127), Dm.named("time", 1 * SECONDS), Dm.named("loop", -1));
        animate(Dm.named("alpha", 63), Dm.named("time", 2 * SECONDS));
        await DmTask.CompletedTask;
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/magic/realignment.dm:71
    public override async DmTask<object> on_remove()
    {
        owner.remove_traits(realignment_traits, TRAIT_STATUS_EFFECT(id));
        owner.remove_filter(id);
        await DmTask.CompletedTask;
        return null;
    }

    // tg: code/modules/antagonists/heretic/magic/realignment.dm:76
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        await owner.adjust_stamina_loss(-10);
        await owner.AdjustAllImmobility(-1 * SECONDS);
        return null;
    }
}
