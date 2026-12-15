// Translated from tgstation (snapshot 1d99bd7f): code/datums/job_configs/playtime_requirements.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file; the var block is generated.

// tg: code/datums/job_configs/playtime_requirements.dm:2
public partial class datum_job_config_type_playtime_requirements
{
    // tg: code/datums/job_configs/playtime_requirements.dm:6
    public override object validate_value(object value = null) => isnum(value) ? TRUE : FALSE;
}
