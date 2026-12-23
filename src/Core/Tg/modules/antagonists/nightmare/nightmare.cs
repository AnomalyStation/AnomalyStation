// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/nightmare/nightmare.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_nightmare_nightmare;

namespace Anomaly.Core.Tg;

// The whole file: the nightmare antagonist (a creature of the dark that hunts the station's lights; its species, organs and light
// eater are in the files beside this one), its preview outfit and its fluff objective. The var blocks are generated.

// tg: code/modules/antagonists/nightmare/nightmare.dm:1
public partial class datum_antagonist_nightmare : datum_antagonist
{
    // tg: code/modules/antagonists/nightmare/nightmare.dm:12
    public override async DmTask greet()
    {
        await base.greet();
        await owner.announce_objectives();
    }

    // tg: code/modules/antagonists/nightmare/nightmare.dm:16
    public override async DmTask on_gain()
    {
        await forge_objectives();
        await base.on_gain();
        owner.set_assigned_role(SSjob.get_job_type(typeof(datum_job_nightmare)) as datum_job);
    }

    /// A nightmare feels less of everything: its moods count for less.
    // tg: code/modules/antagonists/nightmare/nightmare.dm:21
    public override async DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        await DmTask.CompletedTask;
        mob_living nightmare = mob_override ?? owner.current as mob_living;
        if (nightmare?.mob_mood != null)
            nightmare.mob_mood.mood_modifier -= 1;
        return null;
    }

    // tg: code/modules/antagonists/nightmare/nightmare.dm:25
    public override async DmTask remove_innate_effects(mob_living mob_override = null)
    {
        await DmTask.CompletedTask;
        mob_living nightmare = mob_override ?? owner.current as mob_living;
        if (nightmare?.mob_mood != null)
            nightmare.mob_mood.mood_modifier += 1;
    }

    // tg: code/modules/antagonists/nightmare/nightmare.dm:52
    public override async DmTask forge_objectives(params object[] __extra)
    {
        await DmTask.CompletedTask;
        datum_objective_nightmare_fluff objective = Dm.@new<datum_objective_nightmare_fluff>();
        objective.owner = owner;
        Dm.append(ref objectives, objective);
    }
}

// tg: code/modules/antagonists/nightmare/nightmare.dm:29
public partial class datum_outfit_nightmare : datum_outfit
{
    // tg: code/modules/antagonists/nightmare/nightmare.dm:32
    public override async DmTask post_equip(mob_living_carbon_human user = null, float? visuals_only = null)
    {
        await DmTask.CompletedTask;
        user.set_species(typeof(datum_species_shadow_nightmare));
    }
}

// tg: code/modules/antagonists/nightmare/nightmare.dm:35
public partial class datum_objective_nightmare_fluff : datum_objective
{
    // tg: code/modules/antagonists/nightmare/nightmare.dm:37
    public override async DmTask New(params object[] __extra)
    {
        DmList explanation_texts = Dm.list(
            I18n.T(Tx.consume_the_last_glimmer_of_light_from),
            I18n.T(Tx.bring_judgment_upon_the_daywalkers),
            I18n.T(Tx.extinguish_the_flame_of_this_hellscape),
            I18n.T(Tx.reveal_the_true_nature_of_the_shadows),
            I18n.T(Tx.from_the_shadows_all_shall_perish),
            I18n.T(Tx.conjure_nightfall_by_blade_or_by_flame),
            I18n.T(Tx.bring_the_darkness_to_the_light));
        explanation_text = Dm.str(pick(explanation_texts));
        await base.New(__extra);
    }

    // tg: code/modules/antagonists/nightmare/nightmare.dm:49
    public override object check_completion()
    {
        return Dm.num(owner.current != null && owner.current.stat != DEAD);
    }
}
