using Anomaly.Client.Shared.Tgui;
using Anomaly.Client.Shared.Tgui.Interfaces;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Tgui;

/// <summary>The preferences menu's game window without the engine (tg's GamePreferencesPage.tsx): the preferences in sections of their category, a toggle sets the preference, the search filters.</summary>
public class PreferencesGameWindowTests
{
    private const string Json = "{\"window\":1,\"character_preferences\":{\"game_preferences\":{\"chat_on_map\":1,\"ooccolor\":\"#c43b23\",\"ghost_accs\":\"default\",\"hotkeys\":1,\"nonsense\":3}},"
        + "\"constant_data\":{\"ghost_accs\":{\"choices\":[\"default\",\"full\"]}}}";

    private static (Func<UiNode> Render, List<(string Action, string Params)> Acts, TguiContext Context) Make()
    {
        var acts = new List<(string, string)>();
        var context = new TguiContext(1, "PreferencesMenu", "PreferencesMenu", 2, UiValue.FromJson(Json), (a, p) => acts.Add((a, p?.ToJson())), new TguiLocalState());
        return (() => PreferencesMenu.Render(context), acts, context);
    }

    [Fact]
    public void The_game_preferences_show_in_category_sections_and_a_toggle_sets_the_preference()
    {
        var (render, acts, _) = Make();
        UiNode tree = render();
        string[] titles = tree.Walk().Where(n => n.Kind == UiKind.Section && n.Title != null).Select(n => n.Title).ToArray();
        Assert.Equal(new[] { "CHAT", "ERROR", "GAMEPLAY", "GHOST", "RUNECHAT" }.Where(t => titles.Contains(t)).ToArray(), titles);
        Assert.Contains("RUNECHAT", titles);
        Assert.Contains(tree.Walk(), n => n.Text == "Enable Runechat");
        Assert.Contains(tree.Walk(), n => n.Text == "...is not filled out properly!!!"); // a preference the page has no feature for
        Assert.Contains(tree.Walk(), n => n.Key == "color:ooccolor");
        Assert.Contains(tree.Walk(), n => n.Kind == UiKind.Dropdown && n.Key == "ghost_accs");

        UiNode toggle = tree.Walk().Single(n => n.Kind == UiKind.Button && n.Key == "chat_on_map");
        Assert.True(toggle.Checkbox);
        toggle.OnClick();
        Assert.Contains(acts, a => a.Action == "set_preference" && a.Params.Contains("chat_on_map") && a.Params.Contains("0"));
        Assert.True(tree.Walk().Single(n => n.Key == "hotkeys").Checkbox == false); // Classic hotkeys is the inverse of the stored value
    }
}
