using System.Globalization;
using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_TrackedPlaytime;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Ported from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/TrackedPlaytime.jsx, a player's tracked playtime: the totals (ghost,
// living, admin), the jobs and the special roles as bars of hours, and for an admin the Job Playtime Exempt checkbox.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class TrackedPlaytime
{
    private const int FailTrackingDisabled = 1;
    private const int FailNoRecords = 2;

    // tg: TrackedPlaytime.jsx:61
    public static UiNode Render(TguiContext c)
    {
        UiValue d = c.Data;
        double failReason = d.Num("failReason");
        UiNode content;
        if (failReason == FailTrackingDisabled)
            content = new UiNode(UiKind.Box) { Key = "fail", Text = Tx.this_server_has_disabled_tracking.Text };
        else if (failReason == FailNoRecords)
            content = new UiNode(UiKind.Box) { Key = "fail", Text = Tx.you_have_no_records.Text };
        else
            content = new UiNode(UiKind.Box) { Key = "report" }.With(
                new UiNode(UiKind.Section) { Key = "total", Title = Tx.total.Text }.With(Playtimes("total", new[]
                {
                    (Tx.ghost.Text, d.Num("ghostTime")), (Tx.living.Text, d.Num("livingTime")), (Tx.admin.Text, d.Num("adminTime")),
                })),
                new UiNode(UiKind.Section)
                {
                    Key = "jobs", Title = Tx.jobs.Text,
                    Buttons = d.Truthy("isAdmin")
                        ? new UiNode(UiKind.Button) { Key = "exempt", Checkbox = d.Truthy("exemptStatus"), Text = Tx.job_playtime_exempt.Text, OnClick = () => c.Act("toggle_exempt") }
                        : null,
                }.With(Playtimes("jobs", Entries(d.Get("jobPlaytimes")))),
                new UiNode(UiKind.Section) { Key = "special", Title = Tx.special.Text }.With(Playtimes("special", Entries(d.Get("specialPlaytimes")))));

        return c.Window(550, 650, Tx.tracked_playtime.Text, new UiNode(UiKind.Box) { Key = "content", Scrollable = true }.With(content));
    }

    private static IEnumerable<(string Name, double Minutes)> Entries(UiValue playtimes)
        => (playtimes?.Fields ?? Array.Empty<KeyValuePair<string, UiValue>>()).Select(f => (f.Key, f.Value.Kind == UiValueKind.Number ? f.Value.Number : 0));

    // tg: TrackedPlaytime.jsx:16  PlaytimeSection
    private static UiNode Playtimes(string key, IEnumerable<(string Name, double Minutes)> playtimes)
    {
        List<(string Name, double Minutes)> sorted = playtimes.Where(p => p.Minutes != 0).OrderByDescending(p => p.Minutes).ToList();
        if (sorted.Count == 0)
            return new UiNode(UiKind.Box) { Key = key, Text = Tx.no_recorded_playtime_hours_for_this_sect.Text };

        double mostPlayed = sorted[0].Minutes;
        var table = new UiNode(UiKind.Table) { Key = key };
        foreach ((string name, double minutes) in sorted)
            table.With(new UiNode(UiKind.TableRow) { Key = name }.With(
                new UiNode(UiKind.TableCell) { Key = "name", Text = name },
                new UiNode(UiKind.TableCell) { Key = "bar" }.With(new UiNode(UiKind.ProgressBar)
                {
                    Value = minutes, MaxValue = mostPlayed, Text = (minutes / 60).ToString("0.0", CultureInfo.InvariantCulture) + "h",
                })));
        return table;
    }
}
