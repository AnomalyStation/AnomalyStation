// Translated from tgstation (snapshot 1d99bd7f): code/modules/mapping/verify.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The map report datum, its window and its link, the list of the round's reports, and check_for_errors, the validator of a parsed map.

public partial class datum_controller_global_vars
{
    /// Global list of map report datums
    // tg: code/modules/mapping/verify.dm:2  GLOBAL_LIST_EMPTY(map_reports)
    public DmList map_reports;

    // tg: code/modules/mapping/verify.dm:2
    public virtual void InitGlobalmap_reports()
    {
        map_reports = Dm.list();
        Dm.append(ref gvars_datum_init_order, nameof(map_reports));
    }
}

// tg: code/modules/mapping/verify.dm:6
public partial class datum_map_report : datum
{
    // tg: code/modules/mapping/verify.dm:13  var/static/tag_number
    public static ref float tag_number => ref TgState.Current.datum_map_report__tag_number;

    // tg: code/modules/mapping/verify.dm:15
    [DmParams("map")]
    public override async DmTask New(params object[] __extra)
    {
        var map = Dm.arg<datum_parsed_map>(__extra, 0);
        await base.New();
        original_path = map?.original_path ?? "Untitled";
        Dm.append(ref GLOB.map_reports, this);
    }

    // tg: code/modules/mapping/verify.dm:19
    public override object Destroy(float? force = null)
    {
        Dm.remove(ref GLOB.map_reports, this);
        return base.Destroy(force);
    }

    /// Show a rendered version of this report to a client.
    // tg: code/modules/mapping/verify.dm:25
    public virtual void show_to(client C = null)
    {
        DmList html = Dm.list();
        if (Dm.truthy(crashed))
            Dm.append(ref html, "<p><b>Validation crashed</b>: check the runtime logs.</p>");
        if (!Dm.truthy(loadable))
            Dm.append(ref html, "<p><b>Not loadable</b>: some tiles are missing their turfs or areas.</p>");

        if (Dm.truthy(bad_paths.len))
        {
            Dm.append(ref html, "<p>Bad paths: <ol>");
            foreach (object path in Dm.each(bad_paths))
            {
                var keys = bad_paths[path] as DmList;
                Dm.append(ref html, Dm.text("<li><tt>[]</tt>: used in ([]): <tt>[]</tt>", path, keys.len, keys.Join("</tt>, <tt>")));
            }
            Dm.append(ref html, "</ol></p>");
        }

        if (Dm.truthy(bad_keys.len))
        {
            Dm.append(ref html, "<p>Bad keys: <ul>");
            foreach (object key in Dm.each(bad_keys))
            {
                var messages = bad_keys[key] as DmList;
                Dm.append(ref html, Dm.text("<li><tt>[]</tt>", key));
                if (messages.len == 1)
                    Dm.append(ref html, Dm.text(": []", messages[1]));
                else
                    Dm.append(ref html, Dm.text("<ul><li>[]</li></ul>", messages.Join("</li><li>")));
                Dm.append(ref html, "</li>");
            }
            Dm.append(ref html, "</ul></p>");
        }
        var browser = Dm.@new<datum_browser>(C.mob, Dm.text("[]", tag), "Report for map file " + Dm.str(original_path), 600, 400);
        browser.set_content(html.Join(""));
        browser.open();
    }

    // tg: code/modules/mapping/verify.dm:50
    public override async DmTask<object> Topic(object href = null, DmList href_list = null)
    {
        object handled = await base.Topic(href, href_list);
        if (Dm.truthy(handled) || !Dm.truthy(check_rights(R_ADMIN, FALSE)) || !Dm.truthy(usr.client.holder.CheckAdminHref(href, href_list)))
            return handled;

        if (Dm.truthy(href_list["show"]))
            show_to(usr.client);
        return null;
    }
}

// tg: code/modules/mapping/reader.dm:73
public partial class datum_parsed_map
{
    /// Check a parsed but not yet loaded map for errors.
    ///
    /// Returns a [/datum/map_report] if there are errors or `FALSE` otherwise.
    // tg: code/modules/mapping/verify.dm:66
    public virtual object check_for_errors()
    {
        datum_map_report report = Dm.@new<datum_map_report>(this);
        // build_cache will check bad paths for us
        DmList modelCache = (DmList)build_cache(TRUE, report.bad_paths);

        foreach (object path in Dm.each(report.bad_paths))
        {
            string text = Dm.str(path);
            if (text.Contains("/turf/") || text.Contains("/area/"))
                report.loadable = FALSE;
        }

        // check for tiles with the wrong number of turfs or areas
        foreach (object key in Dm.each(modelCache))
        {
            if (Dm.eq(key, SPACE_KEY))
                continue;
            var model = (DmList)modelCache[key];
            var members = (DmList)model[1];

            int turfs = 0;
            int areas = 0;
            for (int i = 1; i <= members.len; i++)
            {
                object path = members[i];
                turfs += ispath(path, typeof(turf)) ? 1 : 0;
                areas += ispath(path, typeof(area)) ? 1 : 0;
            }

            if (turfs == 0)
            {
                report.loadable = FALSE;
                add_bad_key(report, key, "no turf");
            }
            else if (turfs > 1)
                add_bad_key(report, key, Dm.text("[] stacked turfs", turfs));

            if (areas != 1)
            {
                report.loadable = FALSE;
                add_bad_key(report, key, Dm.text("[] areas instead of 1", areas));
            }
        }

        // return the report
        if (report.bad_paths.len > 0 || report.bad_keys.len > 0 || !Dm.truthy(report.loadable))
        {
            // keep the report around so it can be referenced later
            report.tag = Dm.text("mapreport_[]", ++datum_map_report.tag_number);
            report.crashed = FALSE;
        }
        else
            return FALSE;
        return report;
    }

    // LAZYADD(report.bad_keys[key], message) (__DEFINES/_lists.dm), expanded inline
    private static void add_bad_key(datum_map_report report, object key, string message)
    {
        if (report.bad_keys[key] is not DmList messages)
            report.bad_keys[key] = messages = Dm.list();
        messages.Add(message);
    }
}

public sealed partial class TgState
{
    // tg: code/modules/mapping/verify.dm:13  /datum/map_report var/static/tag_number (rules 10.6)
    internal float datum_map_report__tag_number;
}
