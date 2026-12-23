using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_Common_PortableAtmos;

namespace Anomaly.Client.Shared.Tgui.Interfaces.Common;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/common/PortableAtmos.tsx (package E3, docs/ai/specs/engineering.md:
// the status and holding tank sections of the PortablePump and PortableScrubber windows). Original copyright and license: tgstation,
// AGPL-3.0 (code). See ../tgstation/LICENSE.
//
// tgui-core's AnimatedNumber renders as its text (the number drawn at once, as the other interfaces do). The kit's LabeledItem has no
// colour prop: the Port row's colour is on its text, as the air alarm's rows do. The kit's Height is a minimum, so the holding tank
// section's minHeight="82px" is its Height.

public static class PortableAtmos
{
    // tg: PortableAtmos.tsx:25  PortableBasicInfo (a fragment of two sections)
    public static UiNode PortableBasicInfo(TguiContext c)
    {
        UiValue data = c.Data;
        bool connected = data.Truthy("connected");
        UiValue holding = data.Field("holding");
        bool hasHolding = holding != null && holding.Truthy;
        bool on = data.Truthy("on");
        double pressure = data.Num("pressure");
        bool hasHypernobCrystal = data.Truthy("hasHypernobCrystal");
        bool reactionSuppressionEnabled = data.Truthy("reactionSuppressionEnabled");

        return new UiNode(UiKind.Fragment).With(
            // tg: PortableAtmos.tsx:40
            new UiNode(UiKind.Section)
            {
                Title = Tx.status.Text,
                Buttons = new UiNode(UiKind.Button)
                {
                    Key = "power",
                    Icon = on ? "power-off" : "times",
                    Text = on ? Tx.on.Text : Tx.off.Text,
                    Selected = on,
                    OnClick = () => c.Act("power"),
                },
            }.With(
                new UiNode(UiKind.LabeledList).With(
                    new UiNode(UiKind.LabeledItem) { Label = Tx.pressure.Text }.With(
                        new UiNode(UiKind.Box) { Key = "pressure-readout", Text = Loc.T(Tx.kpa, TguiFormat.JsNumber(pressure)) }),
                    new UiNode(UiKind.LabeledItem) { Label = Tx.port.Text }.With(
                        new UiNode(UiKind.Box) { Key = "port", Color = connected ? "good" : "average", Text = connected ? Tx.connected.Text : Tx.not_connected.Text }),
                    // tg: PortableAtmos.tsx:61
                    hasHypernobCrystal
                        ? new UiNode(UiKind.LabeledItem) { Label = Tx.reaction_suppression.Text }.With(
                            new UiNode(UiKind.Button)
                            {
                                Key = "reaction_suppression",
                                Icon = reactionSuppressionEnabled ? "snowflake" : "times",
                                Text = reactionSuppressionEnabled ? Tx.enabled.Text : Tx.disabled.Text,
                                Selected = reactionSuppressionEnabled,
                                OnClick = () => c.Act("reaction_suppression"),
                            })
                        : null)),
            // tg: PortableAtmos.tsx:74
            new UiNode(UiKind.Section)
            {
                Title = Tx.holding_tank.Text,
                Height = "82px",
                Buttons = new UiNode(UiKind.Button)
                {
                    Key = "eject",
                    Icon = "eject",
                    Text = Tx.eject.Text,
                    Disabled = !hasHolding,
                    OnClick = () => c.Act("eject"),
                },
            }.With(
                hasHolding
                    ? new UiNode(UiKind.LabeledList).With(
                        new UiNode(UiKind.LabeledItem) { Label = Tx.label.Text }.With(
                            new UiNode(UiKind.Box) { Key = "holding-name", Text = holding.Str("name") }),
                        new UiNode(UiKind.LabeledItem) { Label = Tx.pressure.Text }.With(
                            new UiNode(UiKind.Box) { Key = "holding-pressure", Text = Loc.T(Tx.kpa, TguiFormat.JsNumber(holding.Num("pressure"))) }))
                    : new UiNode(UiKind.Box) { Key = "no-holding", Color = "average", Text = Tx.no_holding_tank.Text }));
    }
}
