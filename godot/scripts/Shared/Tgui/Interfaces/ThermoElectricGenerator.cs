using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_ThermoElectricGenerator;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/ThermoElectricGenerator.tsx (engineering package E11). The
// window reads tg's ui_data of the thermoelectric generator (thermoelectric_generator.dm:140): an error, or the last output and the cold
// and hot loops' inlet and outlet temperatures and pressures. It sends no act. The kit has no margin (the loop titles' m={1}).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class ThermoElectricGenerator
{
    // tg: tgui/packages/tgui/interfaces/ThermoElectricGenerator.tsx:20
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        string error = data.Str("error_message");
        // tg: ThermoElectricGenerator.tsx:28
        if (!string.IsNullOrEmpty(error))
            return c.Window(320, 100, null,
                new UiNode(UiKind.Section).With(new UiNode(UiKind.Box) { Key = "error", Text = Loc.T(Tx.error, error) }));

        // tg: ThermoElectricGenerator.tsx:38  <Window width={350} height={195}>
        return c.Window(350, 195, null,
            new UiNode(UiKind.Section).With(
                new UiNode(UiKind.Box).With(
                    new UiNode(UiKind.Box) { Key = "output", Text = Loc.T(Tx.last_output, data.Str("last_power_output")) },
                    new UiNode(UiKind.Divider),
                    new UiNode(UiKind.Box) { Key = "cold", Color = "cyan", Bold = true, Text = Tx.cold_loop.Text },
                    Loop("cold", data.Arr("cold_data"))),
                new UiNode(UiKind.Box).With(
                    new UiNode(UiKind.Box) { Key = "hot", Color = "red", Bold = true, Text = Tx.hot_loop.Text },
                    Loop("hot", data.Arr("hot_data")))));
    }

    // tg: ThermoElectricGenerator.tsx:47  {cold_data.map((data, index) => ...)}, :64 the same for hot_data
    private static UiNode Loop(string loop, IReadOnlyList<UiValue> circulators)
    {
        var all = new UiNode(UiKind.Fragment);
        if (circulators == null)
            return all;
        for (int index = 0; index < circulators.Count; index++)
        {
            UiValue d = circulators[index];
            all.Children.Add(new UiNode(UiKind.Box) { Key = loop + index }.With(
                new UiNode(UiKind.Box) { Key = loop + index + "-temperature", Text = Loc.T(Tx.temperature_inlet_k_outlet_k, Num(d, "temperature_inlet"), Num(d, "temperature_outlet")) },
                new UiNode(UiKind.Box) { Key = loop + index + "-pressure", Text = Loc.T(Tx.pressure_inlet_kpa_outlet_kpa, Num(d, "pressure_inlet"), Num(d, "pressure_outlet")) }));
        }
        return all;
    }

    private static string Num(UiValue d, string key) => TguiFormat.JsNumber(d.Num(key));
}
