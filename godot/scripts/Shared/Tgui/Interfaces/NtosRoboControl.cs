using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_NtosRoboControl;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/NtosRoboControl.jsx (gaps S4b, D327): BotKeeper, the bots
// in range with their patrol, summon and pAI buttons, the MULEs' delivery controls, and the drones' access toggle and pings.
// useSharedState is the window's own state; a robot section's coloured border is left out (the kit's Section has no border style).
// Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class NtosRoboControl
{
    private static readonly (string, double, double)[] PowerRanges =
    {
        ("good", 60, double.PositiveInfinity),
        ("average", 20, 60),
        ("bad", double.NegativeInfinity, 20),
    };

    // tg: NtosRoboControl.jsx:18
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        int tabMain = c.UseState("tab_main", 1);
        bool droneaccess = data.Truthy("droneaccess");
        string idOwner = data.Get("id_owner") is { IsNull: false } owner ? owner.Text ?? "" : "";

        var content = new UiNode(UiKind.Box) { Scrollable = true, Fill = true }.With(
            new UiNode(UiKind.Section) { Key = "console", Title = Tx.robot_control_console.Text }.With(new UiNode(UiKind.LabeledList).With(
                new UiNode(UiKind.LabeledItem) { Key = "id", Label = Tx.id_card.Text, Text = idOwner },
                new UiNode(UiKind.LabeledItem) { Key = "count", Label = Tx.bots_in_range.Text, Text = TguiFormat.JsNumber(data.Num("botcount")) })),
            new UiNode(UiKind.StackItem) { Key = "tabs" }.With(new UiNode(UiKind.Tabs).With(
                new UiNode(UiKind.Tab) { Key = "tab:bots", Icon = "robot", Text = Tx.bots.Text, Selected = tabMain == 1, OnClick = () => c.SetState("tab_main", 1) },
                new UiNode(UiKind.Tab) { Key = "tab:drones", Icon = "hammer", Text = Tx.drones.Text, Selected = tabMain == 2, OnClick = () => c.SetState("tab_main", 2) })));
        if (tabMain == 1)
        {
            var bots = new UiNode(UiKind.StackItem) { Key = "bots" }.With(new UiNode(UiKind.Section).With(new UiNode(UiKind.LabeledList).With(
                new UiNode(UiKind.LabeledItem) { Key = "inrange", Label = Tx.bots_in_range_2.Text, Text = TguiFormat.JsNumber(data.Num("botcount")) })));
            foreach (UiValue robot in data.Arr("bots"))
                bots.With(RobotInfo(c, robot));
            content.With(bots);
        }
        if (tabMain == 2)
        {
            var pings = new UiNode(UiKind.Section).With(
                new UiNode(UiKind.Button)
                {
                    Key = "droneaccess",
                    Icon = "address-card",
                    Tooltip = Tx.grant_remove_drone_access_to_interact_wi.Text,
                    Color = droneaccess ? "good" : "bad",
                    Text = droneaccess ? Tx.grant_drone_access.Text : Tx.revoke_drone_access.Text,
                    OnClick = () => c.Act("changedroneaccess"),
                },
                new UiNode(UiKind.Box) { Key = "pings", Text = Tx.drone_pings.Text });
            foreach (UiValue pingType in data.Arr("dronepingtypes"))
            {
                string type = pingType.Text;
                pings.With(new UiNode(UiKind.Button) { Key = "ping:" + type, Icon = "bullhorn", Tooltip = Tx.issue_a_drone_ping.Text, Text = type, OnClick = () => c.Act("ping_drones", ("ping_type", type)) });
            }
            var drones = new UiNode(UiKind.StackItem) { Key = "drones", Grow = 1 }.With(pings);
            foreach (UiValue drone in data.Arr("drones"))
                drones.With(DroneInfo(drone));
            content.With(drones);
        }
        return NtosWindow.Render(c, 550, 550, null, content);
    }

    // tg: NtosRoboControl.jsx:100
    private static UiNode RobotInfo(TguiContext c, UiValue robot)
    {
        string botRef = robot.Str("bot_ref");
        // Get a mule object
        UiValue mule = robot.Truthy("mule_check") ? c.Data.Arr("mules").FirstOrDefault(m => m.Str("mule_ref") == botRef) : null;
        string muleRef = mule?.Str("mule_ref");
        UiNode Act(string key, string text, string action, string reference) =>
            new UiNode(UiKind.Button) { Key = key, Fluid = true, Text = text, OnClick = () => c.Act(action, ("robot", reference)) };
        UiNode Check(string key, string text, string field, string action) =>
            new UiNode(UiKind.Button) { Key = key, Fluid = true, Text = text, Checkbox = mule.Truthy(field), OnClick = () => c.Act(action, ("robot", muleRef)) };

        var info = new UiNode(UiKind.LabeledList).With(
            new UiNode(UiKind.LabeledItem) { Key = "model", Label = Tx.model.Text, Text = robot.Str("model") },
            new UiNode(UiKind.LabeledItem) { Key = "location", Label = Tx.location.Text, Text = robot.Str("locat") },
            new UiNode(UiKind.LabeledItem) { Key = "mode", Label = Tx.status.Text, Text = robot.Str("mode") });
        var controls = new UiNode(UiKind.StackItem) { Key = "controls", Width = "150px" };
        if (mule != null)
        {
            string load = mule.Str("load");
            string dest = mule.Str("dest");
            info.With(
                new UiNode(UiKind.LabeledItem) { Key = "botid", Label = Tx.bot_id.Text, Text = mule.Str("id") },
                new UiNode(UiKind.LabeledItem) { Key = "load", Label = Tx.loaded_cargo.Text, Text = string.IsNullOrEmpty(load) ? Tx.n_a.Text : load },
                new UiNode(UiKind.LabeledItem) { Key = "home", Label = Tx.home.Text, Text = mule.Str("home") },
                new UiNode(UiKind.LabeledItem) { Key = "dest", Label = Tx.destination.Text, Text = string.IsNullOrEmpty(dest) ? Tx.n_a.Text : dest },
                new UiNode(UiKind.LabeledItem) { Key = "power", Label = Tx.power.Text }.With(new UiNode(UiKind.ProgressBar)
                {
                    Value = mule.Num("power"),
                    MinValue = 0,
                    MaxValue = 100,
                    Ranges = PowerRanges,
                }));
            controls.With(
                Act("destination", Tx.set_destination.Text, "destination", muleRef),
                Act("setid", Tx.set_id.Text, "setid", muleRef),
                Act("sethome", Tx.set_home.Text, "sethome", muleRef),
                Act("unload", Tx.unload_cargo.Text, "unload", muleRef),
                Check("autoret", Tx.auto_return.Text, "autoReturn", "autoret"),
                Check("autopick", Tx.auto_pickup.Text, "autoPickup", "autopick"),
                Check("report", Tx.delivery_report.Text, "reportDelivery", "report"));
        }
        else
        {
            controls.With(
                Act("patroloff", Tx.stop_patrol.Text, "patroloff", botRef),
                Act("patrolon", Tx.start_patrol.Text, "patrolon", botRef),
                Act("summon", Tx.summon.Text, "summon", botRef),
                Act("ejectpai", Tx.eject_pai.Text, "ejectpai", botRef));
        }

        return new UiNode(UiKind.Section)
        {
            Key = "bot:" + botRef,
            Title = robot.Str("name"),
            Buttons = mule == null ? null : new UiNode(UiKind.Stack).With(
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Button) { Key = "go", Icon = "play", Tooltip = Tx.go_to_destination.Text, OnClick = () => c.Act("go", ("robot", muleRef)) }),
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Button) { Key = "stop", Icon = "pause", Tooltip = Tx.stop_moving.Text, OnClick = () => c.Act("stop", ("robot", muleRef)) }),
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Button) { Key = "gohome", Icon = "home", Tooltip = Tx.travel_home.Text, OnClick = () => c.Act("home", ("robot", muleRef)) })),
        }.With(new UiNode(UiKind.Stack).With(
            new UiNode(UiKind.StackItem) { Key = "info", Grow = 1 }.With(info),
            controls));
    }

    // tg: NtosRoboControl.jsx:300
    private static UiNode DroneInfo(UiValue drone)
    {
        bool down = drone.Truthy("status");
        return new UiNode(UiKind.Section) { Key = "drone:" + drone.Str("drone_ref"), Title = drone.Str("name") }.With(new UiNode(UiKind.Stack).With(
            new UiNode(UiKind.StackItem) { Grow = 1 }.With(new UiNode(UiKind.LabeledList).With(
                new UiNode(UiKind.LabeledItem) { Key = "status", Label = Tx.status.Text }.With(new UiNode(UiKind.Box)
                {
                    Color = down ? "bad" : "good",
                    Text = down ? Tx.not_responding.Text : Tx.nominal.Text,
                })))));
    }
}
