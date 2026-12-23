using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_RemoteRobotControl;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/RemoteRobotControl.jsx (silicons SI4, D326): the AI's
// remote control of the station's bots.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class RemoteRobotControl
{
    // tg: RemoteRobotControl.jsx:12
    public static UiNode Render(TguiContext c) => c.Window(500, 500, Tx.remote_robot_control.Text, Content(c));

    // tg: RemoteRobotControl.jsx:22
    public static UiNode Content(TguiContext c)
    {
        IReadOnlyList<UiValue> robots = c.Data.Get("robots")?.Items ?? Array.Empty<UiValue>();
        if (robots.Count == 0)
            return new UiNode(UiKind.Section).With(new UiNode(UiKind.NoticeBox) { TextAlign = "center", Text = Tx.no_robots_detected.Text });
        return new UiNode(UiKind.Fragment).With(robots.Select(robot =>
        {
            string robotRef = robot.Str("ref");
            string mode = TguiFormat.DecodeHtmlEntities(robot.Str("mode"));
            return new UiNode(UiKind.Section)
            {
                Key = robotRef,
                Title = robot.Str("name") + " (" + robot.Str("model") + ")",
                Buttons = new UiNode(UiKind.Fragment).With(
                    new UiNode(UiKind.Button) { Key = "interface", Icon = "tools", Text = Tx.@interface.Text, OnClick = () => c.Act("interface", ("ref", robotRef)) },
                    new UiNode(UiKind.Button) { Key = "call", Icon = "phone-alt", Text = Tx.call.Text, OnClick = () => c.Act("callbot", ("ref", robotRef)) }),
            }.With(new UiNode(UiKind.LabeledList).With(
                new UiNode(UiKind.LabeledItem) { Label = Tx.status.Text }.With(
                    new UiNode(UiKind.Box) { Key = "mode", Color = mode == "Inactive" ? "bad" : mode == "Idle" ? "average" : "good", Text = mode },
                    robot.Truthy("hacked") ? new UiNode(UiKind.Box) { Key = "hacked", Color = "bad", Text = Tx.hacked.Text } : null),
                new UiNode(UiKind.LabeledItem) { Label = Tx.location.Text, Text = robot.Str("location") }));
        }));
    }
}
