// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/survivalist/survivalist.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_survivalist_survivalist;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/survivalist/survivalist.dm:1
public partial class datum_antagonist_survivalist
{
    // tg: code/modules/antagonists/survivalist/survivalist.dm:11,16,20
    public override DmTask forge_objectives(params object[] __extra)
    {
        var survive = Dm.@new<datum_objective_survive>();
        survive.owner = owner;
        objectives.Add(survive);
        return DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/survivalist/survivalist.dm:16
    public override async DmTask on_gain()
    {
        await forge_objectives();
        await base.on_gain();
    }

    // tg: code/modules/antagonists/survivalist/survivalist.dm:20
    public override async DmTask greet()
    {
        await base.greet();
        to_chat(owner, span_bold(greet_message));
        if (Dm.truthy(announce_objectives)) await owner.announce_objectives();
    }
}

// tg: code/modules/antagonists/survivalist/survivalist.dm:26
public partial class datum_antagonist_survivalist_guns
{
    // tg: code/modules/antagonists/survivalist/survivalist.dm:30
    public override async DmTask forge_objectives(params object[] __extra)
    {
        var objective = Dm.@new<datum_objective_steal_n_of_type_summon_guns>();
        objective.owner = owner;
        objectives.Add(objective);
        await base.forge_objectives(__extra);
    }
}

// tg: code/modules/antagonists/survivalist/survivalist.dm:36
public partial class datum_antagonist_survivalist_magic
{
    // tg: code/modules/antagonists/survivalist/survivalist.dm:46
    public override async DmTask forge_objectives(params object[] __extra)
    {
        var objective = Dm.@new<datum_objective_steal_n_of_type_summon_magic>();
        objective.owner = owner;
        objectives.Add(objective);
        await base.forge_objectives(__extra);
    }

    // tg: code/modules/antagonists/survivalist/survivalist.dm:41
    public override async DmTask greet()
    {
        await base.greet();
        to_chat(owner, span_notice(I18n.T(Tx.as_a_wonderful_magician_you_should_remem)));
    }

    // tg: code/modules/antagonists/survivalist/survivalist.dm:51
    public override async DmTask on_gain()
    {
        await base.on_gain();
        owner.add_traits(Dm.list(TRAIT_MAGICALLY_GIFTED, TRAIT_SEE_BLESSED_TILES), REF(this));
        foreach (var hud in Dm.each<datum_atom_hud_alternate_appearance_basic_blessed_aware>(GLOB.active_alternate_appearances))
            hud.check_hud(owner.current);
    }

    // tg: code/modules/antagonists/survivalist/survivalist.dm:57
    public override async DmTask on_removal()
    {
        owner.remove_traits(Dm.list(TRAIT_MAGICALLY_GIFTED, TRAIT_SEE_BLESSED_TILES), REF(this));
        await base.on_removal();
    }
}

// tg: code/modules/antagonists/survivalist/survivalist.dm:63
public partial class datum_antagonist_survivalist_battle_royale
{
    // tg: code/modules/antagonists/survivalist/survivalist.dm:69
    public override async DmTask on_gain()
    {
        await base.on_gain();
        if (owner.current == null)
            return;
        RegisterSignals(owner.current, Dm.list(COMSIG_LIVING_DEATH, COMSIG_QDELETING), nameof(on_died));
    }

    // tg: code/modules/antagonists/survivalist/survivalist.dm:75
    public override async DmTask greet()
    {
        to_chat(owner, span_warning(Dm.text("[]Welcome contestant to Rumble Royale, the galaxy's greatest show! \nYou may have already heard our announcement, but we're glad to tell you that you are on live TV! \nYour objective in this contest is simple: Within ten minutes be the last contestant left alive, to win a fabulous prize! \nYour fellow contestants will be hearing this too, so you should grab a GPS quick and get hunting! \nNoncompliance and removal of this implant is not recommended, and remember to smile for the cameras!", span_bold("You hear a tinny voice in your ear: "))));
        await base.greet();
    }

    // tg: code/modules/antagonists/survivalist/survivalist.dm:85
    public override async DmTask on_removal()
    {
        if (owner.current == null)
        {
            await base.on_removal();
            return;
        }
        UnregisterSignal(owner.current, Dm.list(COMSIG_LIVING_DEATH, COMSIG_QDELETING));
        if (owner.current.stat == DEAD)
        {
            await base.on_removal();
            return;
        }
        to_chat(owner, span_notice("Your body is flooded with relief. Against all the odds, you've made it out alive."));
        await (owner.current as mob_living).add_mood_event("battle_royale", typeof(datum_mood_event_royale_survivor));
        await base.on_removal();
    }

    /// Add an objective to go to a specific place.
    // tg: code/modules/antagonists/survivalist/survivalist.dm:96
    public virtual async DmTask set_target_area(object target_area_name = null)
    {
        datum_objective_custom travel = Dm.@new<datum_objective_custom>();
        travel.owner = owner;
        travel.explanation_text = Dm.text("Reach the [] before time runs out.", target_area_name);
        objectives.Insert(1, travel);
        await owner.announce_objectives();
    }

    /// Called if you fail to survive.
    // tg: code/modules/antagonists/survivalist/survivalist.dm:102
    [SignalHandler]
    public virtual void on_died(params object[] __extra)
    {
        Waiting.Detach(owner.remove_antag_datum(GetType()));
    }
}
