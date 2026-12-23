using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_LaborClaimConsole;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/LaborClaimConsole.jsx (Lavaland L2b, D304).
// The window reads tg's ui_data and ui_static_data of the labour camp's point claim console (laborstacker.dm:49, :79) and
// sends claim_points and move_shuttle. Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class LaborClaimConsole
{
    // tg: LaborClaimConsole.jsx:6
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        bool can_go_home = data.Truthy("can_go_home");
        double unclaimed_points = data.Num("unclaimed_points");
        var list = new UiNode(UiKind.LabeledList) { Key = "status" }.With(
            new UiNode(UiKind.LabeledItem) { Key = "info", Label = Tx.status.Text, Text = data.Str("status_info") });
        if (data.Truthy("shuttle_exists"))
            list.With(new UiNode(UiKind.LabeledItem) { Key = "shuttle", Label = Tx.shuttle_controls.Text }.With(
                new UiNode(UiKind.Button)
                {
                    Key = "move",
                    Text = Tx.move_shuttle.Text,
                    Disabled = !can_go_home,
                    OnClick = () => c.Act("move_shuttle"),
                }));
        list.With(
            new UiNode(UiKind.LabeledItem) { Key = "points", Label = Tx.points.Text, Text = data.Str("id_points") },
            new UiNode(UiKind.LabeledItem)
            {
                Key = "unclaimed",
                Label = Tx.unclaimed_points.Text,
                Text = data.Str("unclaimed_points"),
                Buttons = new UiNode(UiKind.Button)
                {
                    Key = "claim",
                    Text = Tx.claim_points.Text,
                    Disabled = unclaimed_points == 0,
                    OnClick = () => c.Act("claim_points"),
                },
            });
        // tg: LaborClaimConsole.jsx:17  <Window width={315} height={440}>
        return c.Window(315, 440, null,
            new UiNode(UiKind.Section) { Key = "main" }.With(list),
            new UiNode(UiKind.Section) { Key = "directions", Title = Tx.directions.Text }.With(new UiNode(UiKind.Box)
            {
                Wrap = true,
                Text = Tx.collect_boulders_and_ores_from_the_minin.Text,
            }));
    }
}
