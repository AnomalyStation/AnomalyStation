// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blob/blobstrains/multiplex.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// A blend of several strains, each reacting with a share of its strength.
// tg: code/modules/antagonists/blob/blobstrains/multiplex.dm:1
public partial class datum_blobstrain_multiplex : datum_blobstrain
{
    // tg: code/modules/antagonists/blob/blobstrains/multiplex.dm:5
    [DmParams("new_overmind", "blobstrains")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        if (overmind == null)
            return;
        foreach (object bt in Dm.each(Dm.arg(__extra, 1)))
        {
            if (bt is Type strain_type && ispath(strain_type, typeof(datum_blobstrain)))
                Dm.append(ref this.blobstrains, Dm.@new(strain_type, overmind));
            else if (bt is datum_blobstrain bts)
            {
                bts.overmind = overmind;
                Dm.append(ref this.blobstrains, bts);
            }
        }
        typeshare = (0.8f * length(this.blobstrains)) - (length(this.blobstrains) - 1); // 1 is 80%, 2 are 60% etc
    }

    // tg: code/modules/antagonists/blob/blobstrains/multiplex.dm:18
    public override async DmTask<object> damage_reaction(obj_structure_blob B = null, object damage = null, object damage_type = null, object damage_flag = null, float? coefficient = null)
    {
        float dot = 0;
        foreach (datum_blobstrain bt in Dm.each_cast<datum_blobstrain>(blobstrains))
            dot += Dm.num(await bt.damage_reaction(B, damage, damage_type, damage_flag, (coefficient ?? 1) * Dm.num(typeshare)));
        return dot;
    }

    // tg: code/modules/antagonists/blob/blobstrains/multiplex.dm:22
    public override async DmTask<object> death_reaction(obj_structure_blob B = null, object damage_flag = null, float? coefficient = null)
    {
        float dot = 0;
        foreach (datum_blobstrain bt in Dm.each_cast<datum_blobstrain>(blobstrains))
            dot += Dm.num(await bt.death_reaction(B, damage_flag, (coefficient ?? 1) * Dm.num(typeshare)));
        return dot;
    }

    // tg: code/modules/antagonists/blob/blobstrains/multiplex.dm:26
    public override async DmTask<object> expand_reaction(obj_structure_blob B = null, obj_structure_blob newB = null, turf T = null, mob_eye_blob O = null, float? coefficient = null)
    {
        float dot = 0;
        foreach (datum_blobstrain bt in Dm.each_cast<datum_blobstrain>(blobstrains))
            dot += Dm.num(await bt.expand_reaction(B, newB, T, O, (coefficient ?? 1) * Dm.num(typeshare)));
        return dot;
    }

    // tg: code/modules/antagonists/blob/blobstrains/multiplex.dm:30
    public override object tesla_reaction(obj_structure_blob B = null, object power = null, float? coefficient = null)
    {
        float dot = 0;
        foreach (datum_blobstrain bt in Dm.each_cast<datum_blobstrain>(blobstrains))
            dot += Dm.num(bt.tesla_reaction(B, power, (coefficient ?? 1) * Dm.num(typeshare)));
        if (length(blobstrains) > 0 && prob(dot / length(blobstrains) * 100))
            return 1;
        return dot;
    }

    // tg: code/modules/antagonists/blob/blobstrains/multiplex.dm:36
    public override async DmTask<object> extinguish_reaction(obj_structure_blob B = null, float? coefficient = null)
    {
        float dot = 0;
        foreach (datum_blobstrain bt in Dm.each_cast<datum_blobstrain>(blobstrains))
            dot += Dm.num(await bt.extinguish_reaction(B, (coefficient ?? 1) * Dm.num(typeshare)));
        return dot;
    }

    // tg: code/modules/antagonists/blob/blobstrains/multiplex.dm:40
    public override async DmTask<object> emp_reaction(obj_structure_blob B = null, object severity = null, float? coefficient = null)
    {
        float dot = 0;
        foreach (datum_blobstrain bt in Dm.each_cast<datum_blobstrain>(blobstrains))
            dot += Dm.num(await bt.emp_reaction(B, severity, (coefficient ?? 1) * Dm.num(typeshare)));
        return dot;
    }
}
