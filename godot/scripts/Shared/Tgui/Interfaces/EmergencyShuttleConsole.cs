using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_EmergencyShuttleConsole;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/EmergencyShuttleConsole.tsx. Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class EmergencyShuttleConsole
{
    // tg: EmergencyShuttleConsole.tsx:21
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        bool enabled = data.Truthy("enabled");
        bool emagged = data.Truthy("emagged");
        bool enginesStarted = data.Truthy("engines_started");

        var authorizations = new UiNode(UiKind.Section) { Key = "authorizations", Title = Tx.authorizations.Text };
        authorizations.Buttons = new UiNode(UiKind.Box)
        {
            Key = "remaining",
            Bold = true,
            Color = emagged ? "bad" : "good",
            Text = emagged ? Tx.error.Text : Loc.T(Tx.remaining, data.Str("authorizations_remaining")),
        };
        int shown = 0;
        foreach (UiValue authorization in data.Get("authorizations").Items)
        {
            authorizations.Children.Add(new UiNode(UiKind.Box)
            {
                Key = "auth:" + authorization.Str("name"),
                Bold = true,
                FontSize = "16px",
                Text = authorization.Str("name") + " (" + authorization.Str("job") + ")",
            });
            shown++;
        }
        if (shown == 0)
            authorizations.Children.Add(new UiNode(UiKind.Box) { Key = "none", Bold = true, TextAlign = "center", FontSize = "16px", Color = "average", Text = Tx.no_active_authorizations.Text });

        var launch = new UiNode(UiKind.Section) { Key = "launch", Title = Tx.early_launch_authorization.Text };
        launch.Buttons = new UiNode(UiKind.Button) { Key = "abort", Color = "bad", Disabled = !enabled, Icon = "times", Text = Tx.repeal_all.Text, OnClick = () => c.Act("abort") };
        launch.Children.Add(new UiNode(UiKind.Stack) { Key = "buttons" }.With(
            new UiNode(UiKind.StackItem) { Key = "a", Grow = 1 }.With(new UiNode(UiKind.Button) { Key = "authorize", Color = "good", Disabled = !enabled, Fluid = true, Icon = "exclamation-triangle", Text = Tx.authorize.Text, OnClick = () => c.Act("authorize") }),
            new UiNode(UiKind.StackItem) { Key = "r", Grow = 1 }.With(new UiNode(UiKind.Button) { Key = "repeal", Disabled = !enabled, Fluid = true, Icon = "minus", Text = Tx.repeal.Text, OnClick = () => c.Act("repeal") })));
        launch.Children.Add(authorizations);

        return c.Window(400, 350, null, new UiNode(UiKind.Section) { Key = "root" }.With(
            new UiNode(UiKind.Box) { Key = "timer", Bold = true, FontSize = "40px", TextAlign = "center", Text = data.Str("timer_str") },
            new UiNode(UiKind.Box) { Key = "engines", TextAlign = "center", FontSize = "16px" }.With(
                new UiNode(UiKind.Box) { Key = "label", Bold = true, Text = Tx.engines.Text },
                new UiNode(UiKind.Box) { Key = "state", Color = enginesStarted ? "good" : "average", Text = enginesStarted ? Tx.online.Text : Tx.idle.Text }),
            launch));
    }
}
