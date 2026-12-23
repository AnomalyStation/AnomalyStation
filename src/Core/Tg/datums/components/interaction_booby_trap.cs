// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/interaction_booby_trap.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_components_interaction_booby_trap;

namespace Anomaly.Core.Tg;

// Creates an explosion when the atom it is on is touched. Nothing in tg adds it (an admin's variable editor does).
// tg: code/datums/components/interaction_booby_trap.dm:6
public partial class datum_component_interaction_booby_trap : datum_component
{
    // tg: code/datums/components/interaction_booby_trap.dm:26
    [DmParams("explosion_light_range", "explosion_heavy_range", "triggered_sound", "trigger_delay", "sound_loop_type", "defuse_tool", "additional_triggers", "on_triggered_callback", "on_defused_callback")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        await DmTask.CompletedTask;
        if (parent is not atom)
            return COMPONENT_INCOMPATIBLE;

        explosion_light_range = Dm.arg<float?>(__extra, 0) ?? 3;
        explosion_heavy_range = Dm.arg<float?>(__extra, 1) ?? 1; // So we destroy some machine components
        triggered_sound = Dm.arg(__extra, 2) ?? Dm.resource("sound/machines/beep/triple_beep.ogg");
        trigger_delay = Dm.arg<float?>(__extra, 3) ?? 0.5f * SECONDS;
        Type sound_loop_type = __extra.Length > 4 ? Dm.arg<Type>(__extra, 4) : typeof(datum_looping_sound_trapped_machine_beep);
        defuse_tool = __extra.Length > 5 ? Dm.arg<string>(__extra, 5) : TOOL_SCREWDRIVER;
        additional_triggers = Dm.arg<DmList>(__extra, 6) ?? Dm.list();
        on_triggered_callback = Dm.arg<datum_callback>(__extra, 7);
        on_defused_callback = Dm.arg<datum_callback>(__extra, 8);
        if (sound_loop_type != null)
        {
            active_sound_loop = Dm.@new(sound_loop_type, parent) as datum_looping_sound;
            active_sound_loop.start();
        }

        RegisterSignal(parent, COMSIG_ATOM_ATTACK_HAND, nameof(on_touched));
        RegisterSignal(parent, COMSIG_ATOM_EXAMINE_MORE, nameof(on_examine));
        if (Dm.truthy(defuse_tool))
            RegisterSignal(parent, COMSIG_ATOM_TOOL_ACT(defuse_tool), nameof(on_defused));
        if (Dm.truthy(length(additional_triggers)))
            RegisterSignals(parent, additional_triggers, nameof(trigger_explosive));
        return null;
    }

    // tg: code/datums/components/interaction_booby_trap.dm:59
    public override object Destroy(float? force = null)
    {
        DmList signals = Dm.list(COMSIG_ATOM_ATTACK_HAND, COMSIG_ATOM_TOOL_ACT(defuse_tool), COMSIG_ATOM_EXAMINE_MORE);
        Dm.append(ref signals, additional_triggers);
        UnregisterSignal(parent, signals);
        QDEL_NULL(ref active_sound_loop);
        on_triggered_callback = null;
        on_defused_callback = null;
        return base.Destroy(force);
    }

    /// Someone touching the parent with their hands blows it up
    // tg: code/datums/components/interaction_booby_trap.dm:67
    [SignalHandler]
    public virtual object on_touched(atom source = null)
    {
        trigger_explosive(source);
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    /// Start a countdown until destruction
    // tg: code/datums/components/interaction_booby_trap.dm:73
    [SignalHandler]
    public virtual void trigger_explosive(atom source = null)
    {
        if (explode_timer != null)
            return;
        explode_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(explode), source), 0.5f * SECONDS, file: "code/datums/components/interaction_booby_trap.dm", line: 77);
        source.balloon_alert_to_hearers(I18n.T(Tx.beep));
        playsound((atom)parent, triggered_sound, 50, FALSE);
    }

    /// Blow up the parent atom and delete ourselves
    // tg: code/datums/components/interaction_booby_trap.dm:83
    public virtual async DmTask explode(atom source = null)
    {
        if (on_triggered_callback != null)
            Waiting.Detach(on_triggered_callback.Invoke(source));
        turf origin_turf = get_turf(source);
        Dm.@new<obj_effect_temp_visual_explosion_fast>(origin_turf);
        await EX_ACT(source, EXPLODE_HEAVY, source);
        await explosion(origin: origin_turf, light_impact_range: Dm.num(explosion_light_range), heavy_impact_range: Dm.num(explosion_heavy_range), explosion_cause: this);
        qdel(this);
    }

    /// Defuse the bomb and delete ourselves
    // tg: code/datums/components/interaction_booby_trap.dm:92
    [SignalHandler]
    public virtual object on_defused(atom source = null, mob user = null, obj_item tool = null)
    {
        if (on_defused_callback != null)
            Waiting.Detach(on_defused_callback.Invoke(source, user, tool));
        qdel(this);
        return ITEM_INTERACT_BLOCKING;
    }

    /// Give people a little hint
    // tg: code/datums/components/interaction_booby_trap.dm:99
    [SignalHandler]
    public virtual void on_examine(atom source = null, mob examiner = null, DmList examine_list = null)
    {
        string defuse_hint = Dm.truthy(defuse_tool) ? I18n.T(Tx.perhaps_could_help, tool_behaviour_name(defuse_tool)) : "";
        Dm.append(ref examine_list, span_warning(I18n.T(Tx.theres_a_light_flashing_red_inside_the, defuse_hint)));
    }
}
