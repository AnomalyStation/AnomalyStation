using Anomaly.Client.Shared.Tgui;
using Anomaly.Client.Shared.Tgui.Interfaces;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Tgui;

/// <summary>
/// The client's spy windows without the engine: AntagInfoSpy (where the uplink hides, how to use it, the objectives) and
/// SpyUplink (the bounties in their difficulties' colours, dimmed when claimed or not claimable, and the time to the refresh).
/// </summary>
public class SpyWindowTests
{
    [Fact]
    public void The_spy_reads_where_the_uplink_hides_and_the_mission()
    {
        var context = new TguiContext(1, "AntagInfoSpy", "Spy", 2,
            UiValue.FromJson("{\"antag_name\":\"Spy\",\"uplink_location\":\"your PDA\",\"can_change_objective\":1,"
                + "\"objectives\":[{\"count\":1,\"name\":\"custom\",\"explanation\":\"Steal the captain's spare ID.\",\"complete\":0}]}"),
            (_, _) => { }, new TguiLocalState());
        UiNode tree = AntagInfoSpy.Render(context);
        Assert.Equal((380.0, 530.0), (context.WindowWidth, context.WindowHeight)); // DV1452: tg's 450 plus room for four objectives
        Assert.Equal("ntos_darkmode", context.WindowTheme);
        Assert.Contains(tree.Walk(), n => n.Title == "You are the Spy.");
        Assert.Contains(tree.Walk(), n => n.Text != null && n.Text.Contains("disguised as your PDA that will allow you to steal"));
        Assert.Contains(tree.Walk(), n => n.TextValue != null && n.TextValue.Contains("<b>right click</b>"));
        Assert.Contains(tree.Walk(), n => n.Text != null && n.Text.Contains("Your mission, should you choose to accept it:"));
        Assert.Contains(tree.Walk(), n => n.Text != null && n.Text.Contains("Steal the captain's spare ID."));
        Assert.Contains(tree.Walk(), n => n.Kind == UiKind.Button && n.Text == "Make Your Own Plan" && n.Color == "green");
        Assert.Contains("AntagInfoSpy", TguiInterfaces.Names);
    }

    [Fact]
    public void The_uplink_lists_the_bounties_dims_the_claimed_ones_and_counts_down()
    {
        var context = new TguiContext(1, "SpyUplink", "spy uplink", 2,
            UiValue.FromJson("{\"time_left\":4325,\"bounties\":["
                + "{\"name\":\"microwave oven Burglary\",\"help\":\"Steal a microwave oven found in Kitchen.\",\"difficulty\":\"Easy\",\"reward\":\"Megaphone\",\"claimed\":0,\"can_claim\":1},"
                + "{\"name\":\"John Doe's PDA\",\"help\":\"Steal it.\",\"difficulty\":\"Hard\",\"reward\":\"Katana\",\"claimed\":1,\"can_claim\":1},"
                + "{\"name\":\"Emitter Burglary\",\"help\":\"Steal it.\",\"difficulty\":\"Medium\",\"reward\":\"Combat Knife\",\"claimed\":0,\"can_claim\":0}]}"),
            (_, _) => { }, new TguiLocalState());
        UiNode tree = SpyUplink.Render(context);
        Assert.Equal((450.0, 615.0), (context.WindowWidth, context.WindowHeight));
        Assert.Contains(tree.Walk(), n => n.Title == "Spy Bounties" && n.Buttons != null && n.Buttons.Text == "Time until refresh: 07:12");
        Assert.Contains(tree.Walk(), n => n.Text == "Microwave Oven Burglary" && n.Color == "good");
        Assert.Contains(tree.Walk(), n => n.Text == "John Doe's PDA" && n.Color == "bad");
        Assert.Contains(tree.Walk(), n => n.Text == "Reward: Megaphone");
        Assert.Equal(2, tree.Walk().Count(n => n.Kind == UiKind.Dimmer));
        Assert.Contains(tree.Walk(), n => n.Text == "Claimed!");
        Assert.Contains(tree.Walk(), n => n.Text == "Your benefactors see you unfit to complete this.");
        Assert.Contains("SpyUplink", TguiInterfaces.Names);
    }
}
