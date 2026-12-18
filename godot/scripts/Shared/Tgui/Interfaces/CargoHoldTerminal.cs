using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/CargoHoldTerminal.tsx, the pirates' cargo hold
// terminal: the value of the cargo sold so far and the pad's recalculate and send buttons. tgui-core's AnimatedNumber renders as
// its text. Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class CargoHoldTerminal
{
    // tg: CargoHoldTerminal.tsx:19
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        double points = data.Num("points");
        bool pad = data.Truthy("pad");
        bool sending = data.Truthy("sending");
        var buttons = new UiNode(UiKind.Fragment) { Key = "padButtons" }.With(
            new UiNode(UiKind.Button) { Key = "recalc", Icon = "sync", Text = "Recalculate Value", Disabled = !pad, OnClick = () => c.Act("recalc") },
            new UiNode(UiKind.Button)
            {
                Key = "send",
                Icon = sending ? "times" : "arrow-up",
                Text = sending ? "Stop Sending" : "Send Goods",
                Selected = sending,
                Disabled = !pad,
                OnClick = () => c.Act(sending ? "stop" : "send"),
            });
        return c.Window(600, 230, null,
            new UiNode(UiKind.Section) { Key = "valueSection" }.With(new UiNode(UiKind.LabeledList) { Key = "valueList" }.With(
                new UiNode(UiKind.LabeledItem) { Key = "value", Label = "Current Cargo Value" }.With(
                    new UiNode(UiKind.Box) { Key = "points", Bold = true, Text = TguiFormat.JsNumber(Math.Round(points, MidpointRounding.AwayFromZero)) + " credits" }))),
            new UiNode(UiKind.Section) { Key = "padSection", Title = "Cargo Pad", Buttons = buttons }.With(new UiNode(UiKind.LabeledList) { Key = "padList" }.With(
                new UiNode(UiKind.LabeledItem) { Key = "status", Label = "Status", Color = pad ? "good" : "bad", Text = pad ? "Online" : "Not Found" },
                new UiNode(UiKind.LabeledItem) { Key = "report", Label = "Cargo Report", Text = data.Str("status_report") })));
    }
}
