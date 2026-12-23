using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_PlayerPanel;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// The port's own window (DV912) for tg's individual player panel (code/modules/admin/verbs/admingame.dm:4, show_player_panel): the
// same lines and links as tg's page, each link sends its name (and a mute, transformation or related-accounts kind) and the server
// builds the href for tg's holder Topic from the panel's mob.

public static class PlayerPanel
{
    private static readonly (string Text, int Type)[] Mutes =
    {
        (Tx.ic.Text, 1), (Tx.ooc.Text, 2), (Tx.pray.Text, 4), (Tx.adminhelp.Text, 8), (Tx.webreq.Text, 32), (Tx.deadchat.Text, 16),
    };

    public static UiNode Render(TguiContext c)
    {
        UiValue d = c.Data;
        if (d.Truthy("gone"))
            return c.Window(550, 540, Tx.player_panel.Text, new UiNode(UiKind.Box) { Key = "gone", Text = Tx.you_seem_to_be_selecting_a_mob.Text });

        var lines = new List<UiNode>();
        bool client = d.Truthy("has_client");
        bool newplayer = d.Truthy("newplayer");

        UiNode Text(string key, string text, bool bold = false, string color = null) =>
            new UiNode(UiKind.Box) { Key = key, Text = text, Bold = bold, Color = color };

        UiNode Link(string id, string text, string action, string color = null, params (string Key, object Value)[] extra) =>
            new UiNode(UiKind.Button) { Key = id, Text = text, Color = color, OnClick = () => c.Act(action, extra) };

        void Row(string key, params UiNode[] parts)
        {
            var items = new List<UiNode>();
            for (int i = 0; i < parts.Length; i++)
                items.Add(new UiNode(UiKind.StackItem) { Key = key + "-" + i }.With(parts[i]));
            lines.Add(new UiNode(UiKind.Stack) { Key = key, Align = "center", Wrap = true }.With(items));
        }

        // header: the name, the client, the rank and playtime links, Heal, Find Updated Panel
        var header = new List<UiNode> { Text("hdr-a", Tx.options_panel_for.Text), Text("hdr-name", d.Str("name"), bold: true) };
        if (client)
        {
            header.Add(Text("hdr-b", Tx.played_by.Text));
            header.Add(Text("hdr-client", d.Str("client_name"), bold: true));
            header.Add(Link("editrights", d.Str("rank"), "editrights"));
            if (d.Str("exp").Length > 0)
                header.Add(Link("playtime", d.Str("exp"), "getplaytimewindow"));
        }
        if (newplayer)
            header.Add(Text("hdr-new", Tx.hasnt_entered_game.Text, bold: true));
        else
            header.Add(Link("revive", Tx.heal.Text, "revive"));
        Row("header", header.ToArray());

        if (d.Str("ckey").Length > 0)
            Row("find", Link("ppbyckey", Tx.find_updated_panel.Text, "ppbyckey"));

        if (client)
        {
            lines.Add(Text("first-seen", Loc.T(Tx.first_seen, d.Str("first_seen"))));
            lines.Add(Text("registered", Loc.T(Tx.byond_account_registered_on, d.Str("account_registered"))));
            Row("centcom", Text("centcom-label", Tx.centcom_galactic_ban_db.Text, bold: true),
                d.Truthy("centcom") ? Link("centcomlookup", Tx.search.Text, "centcomlookup") : Text("centcom-off", Tx.disabled.Text));
            Row("related", Text("related-label", Tx.show_related_accounts_by.Text, bold: true),
                Link("related-cid", Tx.cid.Text, "showrelatedacc", null, ("kind", "cid")), Link("related-ip", Tx.ip.Text, "showrelatedacc", null, ("kind", "ip")));
            lines.Add(Text("byond-version", Loc.T(Tx.byond_version, d.Str("byond_version"))));
        }

        // VV - TP/SKILLS or Init Mind - BP - PM - SM - HM - FLW - LOGS
        var tools = new List<UiNode> { Link("vv", Tx.vv.Text, "vv") };
        if (d.Truthy("has_mind"))
        {
            tools.Add(Link("tp", Tx.tp.Text, "traitor"));
            tools.Add(Link("skills", Tx.skills.Text, "skill"));
        }
        else
            tools.Add(Link("initmind", Tx.init_mind.Text, "initmind"));
        if (d.Truthy("cyborg"))
            tools.Add(Link("bp", Tx.bp.Text, "borgpanel"));
        tools.Add(Link("pm", Tx.pm.Text, "pm"));
        tools.Add(Link("sm", Tx.sm.Text, "subtlemessage"));
        if (d.Truthy("human_mind"))
            tools.Add(Link("hm", Tx.hm.Text, "HeadsetMessage"));
        tools.Add(Link("flw", Tx.flw.Text, "adminplayerobservefollow"));
        tools.Add(Link("logs", Tx.logs.Text, "individuallog"));
        Row("tools", tools.ToArray());

        lines.Add(Text("mob-type", Loc.T(Tx.mob_type, d.Str("mob_type")), bold: true));
        if (client)
            lines.Add(Text("old-names", Loc.T(Tx.old_names, d.Str("old_names").Length > 0 ? d.Str("old_names") : Tx.none.Text), bold: false));

        // Kick | Ban | Notes | Prison | Send back to Lobby, then the mute toggles
        var moderation = new List<UiNode> { Link("kick", Tx.kick.Text, "boot2"), Link("ban", Tx.ban.Text, "newbankey"), Link("notes", Tx.notes_messages_watchlist.Text, "showmessageckey") };
        if (client)
        {
            moderation.Add(Link("prison", Tx.prison.Text, "sendtoprison"));
            moderation.Add(Link("lobby", Tx.send_back_to_lobby.Text, "sendbacktolobby"));
        }
        Row("moderation", moderation.ToArray());

        if (client)
        {
            double muted = d.Num("muted");
            var mutes = new List<UiNode> { Text("mute-label", Tx.mute.Text, bold: true) };
            foreach ((string text, int type) in Mutes)
                mutes.Add(Link("mute-" + text, text, "mute", ((int)muted & type) != 0 ? "red" : "blue", ("mute_type", type)));
            mutes.Add(Link("mute-all", Tx.toggle_all.Text, "mute", ((int)muted & 16777215) != 0 ? "red" : "blue", ("mute_type", 16777215)));
            Row("mutes", mutes.ToArray());
        }

        Row("travel", Link("jumpto", Tx.jump_to.Text, "jumpto"), Link("getmob", Tx.get.Text, "getmob"), Link("sendmob", Tx.send_to.Text, "sendmob"));
        Row("messages", Link("traitor", Tx.traitor_panel.Text, "traitor"), Link("narrateto", Tx.narrate_to.Text, "narrateto"),
            Link("subtle", Tx.subtle_message.Text, "subtlemessage"), Link("playsoundto", Tx.play_sound_to.Text, "playsoundto"),
            Link("languagemenu", Tx.language_menu.Text, "languagemenu"), Link("rpreminder", Tx.roleplay_reminder.Text, "rpreminder"));

        if (client)
        {
            if (!newplayer)
            {
                lines.Add(Text("transform-label", Tx.transformation.Text, bold: true));
                Row("transform",
                    d.Truthy("observer") ? Text("is-ghost", Tx.ghost.Text, bold: true) : Link("make-ghost", Tx.make_ghost.Text, "simplemake", null, ("kind", "observer")),
                    d.Truthy("human") ? Text("is-human", Tx.human.Text, bold: true) : Link("make-human", Tx.make_human.Text, "simplemake", null, ("kind", "human")),
                    d.Truthy("monkey") ? Text("is-monkey", Tx.monkey.Text, bold: true) : Link("make-monkey", Tx.make_monkey.Text, "simplemake", null, ("kind", "monkey")),
                    d.Truthy("cyborg") ? Text("is-cyborg", Tx.cyborg.Text, bold: true) : Link("make-cyborg", Tx.make_cyborg.Text, "simplemake", null, ("kind", "robot")),
                    d.Truthy("ai") ? Text("is-ai", Tx.ai.Text, bold: true) : Link("make-ai", Tx.make_ai.Text, "makeai"));
            }

            lines.Add(Text("other-label", Tx.other_actions.Text, bold: true));
            var other = new List<UiNode>();
            if (!newplayer)
            {
                other.Add(Link("forcespeech", Tx.forcesay.Text, "forcespeech"));
                other.Add(Link("applyquirks", Tx.apply_client_quirks.Text, "applyquirks"));
                other.Add(Link("tdome1", Tx.thunderdome_1.Text, "tdome1"));
                other.Add(Link("tdome2", Tx.thunderdome_2.Text, "tdome2"));
                other.Add(Link("tdomeadmin", Tx.thunderdome_admin.Text, "tdomeadmin"));
                other.Add(Link("tdomeobserve", Tx.thunderdome_observer.Text, "tdomeobserve"));
            }
            other.Add(Link("admincommend", Tx.commend_behavior.Text, "admincommend"));
            Row("other", other.ToArray());
        }

        return c.Window(550, 540, d.Str("title"),
            new UiNode(UiKind.Section) { Key = "panel", Fill = true, Scrollable = true }.With(lines));
    }
}
