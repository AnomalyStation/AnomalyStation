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
}
