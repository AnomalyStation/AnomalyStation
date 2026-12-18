// Translated from tgstation (snapshot 1d99bd7f): code/datums/job_configs/human_authority.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file; the var block is generated.

// tg: code/datums/job_configs/human_authority.dm:2
public partial class datum_job_config_type_human_authority
{
    // tg: code/datums/job_configs/human_authority.dm:6
    public override object validate_value(object value = null)
    {
        if (Dm.eq(value, JOB_AUTHORITY_HUMANS_ONLY))
            return TRUE;

        if (Dm.eq(value, JOB_AUTHORITY_NON_HUMANS_ALLOWED))
            return TRUE;

        return FALSE;
    }

    // tg: code/datums/job_configs/human_authority.dm:15
    public override object validate_entry(datum_job occupation = null) => Dm.bitand(occupation.job_flags, JOB_HEAD_OF_STAFF);
}
