using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_TramController;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/TramController.tsx (the tram's controller cabinet,
// tram_controller.dm's ui_data and ui_static_data; it sends dispatch, estop, reset, dopen, dclose and togglesensors).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class TramController
{
    // tg: TramController.tsx:97 and :109
    private static readonly (string, double, double)[] LoadRanges = { ("good", double.NegativeInfinity, 5), ("average", 5, 7.5), ("bad", 7.5, double.PositiveInfinity) };
    private static readonly (string, double, double)[] SpeedRanges = { ("good", 28, double.PositiveInfinity), ("average", 24, 28), ("bad", 0.1, 24), ("white", double.NegativeInfinity, 0) };

    // tg: TramController.tsx:43
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        bool controllerActive = data.Truthy("controllerActive");
        bool controllerOperational = data.Truthy("controllerOperational");
        bool recoveryMode = data.Truthy("recoveryMode");
        double currentSpeed = data.Num("currentSpeed");
        bool statusSF = data.Truthy("statusSF"), statusCE = data.Truthy("statusCE"), statusES = data.Truthy("statusES"), statusPD = data.Truthy("statusPD");
        bool statusDR = data.Truthy("statusDR"), statusCL = data.Truthy("statusCL"), statusBS = data.Truthy("statusBS");
        string tripDestination = c.UseState("tripDestination", "");

        c.WindowTheme = "dark";
        return c.Window(778, 327, Tx.tram_controller.Text,
            new UiNode(UiKind.Stack) { Key = "body" }.With(
                new UiNode(UiKind.StackItem) { Key = "left", Grow = 4 }.With(
                    new UiNode(UiKind.Section) { Key = "status", Title = Tx.system_status.Text }.With(
                        new UiNode(UiKind.LabeledList) { Key = "list" }.With(
                            Item(Tx.system_id.Text, data.Str("transportId")),
                            Item(Tx.controller_queue.Text, controllerActive ? Tx.processing.Text : Tx.ready.Text, controllerActive ? "blue" : "good"),
                            Item(Tx.mechanical_status.Text, controllerOperational ? Tx.normal.Text : Tx.fault.Text, controllerOperational ? "good" : "bad"),
                            Item(Tx.processor_status.Text, recoveryMode ? Tx.overload.Text : Tx.normal.Text, recoveryMode ? "average" : "good"),
                            new UiNode(UiKind.LabeledItem) { Key = "load", Label = Tx.processor_load.Text }.With(
                                new UiNode(UiKind.ProgressBar) { Key = "bar", Value = data.Num("currentLoad"), MinValue = 0, MaxValue = 15, Ranges = LoadRanges }),
                            new UiNode(UiKind.LabeledItem) { Key = "speed", Label = Tx.current_speed.Text }.With(
                                new UiNode(UiKind.ProgressBar)
                                {
                                    Key = "bar", Value = currentSpeed, MinValue = 0, MaxValue = 32, Ranges = SpeedRanges,
                                    Text = Loc.T(Tx.km_h, TguiFormat.ToFixed(currentSpeed * 2.25, 0)),
                                }))),
                    new UiNode(UiKind.Section) { Key = "location", Title = Tx.location_data.Text }.With(
                        new UiNode(UiKind.LabeledList) { Key = "list" }.With(
                            Item(Tx.direction.Text, data.Num("travelDirection") == 4 ? Tx.outbound.Text : Tx.inbound.Text),
                            Item(Tx.idle_platform.Text, data.Str("idlePlatform"), controllerActive ? null : "blue"),
                            Item(Tx.destination_platform.Text, data.Str("destinationPlatform"), controllerActive ? "blue" : null)))),
                new UiNode(UiKind.StackItem) { Key = "right", Grow = 6 }.With(
                    new UiNode(UiKind.Section) { Key = "controls", Title = Tx.controls.Text }.With(
                        new UiNode(UiKind.NoticeBox) { Key = "notice", Text = Tx.nanotrasen_is_not_responsible_for_any_in.Text },
                        Command(c, "reset", "arrows-rotate", "yellow", "28%", Tx.reset_enable.Text),
                        Command(c, "estop", "square", "bad", "28%", Tx.e_stop_disable.Text),
                        new UiNode(UiKind.Button)
                        {
                            Key = "dispatch", Icon = "play", Color = "green", Disabled = statusES || statusSF, Width = "42%", TextAlign = "center",
                            OnClick = () => c.Act("dispatch", ("tripDestination", tripDestination)), Text = Tx.start_destination.Text,
                        },
                        new UiNode(UiKind.Dropdown)
                        {
                            Key = "destination", Width = "98.5%", Options = data.Arr("destinations").Select(d => d.Str("name")).ToList(),
                            TextValue = tripDestination, Tooltip = Tx.pick_a_destination.Text, OnSelected = value => c.SetState("tripDestination", value),
                        },
                        Command(c, "dopen", "bars", "blue", "25%", Tx.open_doors.Text),
                        Command(c, "dclose", "bars", "blue", "25%", Tx.close_doors.Text),
                        Command(c, "togglesensors", "bars", statusBS ? "good" : "bad", "48%", Tx.bypass_door_sensors.Text)),
                    new UiNode(UiKind.Section) { Key = "operational", Title = Tx.operational.Text }.With(
                        Lamp(Tx.estop.Text, statusES ? "red" : "transparent"),
                        Lamp(Tx.fault_2.Text, statusSF ? "yellow" : "transparent"),
                        Lamp(Tx.comms.Text, statusCE ? "teal" : "transparent"),
                        Lamp(Tx.rqst.Text, statusPD ? "blue" : "transparent"),
                        Lamp(Tx.doors.Text, statusDR ? "transparent" : "blue"),
                        Lamp(Tx.busy.Text, statusCL ? "blue" : "transparent")))));
    }

    private static UiNode Item(string label, string text, string color = null)
        => new UiNode(UiKind.LabeledItem) { Key = label, Label = label, Color = color, Text = text };

    private static UiNode Command(TguiContext c, string action, string icon, string color, string width, string text)
        => new UiNode(UiKind.Button) { Key = action, Icon = icon, Color = color, Width = width, TextAlign = "center", OnClick = () => c.Act(action), Text = text };

    private static UiNode Lamp(string text, string color)
        => new UiNode(UiKind.Button) { Key = text, Color = color, Width = "16%", TextAlign = "center", Text = text };
}
