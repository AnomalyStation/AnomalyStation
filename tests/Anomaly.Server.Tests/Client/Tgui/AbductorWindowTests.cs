using Anomaly.Client.Shared.Tgui;
using Anomaly.Client.Shared.Tgui.Interfaces;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Tgui;

/// <summary>
/// The client's abductor windows without the engine: the ship console's gear shop (priced in credits, items the credits cannot
/// pay for disabled) and mission settings (the emergency teleporter and the vest), and the experiment machine's report with the
/// three experiments.
/// </summary>
public class AbductorWindowTests
{
    private const string ConsoleData = "{\"categories\":[{\"name\":\"Basic Gear\",\"items\":["
        + "{\"name\":\"Agent Helmet\",\"cost\":1,\"desc\":\"A helmet.\",\"icon\":\"icons/obj/antags/abductor.dmi\",\"icon_state\":\"alienhelmet\"},"
        + "{\"name\":\"Agent Vest\",\"cost\":5,\"desc\":\"A vest.\",\"icon\":\"icons/obj/antags/abductor.dmi\",\"icon_state\":\"vest_stealth\"}]}],"
        + "\"compactMode\":0,\"experiment\":1,\"points\":3,\"credits\":2,\"pad\":1,\"gizmo\":0,\"vest\":1,\"vest_mode\":1,\"vest_lock\":0}";

    private static TguiContext Context(string name, string json, List<(string, UiValue)> acts = null) =>
        new TguiContext(1, name, name, 2, UiValue.FromJson(json), (a, p) => acts?.Add((a, p)), new TguiLocalState());

    [Fact]
    public void The_console_shop_prices_the_gear_in_credits_and_disables_what_the_credits_cannot_buy()
    {
        var context = Context("AbductorConsole", ConsoleData);
        UiNode tree = AbductorConsole.Render(context);
        Assert.Equal((600.0, 532.0), (context.WindowWidth, context.WindowHeight));
        Assert.Equal("abductor", context.WindowTheme);
        Assert.Contains(tree.Walk(), n => n.Kind == UiKind.Tab && n.Text == "Abductsoft 3000" && n.Selected);
        Assert.Contains(tree.Walk(), n => n.Text == "Collected Samples" || n.Label == "Collected Samples");
        Assert.Contains(tree.Walk(), n => n.Kind == UiKind.Section && n.Title == "Agent Helmet");
        Assert.Contains(tree.Walk(), n => n.Kind == UiKind.Button && n.Text == "5 Credits" && n.Disabled);
        Assert.Contains("AbductorConsole", TguiInterfaces.Names);
    }

    [Fact]
    public void The_console_without_an_experiment_machine_says_so()
    {
        var tree = AbductorConsole.Render(Context("AbductorConsole", ConsoleData.Replace("\"experiment\":1", "\"experiment\":0")));
        Assert.Contains(tree.Walk(), n => n.Kind == UiKind.NoticeBox && n.Text == "No Experiment Machine Detected");
    }

    [Fact]
    public void The_mission_settings_tab_flips_the_vest_and_sends_the_emergency_teleport()
    {
        var acts = new List<(string, UiValue)>();
        var context = Context("AbductorConsole", ConsoleData, acts);
        context.SetState("tab", 2);
        UiNode tree = AbductorConsole.Render(context);
        Assert.Contains(tree.Walk(), n => n.Title == "Emergency Teleport");
        Assert.Contains(tree.Walk(), n => n.Kind == UiKind.Button && n.Text == "No Mark" && n.Disabled);
        UiNode mode = tree.Walk().First(n => n.Kind == UiKind.Button && n.Text == "Stealth");
        mode.OnClick();
        tree.Walk().First(n => n.Kind == UiKind.Button && n.Text == "Activate").OnClick();
        Assert.Equal(new[] { "flip_vest", "teleporter_send" }, acts.Select(a => a.Item1));
    }

    [Fact]
    public void The_probing_console_offers_the_experiments_only_with_a_subject()
    {
        var acts = new List<(string, UiValue)>();
        var context = Context("ProbingConsole", "{\"open\":0,\"feedback\":\"Ready\",\"occupant\":1,\"occupant_name\":\"Carol\",\"occupant_status\":2}", acts);
        UiNode tree = ProbingConsole.Render(context);
        Assert.Equal((330.0, 207.0), (context.WindowWidth, context.WindowHeight));
        Assert.Contains(tree.Walk(), n => n.Text == "Unconscious" && n.Color == "average");
        tree.Walk().First(n => n.Kind == UiKind.Button && n.Text == "Dissect").OnClick();
        Assert.Equal("experiment", acts.Single().Item1);
        Assert.Equal(2, acts.Single().Item2.Num("experiment_type"));

        var empty = ProbingConsole.Render(Context("ProbingConsole", "{\"open\":1,\"feedback\":\"\",\"occupant\":0}"));
        Assert.Contains(empty.Walk(), n => n.Kind == UiKind.NoticeBox && n.Text == "No Subject");
        Assert.DoesNotContain(empty.Walk(), n => n.Text == "Probe");
    }

    [Fact]
    public void The_gland_dispenser_shows_one_coloured_button_per_gland_and_disables_an_empty_one()
    {
        var acts = new List<(string, UiValue)>();
        var context = Context("GlandDispenser", "{\"glands\":[{\"id\":1,\"color\":\"#ff0000\",\"amount\":3},{\"id\":2,\"color\":\"#00ff00\",\"amount\":0}]}", acts);
        UiNode tree = GlandDispenser.Render(context);
        Assert.Equal((300.0, 338.0), (context.WindowWidth, context.WindowHeight));
        var buttons = tree.Walk().Where(n => n.Kind == UiKind.Button).ToList();
        Assert.Equal(2, buttons.Count);
        Assert.Equal("3", buttons[0].Text);
        Assert.False(buttons[0].Disabled);
        Assert.True(buttons[1].Disabled);
        buttons[0].OnClick();
        Assert.Equal("dispense", acts.Single().Item1);
        Assert.Equal("1", acts.Single().Item2.Str("gland_id"));
    }
}
