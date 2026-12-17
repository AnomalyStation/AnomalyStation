using Anomaly.Client.Shared.Tgui;
using Anomaly.Client.Shared.Tgui.Interfaces;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Tgui;

/// <summary>The client's CTFPanel window without the engine: the vote counter while no arena runs, and the team cards of a running one.</summary>
public class CtfPanelWindowTests
{
    private static (TguiContext Context, List<(string Action, string Params)> Acts) Context(string json)
    {
        var acts = new List<(string, string)>();
        var context = new TguiContext(1, "CTFPanel", "CTFPanel", 2, UiValue.FromJson(json), (a, p) => acts.Add((a, p?.ToJson())), new TguiLocalState());
        return (context, acts);
    }

    [Fact]
    public void The_vote_counter_votes_and_unvotes()
    {
        var (c, acts) = Context("{\"voters\":3,\"voters_required\":12,\"voted\":0}");
        UiNode tree = CTFPanel.Render(c);
        Assert.Equal("3/12", tree.Walk().Single(n => n.Key == "voters").Text);
        UiNode button = tree.Walk().Single(n => n.Key == "vote-button");
        Assert.Equal("Vote for CTF", button.Text);
        button.OnClick();

        var (voted, votedActs) = Context("{\"voters\":4,\"voters_required\":12,\"voted\":1}");
        UiNode again = CTFPanel.Render(voted).Walk().Single(n => n.Key == "vote-button");
        Assert.Equal("Unvote for CTF", again.Text);
        again.OnClick();
        Assert.Equal(new[] { ("vote", (string)null) }, acts);
        Assert.Equal(new[] { ("unvote", (string)null) }, votedActs);
    }

    [Fact]
    public void The_team_cards_show_the_counts_and_jump_and_join_with_the_spawner()
    {
        var (c, acts) = Context("{\"teams\":[{\"name\":\"Red team\",\"color\":\"Red\",\"score\":1,\"team_size\":2,\"refs\":\"[0x5]\"},"
            + "{\"name\":\"Blue team\",\"color\":\"Blue\",\"score\":0,\"team_size\":1,\"refs\":\"[0x6]\"}]}");
        UiNode tree = CTFPanel.Render(c);
        UiNode red = tree.Walk().Single(n => n.Key == "team:0:Red team");
        Assert.Equal("Red Team", red.Walk().Single(n => n.Key == "section").Title);
        Assert.Equal("2 members", red.Walk().Single(n => n.Key == "size-text").Text);
        Assert.Equal("1 point", red.Walk().Single(n => n.Key == "score-text").Text);
        UiNode blue = tree.Walk().Single(n => n.Key == "team:1:Blue team");
        Assert.Equal("1 member", blue.Walk().Single(n => n.Key == "size-text").Text);
        Assert.Equal("0 points", blue.Walk().Single(n => n.Key == "score-text").Text);
        red.Walk().Single(n => n.Key == "jump").OnClick();
        blue.Walk().Single(n => n.Key == "join").OnClick();
        Assert.Equal(new[] { ("jump", "{\"refs\":\"[0x5]\"}"), ("join", "{\"refs\":\"[0x6]\"}") }, acts);
    }
}
