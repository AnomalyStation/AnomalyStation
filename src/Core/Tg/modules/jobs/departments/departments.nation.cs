// Translated from tgstation (snapshot 1d99bd7f): code/modules/jobs/departments/departments.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/jobs/departments/departments.dm:52
public partial class datum_job_department
{
    // tg: code/modules/jobs/departments/departments.dm:52
    public virtual string generate_nation_name() => Dm.text("[][]", pick(nation_prefixes), pick(Dm.list("stan", "topia", "land", "nia", "ca", "tova",
        "dor", "ador", "tia", "sia", "ano", "tica", "tide", "cis", "marea", "co", "taoide", "slavia", "stotzka")));
}

// tg: code/modules/jobs/departments/departments.dm:62
public partial class datum_job_department_assistant : datum_job_department
{
    // tg: code/modules/jobs/departments/departments.dm:68
    public override string generate_nation_name()
    {
        var nomadic_name = pick(Dm.list("roving clans", "barbaric tribes", "tides", "bandit kingdom", "tribal society", "marauder clans", "horde"));
        return Dm.text("The [] of []", nomadic_name, base.generate_nation_name());
    }
}

// tg: code/modules/jobs/departments/departments.dm:194
public partial class datum_job_department_silicon : datum_job_department
{
    // tg: code/modules/jobs/departments/departments.dm:201
    public override string generate_nation_name() => "United Nations"; //For nations ruleset specifically, because all other sources of nation creation cannot choose silicons
}
