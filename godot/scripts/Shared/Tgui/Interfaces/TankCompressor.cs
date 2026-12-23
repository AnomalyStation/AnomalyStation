using System.Collections.Generic;
using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_TankCompressor;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/TankCompressor.tsx: the tank section (its notice by
// pressure and leak, the pressure gauge, the flow rate knob with its max and reset buttons, the compressor switch, the eject
// button), and the disk section with the gas records as vertical tabs: the selected record's title, time, source, gases and its
// save and delete buttons. Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class TankCompressor
{
    // tg: TankCompressor.tsx:52
    public static UiNode Render(TguiContext c) => c.Window(440, 440, Tx.tank_compressor.Text, TankCompressorContent(c));

    // tg: TankCompressor.tsx:62
    private static UiNode TankCompressorContent(TguiContext c)
    {
        UiValue data = c.Data;
        string disk = data.Str("disk", null);
        string storage = data.Str("storage");
        return new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            TankCompressorControls(c),
            new UiNode(UiKind.StackItem) { Grow = 1 }.With(new UiNode(UiKind.Section)
            {
                Key = "disk",
                Scrollable = true,
                Fill = true,
                Title = !string.IsNullOrEmpty(disk) ? disk + " (" + storage + ")" : Tx.no_disk_inserted.Text,
                Buttons = new UiNode(UiKind.Button) { Key = "eject_disk", Icon = "eject", Disabled = string.IsNullOrEmpty(disk), Text = Tx.eject_disk.Text, OnClick = () => c.Act("eject_disk") },
            }.With(TankCompressorRecords(c))));
    }

    // tg: TankCompressor.tsx:93
    private static UiNode TankCompressorControls(TguiContext c)
    {
        UiValue data = c.Data;
        bool tankPresent = data.Truthy("tankPresent");
        bool leaking = data.Truthy("leaking");
        double lastPressure = data.Num("lastPressure");
        double leakPressure = data.Num("leakPressure");
        double fragmentPressure = data.Num("fragmentPressure");
        double tankPressure = data.Num("tankPressure");
        double maxTransfer = data.Num("maxTransfer");
        bool active = data.Truthy("active");
        double transferRate = data.Num("transferRate");
        double ejectPressure = data.Num("ejectPressure");
        double pressure = tankPresent ? tankPressure : lastPressure;
        bool usingLastData = lastPressure != 0 && !tankPresent;
        string noticeColor = usingLastData || leaking || pressure > fragmentPressure ? "bad"
            : !tankPresent ? "blue"
            : pressure > leakPressure ? "average"
            : "good";
        string noticeText = usingLastData ? Tx.tank_destroyed_displaying_last_recorded.Text
            : !tankPresent ? Tx.no_tank_detected.Text
            : leaking ? Tx.tank_leaking.Text
            : pressure == 0 ? Tx.no_pressure_detected.Text
            : pressure < leakPressure ? Tx.tank_pressure_nominal.Text
            : pressure < fragmentPressure ? Tx.leak_hazard.Text
            : Tx.explosive_hazard.Text;

        return new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Section)
        {
            Key = "tank",
            Title = Tx.tank.Text,
            Buttons = new UiNode(UiKind.Button)
            {
                Key = "eject_tank", Icon = "eject", Disabled = !tankPresent || tankPressure > ejectPressure, Text = Tx.eject_tank.Text, OnClick = () => c.Act("eject_tank"),
            },
        }.With(
            new UiNode(UiKind.NoticeBox) { Key = "notice", Color = noticeColor, Text = noticeText },
            new UiNode(UiKind.LabeledControls).With(
                new UiNode(UiKind.LabeledControl) { Key = "pressure", Label = Tx.pressure.Text }.With(new UiNode(UiKind.RoundGauge)
                {
                    Key = "gauge",
                    Size = 2.5,
                    Value = pressure,
                    MinValue = 0,
                    MaxValue = fragmentPressure * 1.15,
                    AlertAfter = leakPressure,
                    Ranges = new[]
                    {
                        ("good", 0.0, leakPressure),
                        ("average", leakPressure, fragmentPressure),
                        ("bad", fragmentPressure, fragmentPressure * 1.15),
                    },
                    Format = Canister.FormatPressure,
                }),
                new UiNode(UiKind.LabeledControl) { Key = "flow", Label = Tx.flow_rate.Text }.With(
                    new UiNode(UiKind.Knob)
                    {
                        Key = "rate", Size = 2, Value = transferRate, Unit = Tx.liters_sec.Text, MinValue = 0, MaxValue = maxTransfer, Step = 1, StepPixelSize = 8,
                        OnChange = value => c.Act("change_rate", ("target", value)),
                    },
                    new UiNode(UiKind.Button) { Key = "rate-max", Color = "transparent", Icon = "fast-forward", OnClick = () => c.Act("change_rate", ("target", maxTransfer)) },
                    new UiNode(UiKind.Button) { Key = "rate-reset", Color = "transparent", Icon = "undo", OnClick = () => c.Act("change_rate", ("target", 0)) }),
                new UiNode(UiKind.LabeledControl) { Key = "compressor", Label = Tx.compressor.Text }.With(new UiNode(UiKind.Button)
                {
                    Key = "toggle_injection", FontSize = "18px", Icon = "power-off", Disabled = !tankPresent || (leaking && pressure < leakPressure), Selected = active,
                    Text = active ? Tx.on.Text : Tx.off.Text, OnClick = () => c.Act("toggle_injection"),
                }))));
    }

    // tg: TankCompressor.tsx:219
    private static UiNode TankCompressorRecords(TguiContext c)
    {
        UiValue data = c.Data;
        IReadOnlyList<UiValue> records = data.Arr("records");
        string disk = data.Str("disk", null);
        string activeRecordRef = c.UseState("recordRef", records.Count > 0 ? records[0].Str("ref") : null);
        UiValue activeRecord = string.IsNullOrEmpty(activeRecordRef) ? null : records.FirstOrDefault(record => record.Str("ref") == activeRecordRef);
        if (records.Count == 0)
            return new UiNode(UiKind.StackItem) { Grow = 1 }.With(new UiNode(UiKind.NoticeBox) { Key = "no-records", Text = Tx.no_records.Text });

        UiNode tabs = new UiNode(UiKind.Tabs) { Key = "tabs", Vertical = true }.With(records.Select(record =>
        {
            string @ref = record.Str("ref");
            return new UiNode(UiKind.Tab)
            {
                Key = "tab-" + record.Str("name"), Icon = "file", Selected = @ref == activeRecordRef, Text = record.Str("name"),
                OnClick = () => c.SetState("recordRef", @ref),
            };
        }));
        UiNode detail;
        if (activeRecord != null)
        {
            string @ref = activeRecord.Str("ref");
            UiNode gases = new UiNode(UiKind.LabeledList) { Key = "gases" }.With(activeRecord.Obj("gases").Select(gas =>
            {
                double amount = gas.Value.AsNum();
                return new UiNode(UiKind.LabeledItem) { Key = "gas-" + gas.Key, Label = gas.Key, Text = Loc.T(Tx.moles, amount != 0 ? TguiFormat.ToFixed(amount, 2) : "-") };
            }));
            detail = new UiNode(UiKind.StackItem) { Grow = 1 }.With(new UiNode(UiKind.LabeledList) { Key = "record" }.With(
                new UiNode(UiKind.LabeledItem) { Key = "title", Label = Tx.title.Text, Text = activeRecord.Str("name") },
                new UiNode(UiKind.LabeledItem) { Key = "time", Label = Tx.time.Text, Text = activeRecord.Str("timestamp") },
                new UiNode(UiKind.LabeledItem) { Key = "source", Label = Tx.source.Text, Text = activeRecord.Str("source") },
                new UiNode(UiKind.LabeledItem) { Key = "gases-row", Label = Tx.gases.Text }.With(gases),
                new UiNode(UiKind.LabeledItem) { Key = "actions", Label = Tx.actions.Text }.With(
                    new UiNode(UiKind.Button)
                    {
                        Key = "save_record", Icon = "floppy-disk", Text = Tx.save_to_disk.Text, Disabled = string.IsNullOrEmpty(disk),
                        Tooltip = Tx.save_the_record_selected_to_an_inserted.Text, OnClick = () => c.Act("save_record", ("ref", @ref)),
                    },
                    c.ButtonConfirm("delete_record", new UiNode(UiKind.Button)
                    {
                        Icon = "trash", Color = "bad", OnClick = () => c.Act("delete_record", ("ref", @ref)),
                    }))));
        }
        else
            detail = new UiNode(UiKind.StackItem) { Grow = 1 }.With(new UiNode(UiKind.NoticeBox) { Key = "no-selection", Text = Tx.no_record_selected.Text });

        return new UiNode(UiKind.StackItem) { Grow = 1 }.With(new UiNode(UiKind.Stack) { Fill = true }.With(new UiNode(UiKind.StackItem).With(tabs), detail));
    }
}
