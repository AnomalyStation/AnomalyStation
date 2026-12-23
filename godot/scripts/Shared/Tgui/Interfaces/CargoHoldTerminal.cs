using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_CargoHoldTerminal;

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
            new UiNode(UiKind.Button) { Key = "recalc", Icon = "sync", Text = Tx.recalculate_value.Text, Disabled = !pad, OnClick = () => c.Act("recalc") },
            new UiNode(UiKind.Button)
            {
                Key = "send",
                Icon = sending ? "times" : "arrow-up",
                Text = sending ? Tx.stop_sending.Text : Tx.send_goods.Text,
                Selected = sending,
                Disabled = !pad,
                OnClick = () => c.Act(sending ? "stop" : "send"),
            });
        return c.Window(600, 230, null,
            new UiNode(UiKind.Section) { Key = "valueSection" }.With(new UiNode(UiKind.LabeledList) { Key = "valueList" }.With(
                new UiNode(UiKind.LabeledItem) { Key = "value", Label = Tx.current_cargo_value.Text }.With(
                    new UiNode(UiKind.Box) { Key = "points", Bold = true, Text = Loc.T(Tx.credits, TguiFormat.JsNumber(Math.Round(points, MidpointRounding.AwayFromZero))) }))),
            new UiNode(UiKind.Section) { Key = "padSection", Title = Tx.cargo_pad.Text, Buttons = buttons }.With(new UiNode(UiKind.LabeledList) { Key = "padList" }.With(
                new UiNode(UiKind.LabeledItem) { Key = "status", Label = Tx.status.Text, Color = pad ? "good" : "bad", Text = pad ? Tx.online.Text : Tx.not_found.Text },
                new UiNode(UiKind.LabeledItem) { Key = "report", Label = Tx.cargo_report.Text, Text = data.Str("status_report") })));
    }
}
