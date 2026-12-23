using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_ModularShieldGen;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/ModularShieldGen.tsx (engineering package E10). The
// window reads tg's ui_data of the modular shield generator (modular_shield.dm:273) and sends its three acts: set_radius,
// toggle_exterior, toggle_shields. Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class ModularShieldGen
{
    // tg: tgui/packages/tgui/interfaces/ModularShieldGen.tsx:28
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        double maxStrength = data.Num("max_strength");
        double maxRegeneration = data.Num("max_regeneration");
        double currentRegeneration = data.Num("current_regeneration");
        double maxRadius = data.Num("max_radius");
        double currentRadius = data.Num("current_radius");
        double currentStrength = data.Num("current_strength");
        bool active = data.Truthy("active");
        bool exteriorOnly = data.Truthy("exterior_only");
        bool recovering = data.Truthy("recovering");
        bool initiatingField = data.Truthy("initiating_field");

        // tg: ModularShieldGen.tsx:44  <Window title="Modular Shield Generator" width={690} height={225}>
        return c.Window(690, 225, Tx.modular_shield_generator.Text,
            new UiNode(UiKind.Stack) { Fill = true }.With(
                // tg: ModularShieldGen.tsx:47
                new UiNode(UiKind.StackItem) { Grow = 2 }.With(
                    new UiNode(UiKind.Section) { Title = Tx.shield_strength.Text, Color = recovering ? "red" : "white" }.With(
                        Bar("strength", currentStrength, maxStrength, $"{TguiFormat.JsNumber(currentStrength)}/{TguiFormat.JsNumber(maxStrength)}")),
                    // tg: ModularShieldGen.tsx:64
                    new UiNode(UiKind.Section) { Title = Tx.regeneration_and_radius.Text }.With(
                        Bar("regeneration", currentRegeneration, maxRegeneration,
                            Loc.T(Tx.regeneration, TguiFormat.JsNumber(currentRegeneration), TguiFormat.JsNumber(maxRegeneration))),
                        new UiNode(UiKind.Section).With(
                            Bar("radius", currentRadius, maxRadius, Loc.T(Tx.radius, TguiFormat.JsNumber(currentRadius), TguiFormat.JsNumber(maxRadius)))))),
                // tg: ModularShieldGen.tsx:91
                new UiNode(UiKind.StackItem) { Grow = 1 }.With(
                    new UiNode(UiKind.Section) { Title = Tx.settings.Text }.With(
                        new UiNode(UiKind.LabeledList).With(
                            new UiNode(UiKind.LabeledItem) { Label = Tx.set_radius.Text }.With(
                                new UiNode(UiKind.NumberInput)
                                {
                                    Key = "set-radius",
                                    Disabled = active,
                                    Fluid = true,
                                    Step = 1,
                                    Value = currentRadius,
                                    MinValue = 3,
                                    MaxValue = maxRadius,
                                    CommitOnly = true,
                                    OnChange = value => c.Act("set_radius", ("new_radius", value)),
                                }),
                            // tg: ModularShieldGen.tsx:107
                            new UiNode(UiKind.LabeledItem) { Label = Tx.limitations.Text }.With(
                                new UiNode(UiKind.Button)
                                {
                                    Key = "exterior",
                                    Disabled = active,
                                    Text = exteriorOnly ? Tx.external_only.Text : Tx.internal_external.Text,
                                    OnClick = () => c.Act("toggle_exterior"),
                                }))),
                    // tg: ModularShieldGen.tsx:117
                    new UiNode(UiKind.Section).With(
                        new UiNode(UiKind.LabeledList).With(
                            new UiNode(UiKind.LabeledItem) { Label = Tx.toggle_power.Text }.With(
                                new UiNode(UiKind.Button)
                                {
                                    Key = "power",
                                    Bold = true,
                                    Disabled = recovering || initiatingField,
                                    Selected = active,
                                    Text = active ? Tx.on.Text : Tx.off.Text,
                                    Icon = "power-off",
                                    OnClick = () => c.Act("toggle_shields"),
                                }))))));
    }

    // tg: ModularShieldGen.tsx:53  <ProgressBar value maxValue ranges={good: [max * 0.75, max], average: [max * 0.25, max * 0.75], bad: [0, max * 0.25]}>
    internal static UiNode Bar(string key, double value, double max, string text) => new UiNode(UiKind.ProgressBar)
    {
        Key = key,
        Value = value,
        MinValue = 0,
        MaxValue = max,
        Ranges = new[]
        {
            ("good", max * 0.75, max),
            ("average", max * 0.25, max * 0.75),
            ("bad", 0.0, max * 0.25),
        },
        Text = text,
    };
}
