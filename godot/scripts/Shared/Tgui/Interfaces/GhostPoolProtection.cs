using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_GhostPoolProtection;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Ported from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/GhostPoolProtection.jsx, the admin's Ghost Pool Protection window:
// a button for each way a ghost gets back into the round (green when allowed, red when not), Enable Everything, Disable Everything and
// Apply Changes.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class GhostPoolProtection
{
    // tg: GhostPoolProtection.jsx:36  one of the five toggles
    private static UiNode Toggle(TguiContext c, string key, bool on, string icon, string text) => new UiNode(UiKind.StackItem) { Key = key }.With(
        new UiNode(UiKind.Button)
        {
            Key = key + ":button", Fluid = true, TextAlign = "center", Color = on ? "good" : "bad", Icon = icon, Text = text,
            OnClick = () => c.Act("toggle_" + key),
        });

    // tg: GhostPoolProtection.jsx:6
    public static UiNode Render(TguiContext c)
    {
        UiNode options = new UiNode(UiKind.Section)
        {
            Key = "options", Title = Tx.options.Text,
            Buttons = new UiNode(UiKind.Fragment).With(
                new UiNode(UiKind.Button) { Key = "all", Color = "good", Icon = "plus-circle", Text = Tx.enable_everything.Text, OnClick = () => c.Act("all_roles") },
                new UiNode(UiKind.Button) { Key = "none", Color = "bad", Icon = "minus-circle", Text = Tx.disable_everything.Text, OnClick = () => c.Act("no_roles") }),
        }.With(
            new UiNode(UiKind.NoticeBox)
            {
                Key = "notice", Color = "bad",
                Text = Tx.for_people_creating_a_sneaky_event_if.Text,
            },
            Toggle(c, "events_or_midrounds", c.Data.Truthy("events_or_midrounds"), "meteor", Tx.events_and_midround_rulesets.Text),
            Toggle(c, "spawners", c.Data.Truthy("spawners"), "pastafarianism", Tx.ghost_role_spawners.Text),
            Toggle(c, "station_sentience", c.Data.Truthy("station_sentience"), "user-astronaut", Tx.station_created_sentience.Text),
            Toggle(c, "silicons", c.Data.Truthy("silicons"), "robot", Tx.silicons.Text),
            Toggle(c, "minigames", c.Data.Truthy("minigames"), "gamepad", Tx.minigames.Text),
            new UiNode(UiKind.StackItem) { Key = "apply" }.With(
                new UiNode(UiKind.Button) { Key = "apply:button", Fluid = true, TextAlign = "center", Color = "orange", Icon = "check", Text = Tx.apply_changes.Text, OnClick = () => c.Act("apply_settings") }));

        return c.Window(400, 270, Tx.ghost_pool_protection.Text, options);
    }
}
