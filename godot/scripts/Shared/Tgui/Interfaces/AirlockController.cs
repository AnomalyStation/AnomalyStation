using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AirlockController;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AirlockController.tsx (package E8: the incinerators'
// airlock consoles). Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AirlockController
{
    // tg: AirlockController.tsx:20
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        string airlockState = data.Str("airlockState");
        string pumpStatus = data.Str("pumpStatus");
        string interiorStatus = data.Str("interiorStatus");
        string exteriorStatus = data.Str("exteriorStatus");
        (string primary, string icon, string color) = GetAirlockStatus(airlockState);

        // tg: AirlockController.tsx:28  <Window width={500} height={190}>
        return c.Window(500, 190, null,
            new UiNode(UiKind.Section) { Title = Tx.airlock_status.Text, Buttons = AirLockButtons(c, airlockState) }.With(
                new UiNode(UiKind.LabeledList).With(
                    new UiNode(UiKind.LabeledItem) { Label = Tx.current_status.Text }.With(new UiNode(UiKind.Box) { Key = "status", Text = primary }),
                    // tg: AirlockController.tsx:36  <PressureIndicator currentStatus={currentStatus} />
                    new UiNode(UiKind.LabeledItem) { Label = Tx.chamber_pressure.Text }.With(PressureIndicator(data, icon, color)),
                    new UiNode(UiKind.LabeledItem) { Label = Tx.control_pump.Text }.With(new UiNode(UiKind.Box) { Key = "pump", Text = NameToUpperCase(pumpStatus) }),
                    new UiNode(UiKind.LabeledItem) { Label = Tx.interior_door.Text }.With(
                        new UiNode(UiKind.Box) { Key = "interior", Color = interiorStatus == "open" ? "good" : null, Text = NameToUpperCase(interiorStatus) }),
                    new UiNode(UiKind.LabeledItem) { Label = Tx.exterior_door.Text }.With(
                        new UiNode(UiKind.Box) { Key = "exterior", Color = exteriorStatus == "open" ? "good" : null, Text = NameToUpperCase(exteriorStatus) }))));
    }

    // tg: AirlockController.tsx:24  str.replace(/^\w/, (c) => c.toUpperCase())
    private static string NameToUpperCase(string str) =>
        str.Length > 0 && (char.IsAsciiLetterOrDigit(str[0]) || str[0] == '_') ? char.ToUpperInvariant(str[0]) + str[1..] : str;

    /// <summary>Displays the buttons on top of the window to cycle the airlock</summary>
    // tg: AirlockController.tsx:60
    private static UiNode AirLockButtons(TguiContext c, string airlockState)
    {
        UiNode Button(string key, string icon, string text, string action) =>
            new UiNode(UiKind.Button) { Key = key, Icon = icon, Text = text, OnClick = () => c.Act(action) };

        switch (airlockState)
        {
            case "pressurize":
            case "depressurize":
                return Button("abort", "stop-circle", Tx.abort.Text, "abort");
            case "closed":
                return new UiNode(UiKind.Fragment).With(
                    Button("cycleInterior", "lock-open", Tx.open_interior_airlock.Text, "cycleInterior"),
                    Button("cycleExterior", "lock-open", Tx.open_exterior_airlock.Text, "cycleExterior"));
            case "inopen":
                return new UiNode(UiKind.Fragment).With(
                    Button("cycleClosed", "lock", Tx.close_interior_airlock.Text, "cycleClosed"),
                    Button("cycleExterior", "sync", Tx.cycle_to_exterior_airlock.Text, "cycleExterior"));
            case "outopen":
                return new UiNode(UiKind.Fragment).With(
                    Button("cycleClosed", "lock", Tx.close_exterior_airlock.Text, "cycleClosed"),
                    Button("cycleInterior", "sync", Tx.cycle_to_interior_airlock.Text, "cycleInterior"));
            default:
                return null;
        }
    }

    /// <summary>Displays the numeric pressure alongside an icon for the user</summary>
    // tg: AirlockController.tsx:107
    private static UiNode PressureIndicator(UiValue data, string icon, string color)
    {
        string sensorPressure = data.Str("sensorPressure");
        bool spin = icon == "fan";

        var box = new UiNode(UiKind.Box) { Key = "pressure", Color = color, Text = Loc.T(Tx.kpa, sensorPressure) };
        // tg: {icon && <Icon name={icon} spin={spin} />}
        return string.IsNullOrEmpty(icon)
            ? box
            : new UiNode(UiKind.Stack) { Align = "center" }.With(box, new UiNode(UiKind.Icon) { Key = "pressure-icon", Icon = icon, Color = color, Spin = spin });
    }

    /// <summary>Displays the current status as two text strings, depending on door state.</summary>
    // tg: AirlockController.tsx:125
    private static (string Primary, string Icon, string Color) GetAirlockStatus(string airlockState) => airlockState switch
    {
        "inopen" => (Tx.interior_airlock_open.Text, "", "good"),
        "pressurize" => (Tx.cycling_to_interior_airlock.Text, "fan", "average"),
        "closed" => (Tx.inactive.Text, "", "white"),
        "depressurize" => (Tx.cycling_to_exterior_airlock.Text, "fan", "average"),
        "outopen" => (Tx.exterior_airlock_open.Text, "exclamation-triangle", "bad"),
        _ => (Tx.unknown.Text, "", "average"),
    };
}
