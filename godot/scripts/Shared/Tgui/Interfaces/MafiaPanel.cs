using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_MafiaPanel;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/MafiaPanel.tsx (gaps S4d, D327): Mafia's panel: the
// lobby with its signup and early start vote, the role with the phase's time left and the role's pictures (tg's mafia spritesheet,
// icons/obj/mafia.dmi), the chat log and its box, the judgement votes, the players with the actions the player can take on them,
// the role list with its help, the notes, and the admin controls. MafiaPanelData is shared with NtosMafiaPanel. Flex is a Stack;
// the role pictures are drawn at twice their size, side by side (the kit has no transforms). Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class MafiaPanel
{
    // tg: MafiaPanel.tsx:155
    public static UiNode Render(TguiContext c)
    {
        UiValue roleinfo = c.Data.Get("roleinfo");
        c.WindowTheme = roleinfo is { IsNull: false } ? roleinfo.Str("role_theme", null) : null;
        return c.Window(900, 600, Tx.mafia.Text, Data(c));
    }

    // tg: MafiaPanel.tsx:82  MafiaPanelData
    public static UiNode Data(TguiContext c)
    {
        UiValue data = c.Data;
        string phase = data.Str("phase");
        bool hasRole = data.Get("roleinfo") is { IsNull: false };
        bool admin = data.Truthy("admin_controls");
        string tab = c.UseState("mafia_tab", Tx.role_list.Text);

        if (phase == "No Game")
        {
            var lobby = new UiNode(UiKind.Stack) { Key = "lobby-stack", Fill = true, Vertical = true }.With(Lobby(c));
            if (admin)
                lobby.With(Admin(c));
            return lobby;
        }

        var right = new UiNode(UiKind.Stack) { Key = "right", Fill = true, Vertical = true };
        if (hasRole)
        {
            right.With(new UiNode(UiKind.StackItem) { Key = "role" }.With(Role(c)));
            if (phase == "Judgment" && !data.Truthy("player_voted_up"))
                right.With(new UiNode(UiKind.StackItem) { Key = "judgement" }.With(Judgement(c)));
        }
        right.With(new UiNode(UiKind.StackItem) { Key = "admin" }.With(admin ? Admin(c) : null));
        UiNode Tab(string name, string icon, string tooltip) => new UiNode(UiKind.Tab)
        {
            Key = "tab:" + name,
            TextAlign = "center",
            Selected = tab == name,
            OnClick = () => c.SetState("mafia_tab", name),
        }.With(
            new UiNode(UiKind.Box) { Text = name },
            new UiNode(UiKind.Button) { Key = "tab-help:" + name, Color = "transparent", Icon = icon, Tooltip = tooltip });
        right.With(new UiNode(UiKind.StackItem) { Key = "lower" }.With(new UiNode(UiKind.Stack) { Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "players", Grow = 1 }.With(Players(c)),
            new UiNode(UiKind.StackItem) { Key = "tabs", Grow = 1 }.With(
                new UiNode(UiKind.Tabs) { Key = "mafia-tabs", Fluid = true }.With(
                    Tab(Tx.role_list.Text, "address-book", Tx.this_is_the_list_of_roles_in.Text),
                    Tab(Tx.notes.Text, "pencil", Tx.this_is_your_notes_anything_you_want.Text)),
                tab == Tx.role_list.Text ? ListOfRoles(c) : tab == Tx.notes.Text ? Notes(c) : null))));

        var stack = new UiNode(UiKind.Stack) { Key = "game", Fill = true };
        if (hasRole)
            stack.With(new UiNode(UiKind.StackItem) { Key = "chat", Grow = 1 }.With(Chat(c)));
        return stack.With(new UiNode(UiKind.StackItem) { Key = "board", Grow = 1 }.With(right));
    }

    // tg: MafiaPanel.tsx:168
    private static UiNode Chat(TguiContext c)
    {
        UiValue messages = c.Data.Get("messages");
        string message = c.UseState("message_to_send", "");
        var stack = new UiNode(UiKind.Stack) { Key = "chat-stack", Vertical = true, Fill = true };
        if (messages is { IsNull: false })
        {
            var log = new UiNode(UiKind.Section) { Key = "logs", Fill = true, Scrollable = true, Title = Tx.chat_logs.Text };
            int index = 0;
            foreach (UiValue entry in c.Data.Arr("messages"))
                log.With(new UiNode(UiKind.Box) { Key = "msg:" + index++, Wrap = true, Text = TguiFormat.DecodeHtmlEntities(entry.Str("msg")) });
            stack.With(
                log,
                new UiNode(UiKind.TextArea)
                {
                    Key = "chat-box",
                    Fluid = true,
                    Height = "10%",
                    MaxLength = 300,
                    Candystripe = true,
                    Tooltip = Tx.type_to_chat.Text,
                    TextValue = message,
                    OnInput = v => c.SetState("message_to_send", v),
                },
                new UiNode(UiKind.Button)
                {
                    Key = "send-chat",
                    Color = "bad",
                    Fluid = true,
                    TextAlign = "center",
                    Tooltip = Tx.sends_your_message_to_chat.Text,
                    Text = Tx.send_to_chat.Text,
                    OnClick = () =>
                    {
                        c.SetState("message_to_send", "");
                        c.Act("send_message_to_chat", ("message", message));
                    },
                });
        }
        return stack;
    }

    // tg: MafiaPanel.tsx:211
    private static UiNode Lobby(TguiContext c)
    {
        UiValue data = c.Data;
        IReadOnlyList<UiValue> lobbydata = data.Arr("lobbydata");
        int ready = lobbydata.Count(player => player.Str("status") == "Ready");
        bool observer = data.Truthy("is_observer");
        var section = new UiNode(UiKind.Section)
        {
            Key = "lobby",
            Fill = true,
            Scrollable = true,
            Title = Tx.lobby.Text,
            Buttons = new UiNode(UiKind.Fragment).With(
                new UiNode(UiKind.Button)
                {
                    Key = "signup",
                    Icon = "clipboard-check",
                    Tooltip = Tx.signs_you_up_for_the_next_game.Text,
                    Text = Tx.sign_up.Text,
                    OnClick = () => c.Act("mf_signup"),
                },
                new UiNode(UiKind.Button)
                {
                    Key = "vote-start",
                    Icon = "arrow-right",
                    Tooltip = Tx.submit_a_vote_to_start_the_game.Text,
                    Text = Tx.start_now.Text,
                    OnClick = () => c.Act("vote_to_start"),
                }),
        }.With(new UiNode(UiKind.NoticeBox) { Key = "count", Color = "info", TextAlign = "center", Text = Loc.T(Tx.the_lobby_currently_has_12_valid_players, ready) });
        if (observer)
            section.With(new UiNode(UiKind.NoticeBox)
            {
                Key = "observer",
                Color = "green",
                TextAlign = "center",
                Text = Tx.players_who_sign_up_for_mafia_while.Text,
            });
        int index = 0;
        foreach (UiValue lobbyist in lobbydata)
        {
            string status = lobbyist.Str("status");
            section.With(new UiNode(UiKind.Stack) { Key = "lobbyist:" + index++, Candystripe = true, Align = "baseline" }.With(
                new UiNode(UiKind.StackItem) { Key = "name", Grow = 1, Text = !observer ? Tx.unknown_player.Text : lobbyist.Str("name") },
                new UiNode(UiKind.StackItem) { Key = "label", Text = Tx.status.Text },
                new UiNode(UiKind.StackItem) { Key = "status", Color = status == "Ready" ? "green" : "red", Text = status }));
        }
        return section;
    }

    // tg: MafiaPanel.tsx:280
    private static UiNode Role(TguiContext c)
    {
        UiValue data = c.Data;
        UiValue roleinfo = data.Get("roleinfo");
        string title = data.Str("phase") + data.Str("turn");
        var info = new UiNode(UiKind.StackItem) { Key = "info", Grow = 1 }.With(new UiNode(UiKind.Box) { Key = "you-are", FontSize = "16px", Text = Loc.T(Tx.you_are_the, roleinfo.Str("role")) });
        if (roleinfo.Truthy("role_dead"))
            info.With(new UiNode(UiKind.Box) { Key = "dead", Bold = true, Wrap = true, Text = Tx.you_are_currently_dead_you_may_speak.Text });
        else
            info.With(new UiNode(UiKind.Box) { Key = "desc", Wrap = true, Text = roleinfo.Str("desc") });
        return new UiNode(UiKind.Section)
        {
            Key = "role",
            Fill = true,
            Title = title,
            Buttons = new UiNode(UiKind.Box) { Key = "timeleft", FontSize = "14px", Bold = true, Text = TguiFormat.FormatTime(data.Num("timeleft")) },
        }.With(new UiNode(UiKind.Stack) { Key = "role-stack" }.With(
            info,
            new UiNode(UiKind.StackItem) { Key = "icons" }.With(
                new UiNode(UiKind.Box) { Key = "revealed-icon", DmIcon = "icons/obj/mafia.dmi", DmIconState = roleinfo.Str("revealed_icon"), Width = "64px", Height = "64px" },
                new UiNode(UiKind.Box) { Key = "hud-icon", DmIcon = "icons/obj/mafia.dmi", DmIconState = roleinfo.Str("hud_icon"), Width = "64px", Height = "64px" })));
    }

    // tg: MafiaPanel.tsx:330
    private static UiNode ListOfRoles(TguiContext c)
    {
        var column = new UiNode(UiKind.Stack) { Key = "roles", Vertical = true };
        int index = 0;
        foreach (UiValue role in c.Data.Arr("all_roles"))
        {
            string name = role.Text ?? "";
            column.With(new UiNode(UiKind.StackItem) { Key = "role:" + index++, Candystripe = true }.With(new UiNode(UiKind.Stack) { Align = "center", Justify = "space-between" }.With(
                new UiNode(UiKind.StackItem) { Key = "name", Text = name },
                new UiNode(UiKind.StackItem) { Key = "help-item", TextAlign = "right" }.With(new UiNode(UiKind.Button)
                {
                    Key = "help",
                    Color = "transparent",
                    Icon = "question",
                    OnClick = () => c.Act("mf_lookup", ("role_name", name.Length >= 3 ? name[..^3] : "")),
                }))));
        }
        return new UiNode(UiKind.Section) { Key = "role-list", Fill = true }.With(column);
    }

    // tg: MafiaPanel.tsx:362
    private static UiNode Notes(TguiContext c)
    {
        string note = c.UseState("note_message", c.Data.Str("user_notes"));
        return new UiNode(UiKind.Section) { Key = "notes", Fill = true }.With(
            new UiNode(UiKind.TextArea)
            {
                Key = "notes-box",
                Height = "80%",
                MaxLength = 600,
                Candystripe = true,
                Tooltip = Tx.insert_notes.Text,
                TextValue = note,
                OnInput = v => c.SetState("note_message", v),
            },
            new UiNode(UiKind.Button)
            {
                Key = "save",
                Color = "good",
                Fluid = true,
                TextAlign = "center",
                Tooltip = Tx.saves_whatever_is_written_as_your_notepa.Text,
                Text = Tx.save.Text,
                OnClick = () => c.Act("change_notes", ("new_notes", note)),
            },
            c.ButtonConfirm("send-notes", new UiNode(UiKind.Button)
            {
                Color = "bad",
                Fluid = true,
                TextAlign = "center",
                Text = Tx.send_to_chat.Text,
                OnClick = () => c.Act("send_notes_to_chat"),
            }));
    }

    // tg: MafiaPanel.tsx:399
    private static UiNode Judgement(TguiContext c)
    {
        return new UiNode(UiKind.Section) { Key = "judgement", Title = Tx.judgement.Text }.With(
            new UiNode(UiKind.Stack) { Key = "votes" }.With(
                new UiNode(UiKind.Button) { Key = "innocent", Icon = "smile-beam", Color = "good", Text = Tx.innocent.Text, OnClick = () => c.Act("vote_innocent") },
                new UiNode(UiKind.Box) { Key = "prompt", Text = Tx.it_is_now_time_to_vote_vote.Text },
                new UiNode(UiKind.Button) { Key = "guilty", Icon = "angry", Color = "bad", Text = Tx.guilty.Text, OnClick = () => c.Act("vote_guilty") }),
            new UiNode(UiKind.Stack) { Key = "abstain-row", Justify = "center" }.With(
                new UiNode(UiKind.Button) { Key = "abstain", Icon = "meh", Color = "white", Text = Tx.abstain.Text, OnClick = () => c.Act("vote_abstain") }));
    }

    // tg: MafiaPanel.tsx:425
    private static UiNode Players(TguiContext c)
    {
        string votedUp = c.Data.Str("person_voted_up_ref");
        var column = new UiNode(UiKind.Stack) { Key = "players-list", Vertical = true, Fill = true, Justify = "space-around" };
        foreach (UiValue player in c.Data.Arr("players"))
        {
            string reference = player.Str("ref");
            bool alive = player.Truthy("alive");
            string suffix = player.Truthy("is_you") ? Tx.you.Text : player.Truthy("role_revealed") ? " - " + player.Str("role_revealed") : "";
            var actions = new UiNode(UiKind.StackItem) { Key = "actions", MinWidth = "42px", TextAlign = "center" };
            foreach (UiValue action in player.Arr("possible_actions"))
            {
                string actionRef = action.Str("ref");
                actions.With(new UiNode(UiKind.Button)
                {
                    Key = "action:" + action.Str("name"),
                    Text = action.Str("name"),
                    OnClick = () => c.Act("perform_action", ("action_ref", actionRef), ("target", reference)),
                });
            }
            column.With(new UiNode(UiKind.StackItem) { Key = "player:" + reference, Candystripe = true }.With(new UiNode(UiKind.Stack) { Align = "center" }.With(
                new UiNode(UiKind.StackItem)
                {
                    Key = "name",
                    Grow = 1,
                    Color = alive ? null : "red",
                    Background = reference == votedUp ? "yellow" : null,
                    Text = player.Str("name") + suffix,
                },
                new UiNode(UiKind.StackItem) { Key = "votes" }, // tg shows player.votes, which the server never sends
                actions)));
        }
        return new UiNode(UiKind.Section) { Key = "players", Fill = true, Scrollable = true, Title = Tx.players.Text }.With(column);
    }

    // tg: MafiaPanel.tsx:468
    private static UiNode Admin(TguiContext c)
    {
        UiNode Button(string key, string icon, string text, string action) => new UiNode(UiKind.Button) { Key = key, Icon = icon, Text = text, OnClick = () => c.Act(action) };
        return new UiNode(UiKind.Collapsible) { Key = "admin-controls", Title = Tx.admin_controls.Text, Color = "red" }.With(new UiNode(UiKind.Section) { Key = "admin" }.With(
            new UiNode(UiKind.Collapsible) { Key = "warning", Title = Tx.a_kind_coder_warning.Text, Color = "transparent" }.With(new UiNode(UiKind.Box)
            {
                Wrap = true,
                Text = Tx.almost_all_of_these_are_all_built.Text,
            }),
            new UiNode(UiKind.Stack) { Key = "row1" }.With(
                Button("next_phase", "arrow-right", Tx.next_phase.Text, "next_phase"),
                Button("players_home", "home", Tx.send_all_players_home.Text, "players_home"),
                Button("new_game", "sync-alt", Tx.new_game.Text, "new_game"),
                Button("nuke", "skull", Tx.nuke.Text, "nuke")),
            new UiNode(UiKind.Stack) { Key = "row2" }.With(
                Button("debug_setup", "paint-brush", Tx.create_custom_setup.Text, "debug_setup"),
                Button("cancel_setup", "paint-roller", Tx.reset_custom_setup.Text, "cancel_setup"),
                Button("start_now", "magic", Tx.start_now_2.Text, "start_now"))));
    }
}
