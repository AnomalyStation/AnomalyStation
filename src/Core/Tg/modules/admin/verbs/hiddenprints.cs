// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/verbs/hiddenprints.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the hiddenprints log window, reached from View Variables' Show Hiddenprints on an atom.

public partial class client
{
    // tg: code/modules/admin/verbs/hiddenprints.dm:1
    public virtual void cmd_show_hiddenprints(atom victim = null)
    {
        if (!Dm.truthy(check_rights(R_ADMIN)))
            return;

        string @interface = Dm.text("A log of every player who has touched [], sorted by last touch.<br><br><ol>", victim);
        object victim_hiddenprints = GET_ATOM_HIDDENPRINTS(victim);

        if (!islist(victim_hiddenprints))
            victim_hiddenprints = Dm.list();

        DmList hiddenprints = assoc_to_values((DmList)victim_hiddenprints) as DmList;
        list_clear_nulls(hiddenprints);

        if (length(hiddenprints) == 0)
            hiddenprints = Dm.list("Nobody has touched this yet!");

        hiddenprints = sort_list(hiddenprints, "/proc/" + nameof(cmp_hiddenprint_lasttime_dsc)) as DmList;
        foreach (object record in Dm.each(hiddenprints))
            @interface += Dm.text("<li>[]</li><br>", record);

        @interface += "</ol>";

        datum_browser hiddenprint_view = Dm.@new<datum_browser>(usr, Dm.text("view_hiddenprints_[]", REF(victim)), Dm.text("[]'s hiddenprints", victim), 450, 760);
        hiddenprint_view.set_content(@interface);
        hiddenprint_view.open();
    }
}

public static partial class GlobalProcs
{
    // tg: code/modules/admin/verbs/hiddenprints.dm:27
    public static object cmp_hiddenprint_lasttime_dsc(object a = null, object b = null)
    {
        object last_a = copytext(a, findtext(a, "\nLast: "));
        object last_b = copytext(b, findtext(b, "\nLast: "));
        return cmp_text_dsc(last_a, last_b);
    }
}
