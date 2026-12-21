using Anomaly.Client.Shared.Tgui;
using Anomaly.Client.Shared.Tgui.Interfaces;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Tgui;

/// <summary>
/// The client's AntagInfoBloodWorm window without the engine: the worm's objectives, its team's totals and the powers, weaknesses and tips.
/// </summary>
public class BloodWormWindowTests
{
    [Fact]
    public void A_blood_worm_sees_its_objectives_the_teams_totals_and_the_three_guides()
    {
        var context = new TguiContext(1, "AntagInfoBloodWorm", "Blood Worm", 2,
            UiValue.FromJson("{\"objectives\":[{\"count\":1,\"name\":\"CONSUME\",\"explanation\":\"Consume 2000 units of blood.\",\"complete\":0}],\"team\":{\"blood_consumed_total\":1234,\"times_reproduced_total\":2}}"),
            (_, _) => { }, new TguiLocalState());
        UiNode tree = AntagInfoBloodWorm.Render(context);
        Assert.Equal((800.0, 500.0), (context.WindowWidth, context.WindowHeight));
        Assert.Contains(tree.Walk(), n => n.Text == "You are a Blood Worm!" && n.Color == "red");
        Assert.Contains(tree.Walk(), n => n.Text != null && n.Text.Contains("Consume 2000 units of blood."));
        Assert.Contains(tree.Walk(), n => n.Text == "- Total blood consumed: 1234 units");
        Assert.Contains(tree.Walk(), n => n.Text == "- Total times reproduced: 2 times");
        foreach (string title in new[] { "Powers", "Weaknesses", "Tips" })
            Assert.Contains(tree.Walk(), n => n.Title == title);
        Assert.Contains(tree.Walk(), n => n.Label == "Doorcrawling");
        Assert.Contains("AntagInfoBloodWorm", TguiInterfaces.Names);
    }
}
