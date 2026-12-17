using Anomaly.Client.Shared.Tgui;
using Anomaly.Client.Shared.Tgui.Interfaces;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Tgui;

/// <summary>The client's deathmatch windows without the engine: the list of lobbies and a lobby.</summary>
public class DeathmatchWindowTests
{
    private static (TguiContext Context, List<(string Action, string Params)> Acts) Context(string ui, string json)
    {
        var acts = new List<(string, string)>();
        var context = new TguiContext(1, ui, ui, 2, UiValue.FromJson(json), (a, p) => acts.Add((a, p?.ToJson())), new TguiLocalState());
        return (context, acts);
    }

    private const string Panel = "{\"hosting\":0,\"admin\":0,\"playing\":\"bob\",\"lobbies\":["
        + "{\"name\":\"alice\",\"players\":1,\"max_players\":2,\"map\":\"Ruined City\",\"playing\":0},"
        + "{\"name\":\"bob\",\"players\":2,\"max_players\":2,\"map\":\"Arena\",\"playing\":0},"
        + "{\"name\":\"carol\",\"players\":2,\"max_players\":4,\"map\":\"Lattice\",\"playing\":1}]}";

    private const string Lobby = "{\"active_mods\":\"Selected modifiers: Double-Health\",\"admin\":0,\"host\":1,\"loadoutdesc\":\"A plain loadout\","
        + "\"loadouts\":[\"Randomize\",\"Assistant\",\"Clown\"],\"map\":{\"name\":\"Ruined City\",\"desc\":\"Ruins\",\"time\":4800,\"min_players\":2,\"max_players\":4},"
        + "\"maps\":[\"Ruined City\",\"Arena\"],\"mod_menu_open\":0,\"modifiers\":[],\"playing\":0,\"self\":\"alice\","
        + "\"players\":[{\"key\":\"alice\",\"host\":1,\"ready\":0,\"loadout\":\"Assistant\"},{\"key\":\"bob\",\"host\":0,\"ready\":1,\"loadout\":\"Clown\"}],"
        + "\"observers\":[{\"key\":\"carol\",\"host\":0}]}";

    [Fact]
    public void ThePanelListsTheLobbiesWithJoinViewAndSpectate()
    {
        var (c, acts) = Context("DeathmatchPanel", Panel);
        UiNode tree = DeathmatchPanel.Render(c);
        Assert.Equal("1/2", tree.Walk().Single(n => n.Key == "players-cell:0").Text);
        // the player is in bob's lobby: the others' buttons are off, bob's says View
        Assert.True(tree.Walk().Single(n => n.Key == "join:0").Disabled);
        UiNode view = tree.Walk().Single(n => n.Key == "join:1");
        Assert.Equal("View", view.Text);
        view.OnClick();
        Assert.True(tree.Walk().Single(n => n.Key == "spectate:2").Disabled);
        Assert.Equal(("join", "{\"id\":\"bob\"}"), acts.Single());
        tree.Walk().Single(n => n.Key == "host").OnClick();
        Assert.Equal("host", acts.Last().Action);
    }

    [Fact]
    public void ThePanelOffersAnAdminTheCloseAndViewMenu()
    {
        var (c, acts) = Context("DeathmatchPanel", Panel.Replace("\"admin\":0", "\"admin\":1"));
        UiNode tree = DeathmatchPanel.Render(c);
        UiNode menu = tree.Walk().Single(n => n.Key == "admin:0");
        Assert.Equal(new[] { "Close", "View" }, menu.Options);
        menu.OnSelected("Close");
        Assert.Equal(("admin", "{\"id\":\"alice\",\"func\":\"Close\"}"), acts.Single());
    }

    [Fact]
    public void ThePanelWithNoLobbiesSaysSo()
    {
        var (c, _) = Context("DeathmatchPanel", "{\"hosting\":0,\"admin\":0,\"lobbies\":[]}");
        UiNode tree = DeathmatchPanel.Render(c);
        Assert.Equal("No lobbies found. Start one!", tree.Walk().Single(n => n.Key == "none-box").Text);
        Assert.False(tree.Walk().Single(n => n.Key == "host").Disabled);
    }

