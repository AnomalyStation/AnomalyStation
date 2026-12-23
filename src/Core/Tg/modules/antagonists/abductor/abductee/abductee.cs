// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/abductee/abductee.dm and abductee_objectives.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_abductor_abductee_abductee;

namespace Anomaly.Core.Tg;

// The abductee antagonist (a victim the experiment machine has operated on) and its random "weird" objectives. The var blocks are generated.

// tg: code/modules/antagonists/abductor/abductee/abductee.dm:8
public partial class datum_antagonist_abductee : datum_antagonist
{
    // tg: code/modules/antagonists/abductor/abductee/abductee.dm:15
    public override async DmTask on_gain()
    {
        give_objective();
        await base.on_gain();
    }

    // tg: code/modules/antagonists/abductor/abductee/abductee.dm:19
    public override async DmTask greet()
    {
        to_chat(owner, span_warning(I18n.T(Tx.your_mind_snaps)));
        to_chat(owner, Dm.text("<big>[]</big>", span_warning(I18n.T(Tx.you_cant_remember_how_you_got_here))));
        await owner.announce_objectives();
        play_stinger();
    }

    // tg: code/modules/antagonists/abductor/abductee/abductee.dm:25
    public virtual void give_objective()
    {
        Type objtype;
        if (prob(75))
            objtype = typeof(datum_objective_abductee_random);
        else
        {
            DmList choices = Dm.list();
            foreach (Type t in Dm.each(subtypesof(typeof(datum_objective_abductee))))
                if (t != typeof(datum_objective_abductee_random))
                    Dm.append(ref choices, t);
            objtype = pick(choices) as Type;
        }
        var objective = Dm.@new(objtype) as datum_objective_abductee;
        Dm.append(ref objectives, objective);
    }
}

// tg: code/modules/antagonists/abductor/abductee/abductee_objectives.dm:6
public partial class datum_objective_abductee_random : datum_objective_abductee
{
    // tg: code/modules/antagonists/abductor/abductee/abductee_objectives.dm:8
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        explanation_text = pick(world.file2list("strings/abductee_objectives.txt") as DmList) as string;
    }
}

// tg: code/modules/antagonists/abductor/abductee/abductee_objectives.dm:10
public partial class datum_objective_abductee_steal : datum_objective_abductee
{
    // tg: code/modules/antagonists/abductor/abductee/abductee_objectives.dm:13
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        var target = pick(Dm.list("pets", "lights", "monkeys", "fruits", "shoes", "bars of soap", "weapons", "computers", "organs"));
        explanation_text += Dm.text(" [].", target);
    }
}

// tg: code/modules/antagonists/abductor/abductee/abductee_objectives.dm:17
public partial class datum_objective_abductee_paint : datum_objective_abductee
{
    // tg: code/modules/antagonists/abductor/abductee/abductee_objectives.dm:20
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        var color = pick(Dm.list("red", "blue", "green", "yellow", "orange", "purple", "black", "in rainbows", "in blood"));
        explanation_text += Dm.text(" []!", color);
    }
}

// tg: code/modules/antagonists/abductor/abductee/abductee_objectives.dm:24
public partial class datum_objective_abductee_speech : datum_objective_abductee
{
    // tg: code/modules/antagonists/abductor/abductee/abductee_objectives.dm:27
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        var style = pick(Dm.list("pantomime", "rhyme", "haiku", "extended metaphors", "riddles", "extremely literal terms", "sound effects", "military jargon", "three word sentences"));
        explanation_text += Dm.text(" [].", style);
    }
}

// tg: code/modules/antagonists/abductor/abductee/abductee_objectives.dm:31
public partial class datum_objective_abductee_capture : datum_objective_abductee
{
    // tg: code/modules/antagonists/abductor/abductee/abductee_objectives.dm:34
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        DmList jobs = SSjob.joinable_occupations.Copy();
        foreach (datum_job job in Dm.each_cast<datum_job>(jobs.Copy()))
        {
            if (job.current_positions < 1)
                Dm.remove(ref jobs, job);
        }
        if (Dm.length(jobs) > 0)
        {
            var target = pick(jobs) as datum_job;
            explanation_text += Dm.text(" a [].", target.title);
        }
        else
            explanation_text += " someone.";
    }
}

// tg: code/modules/antagonists/abductor/abductee/abductee_objectives.dm:44
public partial class datum_objective_abductee_calling : datum_objective_abductee
{
    // tg: code/modules/antagonists/abductor/abductee/abductee_objectives.dm:46
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        var D = pick(GLOB.dead_mob_list) as mob;
        if (D != null)
            explanation_text = Dm.text("You know that [] has perished. Hold a seance to call [] from the spirit realm.", D, D.p_them());
    }
}

// tg: code/modules/antagonists/abductor/abductee/abductee_objectives.dm:51
public partial class datum_objective_abductee_forbiddennumber : datum_objective_abductee
{
    // tg: code/modules/antagonists/abductor/abductee/abductee_objectives.dm:53
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        var number = rand(2, 10);
        explanation_text = Dm.text("Ignore anything in a set of [], they don't exist.", number);
    }
}
