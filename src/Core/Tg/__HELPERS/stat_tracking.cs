// Translated from tgstation (snapshot 1d99bd7f): code/__HELPERS/stat_tracking.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL: render_stats (SSoverlays' statistics and the Display Overlay Log verb). The export procs for the set_cost defines
// (:17-50) have no caller.

public static partial class GlobalProcs
{
    // tg: code/__HELPERS/stat_tracking.dm:2
    public static object render_stats(DmList stats = null, object user = null, string sort = "/proc/" + nameof(cmp_generic_stat_item_time))
    {
        object dot = null;
        sortTim(stats, sort, TRUE);

        DmList lines = Dm.list();

        foreach (object entry in Dm.each(stats))
        {
            DmList data = stats[entry] as DmList;
            lines.Add(Dm.text("[] => []ms ([]) (avg:[])", entry, num2text(Dm.num(data[STAT_ENTRY_TIME]), 10), data[STAT_ENTRY_COUNT],
                num2text(Dm.num(Dm.div(data[STAT_ENTRY_TIME], data[STAT_ENTRY_COUNT] is var count && Dm.truthy(count) ? count : (object)1)), 99)));
        }

        if (Dm.truthy(user))
            ClientSeam.Browse(user, Dm.text("<!DOCTYPE html><html><head><meta http-equiv='Content-Type' content='text/html; charset=UTF-8'><meta http-equiv='X-UA-Compatible' content='IE=edge'></head><body><ol><li>[]</li></ol></body></html>", lines.Join("</li><li>")),
                Dm.text("window=[]", url_encode(Dm.text("stats:[]", REF(stats))))); // user << browse(HTML_SKELETON(...), ...)

        dot = lines.Join("\n");
        return dot;
    }
}
