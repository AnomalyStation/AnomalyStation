// Translated from tgstation (snapshot 1d99bd7f): code/datums/job_configs/_job_configs.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file; the var block is generated.

// tg: code/datums/job_configs/_job_configs.dm:8
public partial class datum_job_config_type
{
    // tg: code/datums/job_configs/_job_configs.dm:16
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        // PERFORM_ALL_TESTS(focus_only/missing_job_datum_variables) is FALSE in production (rules 1.7): the check of datum_var_name is skipped
    }

    /// Simply gets the value of the config type for a given job. There can be overrides for special instances on subtypes.
    // tg: code/datums/job_configs/_job_configs.dm:25
    public virtual object get_current_value(datum_job occupation = null) => Dm.get_var(occupation, datum_var_name);

    /// Validate the value of the config type for a given job: bare-bones sanity checks. TRUE if the value is valid.
    // tg: code/datums/job_configs/_job_configs.dm:31
    public virtual object validate_value(object value = null)
    {
        stack_trace("Attempted to validate value for the default job config! You're doing something wrong!!", "code/datums/job_configs/_job_configs.dm", 33);
        return FALSE;
    }

    /// Check if the config entry should be made for a specific job (by default every job has it).
    // tg: code/datums/job_configs/_job_configs.dm:39
    public virtual object validate_entry(datum_job occupation = null) => TRUE;

    /// Sets the config-based value on the job. TRUE if the value was set (or the expected behavior occurred), FALSE if it was not.
    // tg: code/datums/job_configs/_job_configs.dm:44
    public virtual object set_current_value(datum_job occupation = null, object value = null)
    {
        if (!Dm.truthy(validate_value(value)))
            return FALSE;
        Dm.set_var(occupation, datum_var_name, value); // occupation.vars[datum_var_name] = value (rules 10.7)
        return TRUE;
    }
}
