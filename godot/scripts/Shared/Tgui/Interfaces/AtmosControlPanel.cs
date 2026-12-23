using System.Globalization;
using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AtmosControlPanel;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Ported from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AtmosControlPanel.jsx, the admin's SSair Control Panel: freeze or
// unfreeze the air subsystem, its counts, the display switches, and the excited groups with a button that moves the admin to the group.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AtmosControlPanel
{
    // tg: AtmosControlPanel.jsx:8
    public static UiNode Render(TguiContext c)
    {
        bool frozen = c.Data.Num("frozen") == 1;
        string Count(string key) => c.Data.Num(key).ToString("0", CultureInfo.InvariantCulture);
        bool displayMax = c.Data.Num("display_max") == 1;

        // tg: :11  the groups sorted by their id (the area name and the index)
        var groups = c.Data.Arr("excited_groups").Select((g, i) => (Group: g, Id: g.Str("area") + i)).OrderBy(g => g.Id, StringComparer.Ordinal).ToList();

        var rows = new List<UiNode>
        {
            new UiNode(UiKind.TableRow) { Key = "header" }.With(
                new UiNode(UiKind.TableCell) { Key = "h-area", Text = Tx.area_name.Text },
                new UiNode(UiKind.TableCell) { Key = "h-breakdown", Text = Tx.breakdown.Text },
                new UiNode(UiKind.TableCell) { Key = "h-dismantle", Text = Tx.dismantle.Text },
                new UiNode(UiKind.TableCell) { Key = "h-turfs", Text = Tx.turfs.Text },
                new UiNode(UiKind.TableCell) { Key = "h-max", Text = displayMax ? Tx.max_share.Text : "" },
                new UiNode(UiKind.TableCell) { Key = "h-display", Text = Tx.display.Text }),
        };
        foreach ((UiValue group, string id) in groups)
        {
            string spot = group.Str("jump_to");
            string reference = group.Str("group");
            rows.Add(new UiNode(UiKind.TableRow) { Key = "row:" + id }.With(
                new UiNode(UiKind.TableCell) { Key = "area:" + id }.With(new UiNode(UiKind.Button) { Key = "jump:" + id, Text = group.Str("area"), OnClick = () => c.Act("move-to-target", ("spot", spot)) }),
                new UiNode(UiKind.TableCell) { Key = "breakdown:" + id, Text = group.Num("breakdown").ToString("0.##", CultureInfo.InvariantCulture) },
                new UiNode(UiKind.TableCell) { Key = "dismantle:" + id, Text = group.Num("dismantle").ToString("0.##", CultureInfo.InvariantCulture) },
                new UiNode(UiKind.TableCell) { Key = "size:" + id, Text = group.Num("size").ToString("0", CultureInfo.InvariantCulture) },
                new UiNode(UiKind.TableCell) { Key = "max:" + id, Text = displayMax ? group.Num("max_share").ToString("0.##", CultureInfo.InvariantCulture) : "" },
                new UiNode(UiKind.TableCell) { Key = "show:" + id }.With(new UiNode(UiKind.Button) { Key = "show-button:" + id, Checkbox = group.Truthy("should_show"), OnClick = () => c.Act("toggle_show_group", ("group", reference)) })));
        }

        return c.Window(900, 500, Tx.ssair_control_panel.Text, new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "top" }.With(new UiNode(UiKind.Section).With(new UiNode(UiKind.Stack) { Align = "center" }.With(
                new UiNode(UiKind.StackItem) { Key = "freeze" }.With(new UiNode(UiKind.Button) { Key = "freeze-button", Color = frozen ? "good" : "bad", Text = frozen ? Tx.freeze_subsystem.Text : Tx.unfreeze_subsystem.Text, OnClick = () => c.Act("toggle-freeze") }),
                new UiNode(UiKind.StackItem) { Key = "fire", Text = Loc.T(Tx.fire_cnt, Count("fire_count")) },
                new UiNode(UiKind.StackItem) { Key = "active", Text = Loc.T(Tx.active_turfs, Count("active_size")) },
                new UiNode(UiKind.StackItem) { Key = "excited", Text = Loc.T(Tx.excited_groups, Count("excited_size")) },
                new UiNode(UiKind.StackItem) { Key = "hotspots", Text = Loc.T(Tx.hotspots, Count("hotspots_size")) },
                new UiNode(UiKind.StackItem) { Key = "conducting", Text = Loc.T(Tx.superconductors, Count("conducting_size")) },
                new UiNode(UiKind.StackItem) { Key = "personal" }.With(new UiNode(UiKind.Button) { Key = "personal-button", Checkbox = c.Data.Truthy("showing_user"), Text = Tx.personal_view.Text, OnClick = () => c.Act("toggle_user_display") }),
                new UiNode(UiKind.StackItem) { Key = "all" }.With(new UiNode(UiKind.Button) { Key = "all-button", Checkbox = c.Data.Truthy("show_all"), Text = Tx.display_all.Text, OnClick = () => c.Act("toggle_show_all") })))),
            new UiNode(UiKind.StackItem) { Key = "groups", Grow = 1 }.With(new UiNode(UiKind.Section) { Fill = true, Scrollable = true }.With(new UiNode(UiKind.Table).With(rows)))));
    }
}
