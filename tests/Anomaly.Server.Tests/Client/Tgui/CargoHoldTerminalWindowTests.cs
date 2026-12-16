using Anomaly.Client.Shared.Tgui;
using Anomaly.Client.Shared.Tgui.Interfaces;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Tgui;

/// <summary>
/// The pirates' cargo hold terminal window without the engine: the cargo's value so far, the pad's status and report, and the
/// recalculate and send buttons (stop while sending, both off without a pad).
/// </summary>
public class CargoHoldTerminalWindowTests
{
    private static (UiNode Tree, TguiContext Context, List<(string Action, string Params)> Acts) Render(string json)
    {
        var acts = new List<(string, string)>();
        var c = new TguiContext(1, "CargoHoldTerminal", "cargo hold control terminal", 2, UiValue.FromJson(json), (a, p) => acts.Add((a, p?.ToJson())), new TguiLocalState());
        return (CargoHoldTerminal.Render(c), c, acts);
    }

    private static UiNode ByKey(UiNode tree, string key) => tree.Walk().First(n => n.Key == key);

    [Fact]
    public void The_terminal_shows_the_cargo_value_and_runs_the_pad()
    {
        var (tree, context, acts) = Render("{\"points\":1249.6,\"pad\":1,\"sending\":0,\"status_report\":\"Predicted value: 3 holochips: 250 credits \"}");
        Assert.Equal((600.0, 230.0), (context.WindowWidth, context.WindowHeight));
        Assert.Equal("1250 credits", ByKey(tree, "points").Text);
        Assert.True(ByKey(tree, "points").Bold);
        Assert.Equal(("Online", "good"), (ByKey(tree, "status").Text, ByKey(tree, "status").Color));
        Assert.Equal("Predicted value: 3 holochips: 250 credits ", ByKey(tree, "report").Text);
        Assert.Equal(("arrow-up", "Send Goods"), (ByKey(tree, "send").Icon, ByKey(tree, "send").Text));
        ByKey(tree, "recalc").OnClick();
        ByKey(tree, "send").OnClick();
        Assert.Equal(new (string, string)[] { ("recalc", null), ("send", null) }, acts);

        var (sending, _, sendingActs) = Render("{\"points\":0,\"pad\":1,\"sending\":1,\"status_report\":\"Sending... \"}");
        Assert.Equal(("times", "Stop Sending", true), (ByKey(sending, "send").Icon, ByKey(sending, "send").Text, ByKey(sending, "send").Selected));
        ByKey(sending, "send").OnClick();
        Assert.Equal(new (string, string)[] { ("stop", null) }, sendingActs);

        var (nopad, _, _) = Render("{\"points\":0,\"pad\":0,\"sending\":0,\"status_report\":\"No pad detected. Build or link a pad.\"}");
        Assert.Equal(("Not Found", "bad"), (ByKey(nopad, "status").Text, ByKey(nopad, "status").Color));
        Assert.True(ByKey(nopad, "recalc").Disabled);
        Assert.True(ByKey(nopad, "send").Disabled);
    }
}
