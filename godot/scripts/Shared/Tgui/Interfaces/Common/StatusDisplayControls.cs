using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_Common_StatusDisplayControls;

namespace Anomaly.Client.Shared.Tgui.Interfaces.Common;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/common/StatusDisplayControls.tsx (M10 slice G5: the
// communications console's status display page). Engine-free. useSharedState is the window's local state here.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class StatusDisplayControls
{
    // tg: common/StatusDisplayControls.tsx:11
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        int maxStatusLineLength = (int)data.Num("maxStatusLineLength");
        string upperText = c.UseState("statusUpperText", data.Str("upperText") ?? "");
        string lowerText = c.UseState("statusLowerText", data.Str("lowerText") ?? "");

        UiNode Picture(string key, string icon, string text, string picture, string color = null) => new UiNode(UiKind.Button)
        {
            Key = key,
            Icon = icon,
            Color = color,
            Text = text,
            OnClick = () => c.Act("setStatusPicture", ("picture", picture)),
        };

        return new UiNode(UiKind.Fragment).With(
            new UiNode(UiKind.Section) { Key = "states" }.With(
                Picture("off", "toggle-off", Tx.off.Text, "blank", "bad"),
                Picture("shuttle", "space-shuttle", Tx.shuttle_eta_off.Text, "shuttle")),
            new UiNode(UiKind.Section) { Key = "graphics", Title = Tx.graphics.Text }.With(
                Picture("default", "flag", Tx.logo.Text, "default"),
                Picture("currentalert", "exclamation", Tx.security_alert_level.Text, "currentalert"),
                Picture("lockdown", "exclamation-triangle", Tx.lockdown.Text, "lockdown"),
                Picture("biohazard", "biohazard", Tx.biohazard.Text, "biohazard"),
                Picture("radiation", "radiation", Tx.radiation.Text, "radiation")),
            new UiNode(UiKind.Section) { Key = "message", Title = Tx.message.Text }.With(
                new UiNode(UiKind.Stack) { Vertical = true, Align = "stretch" }.With(
                    new UiNode(UiKind.StackItem) { Key = "upper" }.With(new UiNode(UiKind.Input)
                    {
                        Key = "upperText",
                        Fluid = true,
                        MaxLength = maxStatusLineLength,
                        TextValue = upperText,
                        OnInput = v => c.SetState("statusUpperText", v),
                    }),
                    new UiNode(UiKind.StackItem) { Key = "lower" }.With(new UiNode(UiKind.Input)
                    {
                        Key = "lowerText",
                        Fluid = true,
                        MaxLength = maxStatusLineLength,
                        TextValue = lowerText,
                        OnInput = v => c.SetState("statusLowerText", v),
                    }),
                    new UiNode(UiKind.StackItem) { Key = "send" }.With(new UiNode(UiKind.Button)
                    {
                        Key = "sendStatus",
                        Icon = "comment-o",
                        Text = Tx.send.Text,
                        OnClick = () => c.Act("setStatusMessage",
                            ("upperText", c.UseState("statusUpperText", "")), ("lowerText", c.UseState("statusLowerText", ""))),
                    }))));
    }
}
