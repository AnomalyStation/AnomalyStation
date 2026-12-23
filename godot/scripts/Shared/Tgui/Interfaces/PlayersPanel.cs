using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_PlayersPanel;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// The port's own window (DV912) for tg's Player Panel list (code/modules/admin/player_panel.dm): the title line with Check antagonists
// and the lobby kicks, a search box that filters on the row's name, real name, key, job and old names (tg's filter_data), and one
// entry per mob with a key: "name - real name - key (job)", the details tg shows on hover, the Antagonist flag and the links
// PP N VV SP TP (BP for a cyborg) PM SM FLW LOGS.

public static class PlayersPanel
{
    public static UiNode Render(TguiContext c)
    {
        string search = c.UseState("search", "");
        var lines = new List<UiNode>
        {
            new UiNode(UiKind.Box) { Key = "title", Bold = true, FontSize = 1.5, Text = Tx.player_panel.Text },
            new UiNode(UiKind.Stack) { Key = "top", Align = "center", Wrap = true }.With(
                new UiNode(UiKind.StackItem) { Key = "item-check" }.With(new UiNode(UiKind.Button)
                    { Key = "check", Text = Tx.check_antagonists.Text, OnClick = () => c.Act("check_antagonist") }),
                new UiNode(UiKind.StackItem) { Key = "item-kick-text" }.With(new UiNode(UiKind.Box) { Text = Tx.kick_in_lobby.Text }),
                new UiNode(UiKind.StackItem) { Key = "item-kick-all" }.With(new UiNode(UiKind.Button)
                    { Key = "kick-all", Text = "everyone", OnClick = () => c.Act("kick_lobby", ("afkonly", 0)) }),
                new UiNode(UiKind.StackItem) { Key = "item-kick-afk" }.With(new UiNode(UiKind.Button)
                    { Key = "kick-afk", Text = Tx.afkers.Text, OnClick = () => c.Act("kick_lobby", ("afkonly", 1)) })),
            new UiNode(UiKind.Input)
                { Key = "search", Fluid = true, Tooltip = Tx.search.Text, TextValue = search, OnInput = v => c.SetState("search", v) },
        };

        int shown = 0;
        foreach (UiValue p in c.Data.Arr("players"))
        {
            if (search.Length > 0 && !p.Str("filter").Contains(search, StringComparison.OrdinalIgnoreCase))
                continue;
            string id = p.Str("ref");
            UiNode Link(string key, string text, string action) =>
                new UiNode(UiKind.StackItem) { Key = "item-" + key + ":" + id }.With(new UiNode(UiKind.Button)
                    { Key = key + ":" + id, Text = text, OnClick = () => c.Act(action, ("ref", id)) });

            var links = new List<UiNode> { Link("pp", Tx.pp.Text, "pp"), Link("n", "N", "notes"), Link("vv", Tx.vv.Text, "vv"), Link("sp", Tx.sp.Text, "skill"), Link("tp", Tx.tp.Text, "traitor") };
            if (p.Truthy("borg"))
                links.Add(Link("bp", Tx.bp.Text, "borgpanel"));
            links.Add(Link("pm", Tx.pm.Text, "pm"));
            links.Add(Link("sm", Tx.sm.Text, "subtle"));
            links.Add(Link("flw", Tx.flw.Text, "follow"));
            links.Add(Link("logs", Tx.logs.Text, "logs"));

            var entry = new List<UiNode>
            {
                new UiNode(UiKind.Box) { Key = "head:" + id, Bold = true, Text = p.Str("name") + " - " + p.Str("rname") + " - " + p.Str("key") + " (" + p.Str("job") + ")" },
                new UiNode(UiKind.Box) { Key = "detail:" + id, Text = Loc.T(Tx.real_name_played_by_old_names, p.Str("rname"), p.Str("key"), p.Str("ip"), p.Str("old_names")) },
            };
            if (p.Truthy("antag"))
                entry.Add(new UiNode(UiKind.Box) { Key = "antag:" + id, Bold = true, Color = "red", Text = Tx.antagonist.Text });
            entry.Add(new UiNode(UiKind.Stack) { Key = "links:" + id, Wrap = true }.With(links));
            lines.Add(new UiNode(UiKind.Section) { Key = "player:" + id }.With(entry));
            shown++;
        }
        if (shown == 0)
            lines.Add(new UiNode(UiKind.Box) { Key = "none", Text = Tx.no_players.Text });

        return c.Window(600, 480, Tx.player_panel_2.Text,
            new UiNode(UiKind.Section) { Key = "players", Fill = true, Scrollable = true }.With(lines));
    }
}
