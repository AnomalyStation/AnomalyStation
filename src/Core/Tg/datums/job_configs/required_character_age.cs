// Translated from tgstation (snapshot 1d99bd7f): code/datums/job_configs/required_character_age.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file; the var block is generated.

// tg: code/datums/job_configs/required_character_age.dm:2
public partial class datum_job_config_type_required_character_age
{
    // tg: code/datums/job_configs/required_character_age.dm:6
    public override object get_current_value(datum_job occupation = null)
    {
        object dot = base.get_current_value(occupation);

        if (isnum(dot))
            return dot;

        return 0;
    }

    // tg: code/datums/job_configs/required_character_age.dm:14
    public override object validate_value(object value = null) => isnum(value) ? TRUE : FALSE;

    // tg: code/datums/job_configs/required_character_age.dm:19
    public override object set_current_value(datum_job occupation = null, object value = null)
    {
        if (!Dm.truthy(validate_value(value)))
            return FALSE;

        if (Dm.num(value) > AGE_MIN && Dm.num(value) < AGE_MAX)
        {
            occupation.required_character_age = value;
            return TRUE;
        }

        if (Dm.num(value) == 0)
        {
            occupation.required_character_age = null; // they're opting out of the codebase-set required character age, so set it to null since that's what the code needs to ignore it
            return TRUE;
        }

        string error_string = Dm.text("Invalid value for [] for [] (with config tag [])! Value must be between [] and []!", name, occupation.title, occupation.config_tag, AGE_MIN, AGE_MAX);
        error_string += Dm.text("\n[]'s required age will remain the default value of []!", occupation.title, Dm.truthy(occupation.required_character_age) ? occupation.required_character_age : "0 (OFF)");
        log_config(error_string);
        log_job_debug(error_string);
        return FALSE;
    }
}
