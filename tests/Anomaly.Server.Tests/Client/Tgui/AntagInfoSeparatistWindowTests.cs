using Anomaly.Client.Shared.Tgui;
using Anomaly.Client.Shared.Tgui.Interfaces;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Tgui;

/// <summary>
/// The client's AntagInfoSeparatist window without the engine: the nation's objectives over its colour and the separatist's questions.
/// </summary>
public class AntagInfoSeparatistWindowTests
{
    [Fact]
    public void A_separatist_sees_the_nations_objectives_over_its_colour()
    {
        var context = new TguiContext(1, "AntagInfoSeparatist", "Separatist", 2,
            UiValue.FromJson("{\"nation\":\"Engitopia\",\"nationColor\":\"#403000\",\"objectives\":[{\"count\":1,\"name\":\"fluff\",\"explanation\":\"Defend Engitopia.\",\"complete\":0}]}"),
            (_, _) => { }, new TguiLocalState());
        UiNode tree = AntagInfoSeparatist.Render(context);
        Assert.Equal((620.0, 450.0), (context.WindowWidth, context.WindowHeight));
        Assert.Contains(tree.Walk(), n => n.Background == "#403000" && n.Fill);
        Assert.Contains(tree.Walk(), n => n.Text == "You are the Separatist for a free Engitopia!" && n.Color == "red");
        Assert.Contains(tree.Walk(), n => n.Text != null && n.Text.Contains("Defend Engitopia."));
        Assert.Contains(tree.Walk(), n => n.Text == "\"Is Engitopia the best nation?\"");
        Assert.Contains("AntagInfoSeparatist", TguiInterfaces.Names);
    }

    [Fact]
    public void The_text_wraps_and_the_faq_header_is_tgs()
    {
        var context = new TguiContext(1, "AntagInfoSeparatist", "Separatist", 2,
            UiValue.FromJson("{\"nation\":\"The marauder clans of Greytide\",\"nationColor\":\"#403000\",\"objectives\":[{\"count\":1,\"name\":\"fluff\",\"explanation\":\"Damage as much of the station as you can.\",\"complete\":0}]}"),
            (_, _) => { }, new TguiLocalState());
        UiNode tree = AntagInfoSeparatist.Render(context);
        // tg's text wraps at the window's width: every line longer than a heading wraps here too
        Assert.All(tree.Walk().Where(n => n.Text != null && n.Text.Length > 40), n => Assert.True(n.Wrap, n.Text));
        // tg: <Stack.Item fontSize="18px" bold><Icon name="info" color="label" /> Frequently Asked Questions:</Stack.Item>
        UiNode header = Assert.Single(tree.Walk(), n => n.Text == "Frequently Asked Questions:");
        Assert.Equal(("18px", true, "info"), (header.FontSize as string, header.Bold, header.Icon));
        Assert.Empty(header.Children);
    }
}
