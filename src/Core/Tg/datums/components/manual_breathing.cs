// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/manual_breathing.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_components_manual_breathing;

namespace Anomaly.Core.Tg;

// tg: code/datums/components/manual_breathing.dm:1
public partial class datum_component_manual_breathing : datum_component
{
    // tg: code/datums/components/manual_breathing.dm:13
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        await base.Initialize(__extra);
        if (!iscarbon(parent))
            return COMPONENT_INCOMPATIBLE;

        mob_living_carbon C = parent as mob_living_carbon;
        L = C.get_organ_slot(ORGAN_SLOT_LUNGS) as obj_item_organ_lungs;

        if (L != null)
        {
            START_PROCESSING(SSdcs, this);
            last_breath = world.time;
            to_chat(C, span_notice(I18n.T(Tx.you_suddenly_realize_youre_breathing_man)));
        }
        return null;
    }

    // tg: code/datums/components/manual_breathing.dm:26
    public override object Destroy(float? force = null)
    {
        L = null;
        STOP_PROCESSING(SSdcs, this);
        to_chat(parent, span_notice(I18n.T(Tx.you_revert_back_to_automatic_breathing)));
        return base.Destroy(force);
    }

    // tg: code/datums/components/manual_breathing.dm:32
    public override async DmTask RegisterWithParent()
    {
        await base.RegisterWithParent();
        RegisterSignal(parent, COMSIG_MOB_EMOTE, nameof(check_emote));
        RegisterSignal(parent, COMSIG_CARBON_GAIN_ORGAN, nameof(check_added_organ));
        RegisterSignal(parent, COMSIG_CARBON_LOSE_ORGAN, nameof(check_removed_organ));
        RegisterSignal(parent, COMSIG_LIVING_REVIVE, nameof(restart));
        RegisterSignal(parent, COMSIG_LIVING_DEATH, nameof(pause));
    }

    // tg: code/datums/components/manual_breathing.dm:40
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        UnregisterSignal(parent, Dm.list(COMSIG_MOB_EMOTE, COMSIG_CARBON_GAIN_ORGAN, COMSIG_CARBON_LOSE_ORGAN, COMSIG_LIVING_REVIVE, COMSIG_LIVING_DEATH));
        await base.UnregisterFromParent(__extra);
    }

    // tg: code/datums/components/manual_breathing.dm:47
    [SignalHandler]
    public virtual void restart()
    {
        START_PROCESSING(SSdcs, this);
    }

    // tg: code/datums/components/manual_breathing.dm:52
    [SignalHandler]
    public virtual void pause()
    {
        STOP_PROCESSING(SSdcs, this);
    }

    // tg: code/datums/components/manual_breathing.dm:57
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        mob_living_carbon C = parent as mob_living_carbon;

        string next_text = Dm.initial(next_breath_type, (datum_emote e) => e.key);
        float last = Dm.num(last_breath);
        if (world.time > (last + check_every + grace_period))
        {
            if (!Dm.truthy(warn_dying))
            {
                to_chat(C, span_userdanger(I18n.T(Tx.you_begin_to_suffocate_you_need_to, next_text)));
                warn_dying = TRUE;
            }

            Waiting.NoSleep(L.apply_organ_damage(damage_rate));
            C.losebreath += 0.8f;
        }
        else if (world.time > (last + check_every))
        {
            if (!Dm.truthy(warn_grace))
            {
                to_chat(C, span_danger(I18n.T(Tx.you_feel_a_need_to, next_text)));
                warn_grace = TRUE;
            }
        }
        return null;
    }

    // tg: code/datums/components/manual_breathing.dm:75
    [SignalHandler]
    public virtual void check_added_organ(mob who_cares = null, obj_item_organ O = null)
    {
        if (O is obj_item_organ_lungs new_lungs)
        {
            L = new_lungs;
            START_PROCESSING(SSdcs, this);
        }
    }

    // tg: code/datums/components/manual_breathing.dm:84
    [SignalHandler]
    public virtual void check_removed_organ(mob who_cares = null, obj_item_organ O = null)
    {
        if (O is obj_item_organ_lungs)
        {
            L = null;
            STOP_PROCESSING(SSdcs, this);
        }
    }

    // tg: code/datums/components/manual_breathing.dm:92
    [SignalHandler]
    public virtual void check_emote(mob_living_carbon user = null, datum_emote emote = null)
    {
        if (emote.type == next_breath_type)
        {
            if (next_breath_type == typeof(datum_emote_living_inhale))
                next_breath_type = typeof(datum_emote_living_exhale);
            else
                next_breath_type = typeof(datum_emote_living_inhale);

            warn_grace = FALSE;
            warn_dying = FALSE;
            last_breath = world.time;

            mob_living_carbon C = parent as mob_living_carbon;
            C.losebreath = max(0, C.losebreath - 0.4f);
        }
    }
}
