using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_CTFPanel;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/CTFPanel.tsx: the ghost's capture the flag panel: a
// card per team (members, points, Jump and Join), or the vote counter while no arena is running (ctf_panel.dm:14 ui_data).
// Engine-free. Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class CTFPanel
{
    // tg: CTFPanel.tsx:23
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        UiNode content;
        if (data?.Get("teams") != null)
        {
            var row = new UiNode(UiKind.Stack) { Key = "teams", Align = "center", TextAlign = "center" };
            int index = 0;
            foreach (UiValue team in data.Arr("teams"))
            {
                string name = team.Str("name");
                string color = team.Str("color").ToLowerInvariant();
                double size = team.Num("team_size");
                double score = team.Num("score");
                string refs = team.Str("refs");
                row.With(new UiNode(UiKind.StackItem) { Key = "team:" + index++ + ":" + name, Grow = 1 }.With(
                    new UiNode(UiKind.Section) { Key = "section", Title = Loc.T(Tx.team, team.Str("color")) }.With(
                        new UiNode(UiKind.Stack) { Key = "counts", Fill = true }.With(
                            new UiNode(UiKind.StackItem) { Key = "size", Grow = 1 }.With(new UiNode(UiKind.Box) { Key = "size-text", Text = TguiFormat.JsNumber(size) + (size == 1 ? Tx.member.Text : Tx.members.Text) }),
                            new UiNode(UiKind.StackItem) { Key = "score", Grow = 1 }.With(new UiNode(UiKind.Box) { Key = "score-text", Text = TguiFormat.JsNumber(score) + (score == 1 ? Tx.point.Text : Tx.points.Text) })),
                        new UiNode(UiKind.Button) { Key = "jump", Text = Tx.jump.Text, FontSize = "18px", Fluid = true, Color = color, OnClick = () => c.Act("jump", ("refs", refs)) },
                        new UiNode(UiKind.Button) { Key = "join", Text = Tx.join.Text, FontSize = "18px", Fluid = true, Color = color, OnClick = () => c.Act("join", ("refs", refs)) })));
            }
            content = row;
        }
        else
        {
            bool voted = data.Truthy("voted");
            content = new UiNode(UiKind.Stack) { Key = "vote", Fill = true, Align = "center", Justify = "center", Vertical = true }.With(
                new UiNode(UiKind.StackItem) { Key = "count" }.With(
                    new UiNode(UiKind.Box) { Key = "voters", FontSize = "90px", TextAlign = "center", Text = TguiFormat.JsNumber(data.Num("voters")) + "/" + TguiFormat.JsNumber(data.Num("voters_required")) },
                    new UiNode(UiKind.Box) { Key = "voters-label", FontSize = "30px", TextAlign = "center", Text = Tx.ctf_voters.Text }),
                new UiNode(UiKind.StackItem) { Key = "button" }.With(
                    new UiNode(UiKind.Button)
                    {
                        Key = "vote-button",
                        FontSize = "24px",
                        Color = voted ? "bad" : "good",
                        Text = voted ? Tx.unvote_for_ctf.Text : Tx.vote_for_ctf.Text,
                        OnClick = () => c.Act(voted ? "unvote" : "vote"),
                    }));
        }
        // tg: CTFPanel.tsx:30  <Window title="CTF Panel" width={700} height={600}><Window.Content scrollable>
        return c.Window(700, 600, Tx.ctf_panel.Text, new UiNode(UiKind.Box) { Key = "content", Scrollable = true }.With(content));
    }
}
