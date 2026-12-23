using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_PortableGenerator;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/PortableGenerator.jsx (M7 slice 2, D162).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class PortableGenerator
{
    // tg: tgui/packages/tgui/interfaces/PortableGenerator.jsx:14
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        double stackPercent = data.Num("stack_percent");
        bool active = data.Truthy("active");
        double sheets = data.Num("sheets");
        double currentHeat = data.Num("current_heat");
        bool connected = data.Truthy("connected");
        string stackPercentState = stackPercent > 50 ? "good" : stackPercent > 15 ? "average" : "bad";

        // tg: PortableGenerator.jsx:22  <Window width={450} height={340}> <Window.Content scrollable>
        return c.Window(450, 340, null,
            // tg: PortableGenerator.jsx:24
            !data.Truthy("anchored") ? new UiNode(UiKind.NoticeBox) { Text = Tx.generator_not_anchored.Text } : null,
            // tg: PortableGenerator.jsx:25
            new UiNode(UiKind.Section) { Title = Tx.status.Text }.With(
                new UiNode(UiKind.LabeledList).With(
                    new UiNode(UiKind.LabeledItem) { Label = Tx.power_switch.Text }.With(
                        new UiNode(UiKind.Button)
                        {
                            Key = "power",
                            Icon = active ? "power-off" : "times",
                            OnClick = () => c.Act("toggle_power"),
                            Disabled = !data.Truthy("ready_to_boot"),
                            Text = active ? Tx.on.Text : Tx.off.Text,
                        }),
                    new UiNode(UiKind.LabeledItem) { Label = Loc.T(Tx.sheets, data.Str("sheet_name")) }.With(
                        new UiNode(UiKind.Box) { Key = "sheets", Color = stackPercentState, Text = TguiFormat.JsNumber(sheets) },
                        sheets >= 1
                            ? new UiNode(UiKind.Button)
                            {
                                Key = "eject",
                                Icon = "eject",
                                Disabled = active,
                                OnClick = () => c.Act("eject"),
                                Text = Tx.eject.Text,
                            }
                            : null),
                    new UiNode(UiKind.LabeledItem) { Label = Tx.current_sheet_level.Text }.With(
                        new UiNode(UiKind.ProgressBar)
                        {
                            Key = "level",
                            Value = stackPercent / 100,
                            Ranges = new[]
                            {
                                ("good", 0.1, double.PositiveInfinity),
                                ("average", 0.01, 0.1),
                                ("bad", double.NegativeInfinity, 0.01),
                            },
                        }),
                    new UiNode(UiKind.LabeledItem) { Label = Tx.heat_level.Text }.With(
                        currentHeat < 100
                            ? new UiNode(UiKind.Box) { Key = "heat", Color = "good", Text = Tx.nominal.Text }
                            : currentHeat < 200
                                ? new UiNode(UiKind.Box) { Key = "heat", Color = "average", Text = Tx.caution.Text }
                                : new UiNode(UiKind.Box) { Key = "heat", Color = "bad", Text = Tx.danger.Text }))),
            // tg: PortableGenerator.jsx:78
            new UiNode(UiKind.Section) { Title = Tx.output.Text }.With(
                new UiNode(UiKind.LabeledList).With(
                    new UiNode(UiKind.LabeledItem) { Label = Tx.current_output.Text }.With(
                        new UiNode(UiKind.Box) { Key = "output", Text = data.Str("power_output") }),
                    new UiNode(UiKind.LabeledItem) { Label = Tx.adjust_output.Text }.With(
                        new UiNode(UiKind.Button) { Key = "lower", Icon = "minus", OnClick = () => c.Act("lower_power"), Text = data.Str("power_generated") },
                        new UiNode(UiKind.Button) { Key = "higher", Icon = "plus", OnClick = () => c.Act("higher_power"), Text = data.Str("power_generated") }),
                    new UiNode(UiKind.LabeledItem) { Label = Tx.power_available.Text }.With(
                        new UiNode(UiKind.Box)
                        {
                            Key = "available",
                            Color = !connected ? "bad" : null,
                            Text = connected ? data.Str("power_available") : Tx.unconnected.Text,
                        }))));
    }
}