    [Fact]
    public void TheLobbyShowsThePlayersTheHostsControlsAndStartsOnlyWhenEveryoneIsReady()
    {
        var (c, acts) = Context("DeathmatchLobby", Lobby);
        UiNode tree = DeathmatchLobby.Render(c);
        Assert.True(tree.Walk().Single(n => n.Key == "start").Disabled); // alice is not ready
        Assert.Equal("Observe", tree.Walk().Single(n => n.Key == "observe").Text);
        Assert.Equal("Selected modifiers: Double-Health", tree.Walk().Single(n => n.Key == "active-mods").Text);
        Assert.Equal("A plain loadout", tree.Walk().Single(n => n.Key == "loadout-desc").Text);
        Assert.Equal("8min", tree.Walk().Single(n => n.Key == "time").Text);

        // the player's own loadout is a menu, the other player's is text
        UiNode own = tree.Walk().Single(n => n.Key == "loadout-menu:alice");
        own.OnSelected("Clown");
        Assert.Equal(("change_loadout", "{\"player\":\"alice\",\"loadout\":\"Clown\"}"), acts.Last());
        Assert.Equal("Clown", tree.Walk().Single(n => n.Key == "loadout-box:bob").Text);
        tree.Walk().Single(n => n.Key == "ready:alice").OnClick();
        Assert.Equal("ready", acts.Last().Action);

        // the host kicks, hands over or toggles the others, and picks the map
        tree.Walk().Single(n => n.Key == "menu:bob").OnSelected("Kick");
        Assert.Equal(("host", "{\"id\":\"bob\",\"func\":\"Kick\"}"), acts.Last());
        tree.Walk().Single(n => n.Key == "menu:o:carol").OnSelected("Toggle observe");
        Assert.Equal(("host", "{\"id\":\"carol\",\"func\":\"Toggle observe\"}"), acts.Last());
        tree.Walk().Single(n => n.Key == "map-menu").OnSelected("Arena");
        Assert.Equal(("host", "{\"func\":\"change_map\",\"map\":\"Arena\"}"), acts.Last());
        tree.Walk().Single(n => n.Key == "mods").OnClick();
        Assert.Equal("open_mod_menu", acts.Last().Action);
        Assert.DoesNotContain(tree.Walk(), n => n.Key == "force"); // not an admin
    }

    [Fact]
    public void AReadyLobbyCanStartAndTheModifierMenuTogglesModifiers()
    {
        string ready = Lobby.Replace("\"ready\":0", "\"ready\":1").Replace("\"mod_menu_open\":0,\"modifiers\":[]",
            "\"mod_menu_open\":1,\"modifiers\":[{\"name\":\"Double-Health\",\"desc\":\"Doubles your health\",\"modpath\":\"/datum/deathmatch_modifier/health\",\"selected\":1,\"selectable\":1},"
            + "{\"name\":\"Tenacity\",\"desc\":\"No crit\",\"modpath\":\"/datum/deathmatch_modifier/tenacity\",\"selected\":0,\"selectable\":0}]").Replace("\"admin\":0", "\"admin\":1");
        var (c, acts) = Context("DeathmatchLobby", ready);
        UiNode tree = DeathmatchLobby.Render(c);
        UiNode start = tree.Walk().Single(n => n.Key == "start");
        Assert.False(start.Disabled);
        start.OnClick();
        Assert.Equal("start_game", acts.Last().Action);
        tree.Walk().Single(n => n.Key == "force").OnClick();
        Assert.Equal(("admin", "{\"func\":\"Force start\"}"), acts.Last());

        UiNode selected = tree.Walk().Single(n => n.Key == "mod:/datum/deathmatch_modifier/health");
        Assert.True(selected.Checkbox);
        Assert.Equal("green", selected.Color);
        selected.OnClick();
        Assert.Equal(("toggle_modifier", "{\"modpath\":\"/datum/deathmatch_modifier/health\"}"), acts.Last());
        Assert.True(tree.Walk().Single(n => n.Key == "mod:/datum/deathmatch_modifier/tenacity").Disabled); // not selectable
        tree.Walk().Single(n => n.Key == "go-back").OnClick();
        Assert.Equal("exit_mod_menu", acts.Last().Action);
    }

    [Fact]
    public void AnObserverSeesAJoinButtonInsteadOfObserve()
    {
        var (c, _) = Context("DeathmatchLobby", Lobby.Replace("\"self\":\"alice\"", "\"self\":\"carol\"").Replace("\"host\":1,\"loadoutdesc", "\"host\":0,\"loadoutdesc"));
        UiNode tree = DeathmatchLobby.Render(c);
        Assert.Equal("Join", tree.Walk().Single(n => n.Key == "observe").Text);
        Assert.DoesNotContain(tree.Walk(), n => n.Key == "mods"); // only the host and admins change modifiers
        Assert.DoesNotContain(tree.Walk(), n => n.Key == "map-menu"); // and the map
        Assert.Equal("Ruined City", tree.Walk().Single(n => n.Key == "map-name").Text);
    }
}
