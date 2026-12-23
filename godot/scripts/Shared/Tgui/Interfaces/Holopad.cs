using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_Holopad;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/Holopad.jsx (silicons SI4, D326): the holopad's calls,
// the AI request and the holodisk player and recorder. The dialing modal's rotated phone icon is an icon.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class Holopad
{
    // tg: Holopad.jsx:15
    public static UiNode Render(TguiContext c)
    {
        bool calling = c.Data.Truthy("calling");
        return c.Window(440, 245, null,
            calling
                ? new UiNode(UiKind.Modal) { Key = "dialing" }.With(
                    new UiNode(UiKind.Box) { Key = "dialing", Icon = "phone-alt", FontSize = "36px", Text = Tx.dialing.Text },
                    new UiNode(UiKind.Box) { Key = "hangup", TextAlign = "center", FontSize = "24px" }.With(
                        new UiNode(UiKind.Button) { Key = "hang_up", Icon = "times", Text = Tx.hang_up.Text, Color = "bad", OnClick = () => c.Act("hang_up") }))
                : null,
            Content(c));
    }

    // tg: Holopad.jsx:47
    private static UiNode Content(TguiContext c)
    {
        UiValue data = c.Data;
        bool onNetwork = data.Truthy("on_network"), onCooldown = data.Truthy("on_cooldown"), allowed = data.Truthy("allowed");
        bool disk = data.Truthy("disk"), diskRecord = data.Truthy("disk_record");
        bool replayMode = data.Truthy("replay_mode"), loopMode = data.Truthy("loop_mode"), recordMode = data.Truthy("record_mode");
        IReadOnlyList<UiValue> holoCalls = data.Get("holo_calls")?.Items ?? Array.Empty<UiValue>();

        var communicator = new UiNode(UiKind.LabeledList).With(
            new UiNode(UiKind.LabeledItem) { Label = Tx.communicator.Text }.With(
                new UiNode(UiKind.Button)
                {
                    Key = "holocall",
                    Icon = "phone-alt",
                    Text = allowed ? Tx.connect_to_holopad.Text : Tx.call_holopad.Text,
                    Disabled = !onNetwork,
                    OnClick = () => c.Act("holocall", ("headcall", allowed ? 1 : 0)),
                }));
        foreach (UiValue call in holoCalls)
        {
            bool connected = call.Truthy("connected");
            string callRef = call.Str("ref");
            string caller = call.Str("caller");
            communicator.With(new UiNode(UiKind.LabeledItem) { Key = callRef, Label = connected ? Tx.current_call.Text : Tx.incoming_call.Text }.With(
                new UiNode(UiKind.Button)
                {
                    Key = "call",
                    Icon = connected ? "phone-slash" : "phone-alt",
                    Text = connected ? Loc.T(Tx.disconnect_call_from, caller) : Loc.T(Tx.answer_call_from, caller),
                    Color = connected ? "bad" : "good",
                    Disabled = !onNetwork,
                    OnClick = () => c.Act(connected ? "disconnectcall" : "connectcall", ("holopad", callRef)),
                }));
        }
        if (holoCalls.Any(call => !call.Truthy("connected")))
            communicator.With(new UiNode(UiKind.LabeledItem) { Key = "reject" }.With(
                new UiNode(UiKind.Button) { Key = "rejectall", Icon = "phone-slash", Text = Tx.reject_incoming_call_s.Text, Color = "bad", OnClick = () => c.Act("rejectall") }));

        return new UiNode(UiKind.Fragment).With(
            new UiNode(UiKind.Section)
            {
                Key = "holopad",
                Title = Tx.holopad.Text,
                Buttons = new UiNode(UiKind.Button)
                {
                    Key = "AIrequest",
                    Icon = "bell",
                    Text = onCooldown ? Tx.ais_presence_requested.Text : Tx.request_ais_presence.Text,
                    Disabled = !onNetwork || onCooldown,
                    OnClick = () => c.Act("AIrequest"),
                },
            }.With(communicator),
            new UiNode(UiKind.Section)
            {
                Key = "holodisk",
                Title = Tx.holodisk.Text,
                Buttons = new UiNode(UiKind.Button) { Key = "eject", Icon = "eject", Text = Tx.eject.Text, Disabled = !disk || replayMode || recordMode, OnClick = () => c.Act("disk_eject") },
            }.With(!disk
                ? new UiNode(UiKind.NoticeBox) { Text = Tx.no_holodisk.Text }
                : new UiNode(UiKind.LabeledList).With(
                    new UiNode(UiKind.LabeledItem) { Label = Tx.disk_player.Text }.With(
                        new UiNode(UiKind.Button) { Key = "replay", Icon = replayMode ? "pause" : "play", Text = replayMode ? Tx.stop.Text : Tx.replay.Text, Selected = replayMode, Disabled = recordMode || !diskRecord, OnClick = () => c.Act("replay_mode") },
                        new UiNode(UiKind.Button) { Key = "loop", Icon = "sync", Text = loopMode ? Tx.looping.Text : Tx.loop.Text, Selected = loopMode, Disabled = recordMode || !diskRecord, OnClick = () => c.Act("loop_mode") },
                        new UiNode(UiKind.Button) { Key = "offset", Icon = "exchange-alt", Text = Tx.change_offset.Text, Disabled = !replayMode, OnClick = () => c.Act("offset") }),
                    new UiNode(UiKind.LabeledItem) { Label = Tx.recorder.Text }.With(
                        new UiNode(UiKind.Button) { Key = "record", Icon = recordMode ? "pause" : "video", Text = recordMode ? Tx.end_recording.Text : Tx.record.Text, Selected = recordMode, Disabled = (diskRecord && !recordMode) || replayMode, OnClick = () => c.Act("record_mode") },
                        new UiNode(UiKind.Button) { Key = "clear", Icon = "trash", Text = Tx.clear_recording.Text, Color = "bad", Disabled = !diskRecord || replayMode || recordMode, OnClick = () => c.Act("record_clear") }))));
    }
}
