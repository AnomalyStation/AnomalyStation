using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_DisposalUnit;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/DisposalUnit.tsx (D325: the disposal system).
// The window reads tg's ui_data of the disposal bin (disposal/bin.dm:527) and sends handle-0/1, pump-0/1 and eject.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class DisposalUnit
{
    // tg: DisposalUnit.tsx:20
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        bool flush = data.Truthy("flush"), fullPressure = data.Truthy("full_pressure"), charging = data.Truthy("pressure_charging");
        bool panelOpen = data.Truthy("panel_open"), isAi = data.Truthy("isai");
        // tg: DisposalUnit.tsx:26
        (string stateColor, string stateText) = fullPressure ? ("good", Tx.ready.Text)
            : panelOpen ? ("bad", Tx.power_disabled.Text)
            : charging ? ("average", Tx.pressurizing.Text)
            : ("bad", Tx.off.Text);
        // tg: DisposalUnit.tsx:40  <Window width={300} height={180}>
        return c.Window(300, 180, null,
            new UiNode(UiKind.Section).With(
                new UiNode(UiKind.LabeledList).With(
                    new UiNode(UiKind.LabeledItem) { Label = Tx.state.Text, Color = stateColor, Text = stateText },
                    new UiNode(UiKind.LabeledItem) { Label = Tx.pressure.Text }.With(
                        new UiNode(UiKind.ProgressBar) { Key = "per", Value = data.Num("per"), Color = "good" }),
                    new UiNode(UiKind.LabeledItem) { Label = Tx.handle.Text }.With(
                        new UiNode(UiKind.Button)
                        {
                            Key = "handle",
                            Icon = flush ? "toggle-on" : "toggle-off",
                            Disabled = isAi || panelOpen,
                            Text = flush ? Tx.disengage.Text : Tx.engage.Text,
                            OnClick = () => c.Act(flush ? "handle-0" : "handle-1"),
                        }),
                    new UiNode(UiKind.LabeledItem) { Label = Tx.eject.Text }.With(
                        new UiNode(UiKind.Button)
                        {
                            Key = "eject",
                            Icon = "sign-out-alt",
                            Disabled = isAi,
                            Text = Tx.eject_contents.Text,
                            OnClick = () => c.Act("eject"),
                        }),
                    new UiNode(UiKind.LabeledItem) { Label = Tx.power.Text }.With(
                        new UiNode(UiKind.Button)
                        {
                            Key = "power",
                            Icon = "power-off",
                            Disabled = panelOpen,
                            Selected = charging,
                            OnClick = () => c.Act(charging ? "pump-0" : "pump-1"),
                        }))));
    }
}
