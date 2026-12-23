using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AiAirlock;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AiAirlock.jsx (silicons SI2, D326: a silicon's airlock
// control window). Engine-free (compiled into the tests too). LabeledList.Divider is the kit's Divider.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AiAirlock
{
    // tg: AiAirlock.jsx:6  dangerMap
    private static (string Color, string Text) Danger(double level) => level switch
    {
        2 => ("good", Tx.offline.Text),
        1 => ("average", Tx.caution.Text),
        _ => ("bad", Tx.optimal.Text),
    };

    private static UiNode Toggle(TguiContext c, string key, bool on, bool disabled, string action) => new UiNode(UiKind.Button)
    {
        Key = key,
        Icon = on ? "power-off" : "times",
        Text = on ? Tx.enabled.Text : Tx.disabled.Text,
        Selected = on,
        Disabled = disabled,
        OnClick = () => c.Act(action),
    };

    private static UiNode Item(string key, string label, string color, UiNode buttons, string text) =>
        new UiNode(UiKind.LabeledItem) { Key = key, Label = label, Color = color, Buttons = buttons, Text = text };

    // tg: AiAirlock.jsx:21
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        UiValue power = data.Get("power");
        UiValue wires = data.Get("wires");
        var statusMain = Danger(power.Num("main"));
        var statusBackup = Danger(power.Num("backup"));
        double shock = data.Num("shock");
        var statusElectrify = Danger(shock);
        const string cut = "[Wires have been cut!]";

        string Timed(bool online, bool wiresCut, double timeLeft) =>
            (online ? Tx.online.Text : Tx.offline.Text) + " " + (wiresCut ? cut : timeLeft > 0 ? "[" + timeLeft + "s]" : "");

        string mainText = Timed(power.Truthy("main"), !wires.Truthy("main_1") || !wires.Truthy("main_2"), power.Num("main_timeleft"));
        string backupText = Timed(power.Truthy("backup"), !wires.Truthy("backup_1") || !wires.Truthy("backup_2"), power.Num("backup_timeleft"));
        double shockLeft = data.Num("shock_timeleft");
        string shockText = (shock == 2 ? Tx.safe.Text : Tx.electrified.Text) + " "
            + (!wires.Truthy("shock") ? cut : shockLeft > 0 ? "[" + shockLeft + "s]" : shockLeft == -1 ? "[Permanent]" : "");

        var powerSection = new UiNode(UiKind.Section) { Key = "power", Title = Tx.power_status.Text }.With(new UiNode(UiKind.LabeledList).With(
            Item("main", Tx.main.Text, statusMain.Color, new UiNode(UiKind.Button)
            {
                Key = "disrupt-main",
                Icon = "lightbulb-o",
                Disabled = !power.Truthy("main"),
                Text = Tx.disrupt.Text,
                OnClick = () => c.Act("disrupt-main"),
            }, mainText),
            Item("backup", Tx.backup.Text, statusBackup.Color, new UiNode(UiKind.Button)
            {
                Key = "disrupt-backup",
                Icon = "lightbulb-o",
                Disabled = !power.Truthy("backup"),
                Text = Tx.disrupt.Text,
                OnClick = () => c.Act("disrupt-backup"),
            }, backupText),
            Item("electrify", Tx.electrify.Text, statusElectrify.Color, new UiNode(UiKind.Fragment).With(
                new UiNode(UiKind.Button) { Key = "restore", Icon = "wrench", Disabled = !(wires.Truthy("shock") && shock == 0), Text = Tx.restore.Text, OnClick = () => c.Act("shock-restore") },
                new UiNode(UiKind.Button) { Key = "temp", Icon = "bolt", Disabled = !wires.Truthy("shock"), Text = Tx.temporary.Text, OnClick = () => c.Act("shock-temp") },
                new UiNode(UiKind.Button) { Key = "perm", Icon = "bolt", Disabled = !wires.Truthy("shock"), Text = Tx.permanent.Text, OnClick = () => c.Act("shock-perm") }),
                shockText)));

        bool locked = data.Truthy("locked");
        bool welded = data.Truthy("welded");
        bool opened = data.Truthy("opened");
        string doorText = locked || welded
            ? Loc.T(Tx.door_is, locked ? "bolted" : "", locked && welded ? Tx.and.Text : "", welded ? "welded" : "")
            : null;

        var accessSection = new UiNode(UiKind.Section) { Key = "access", Title = Tx.access_and_door_control.Text }.With(new UiNode(UiKind.LabeledList).With(
            Item("idscan", Tx.id_scan.Text, "bad", Toggle(c, "idscan", data.Truthy("id_scanner"), !wires.Truthy("id_scanner"), "idscan-toggle"),
                !wires.Truthy("id_scanner") ? cut : null),
            Item("emergency", Tx.emergency_access.Text, null, Toggle(c, "emergency", data.Truthy("emergency"), false, "emergency-toggle"), null),
            new UiNode(UiKind.Divider) { Key = "div1" },
            Item("bolts", Tx.door_bolts.Text, "bad", new UiNode(UiKind.Button)
            {
                Key = "bolts",
                Icon = locked ? "lock" : "unlock",
                Text = locked ? Tx.lowered.Text : Tx.raised.Text,
                Selected = locked,
                Disabled = !wires.Truthy("bolts"),
                OnClick = () => c.Act("bolt-toggle"),
            }, !wires.Truthy("bolts") ? cut : null),
            Item("feedback", Tx.door_feedback.Text, "bad", Toggle(c, "feedback", data.Truthy("feedback"), !wires.Truthy("feedback"), "light-toggle"),
                !wires.Truthy("feedback") ? cut : null),
            Item("safe", Tx.door_force_sensors.Text, "bad", Toggle(c, "safe", data.Truthy("safe"), !wires.Truthy("safe"), "safe-toggle"),
                !wires.Truthy("safe") ? cut : null),
            Item("speed", Tx.door_timing_safety.Text, "bad", Toggle(c, "speed", data.Truthy("speed"), !wires.Truthy("timing"), "speed-toggle"),
                !wires.Truthy("timing") ? cut : null),
            new UiNode(UiKind.Divider) { Key = "div2" },
            Item("door", Tx.door_control.Text, "bad", new UiNode(UiKind.Button)
            {
                Key = "openclose",
                Icon = opened ? "sign-out-alt" : "sign-in-alt",
                Text = opened ? Tx.open.Text : Tx.closed.Text,
                Selected = opened,
                Disabled = locked || welded,
                OnClick = () => c.Act("open-close"),
            }, doorText)));

        // <Window width={500} height={390}>
        return c.Window(500, 390, null, powerSection, accessSection);
    }
}
