using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

public class ChatPlacementTests
{
    private static readonly HudRect Pane = new(1500, 540, 400, 520);
    private static readonly HudRect Inventory = new(20, 70, 320, 700);

    [Theory]
    [InlineData(11, false)]
    [InlineData(12, true)]
    public void PlacementIsIndependentOfVisibilityAndResets(int version, bool compact)
    {
        var options = PlayOptions.Parse($"options_version={version}\nhud.layout=docked\nhud.chat_height=42\ncompact_chat={(compact ? "true" : "false")}\n");
        Assert.False(options.Hud.FloatChat);
        Assert.True(options.Hud.DockChatShown);
        Assert.DoesNotContain("hud.float_chat=", options.ToText());
        Assert.True(options.TrySet("hud.float_chat", "on", out _));
        Assert.False(options.TrySet("hud.float_chat", "maybe", out _));
        Assert.True(options.Hud.ShowChat);
        Assert.False(options.Hud.DockChatShown);
        options.Hud.ShowChat = false;
        var saved = PlayOptions.Parse(options.ToText());
        Assert.True(saved.Hud.FloatChat);
        Assert.False(saved.Hud.ShowChat);
        Assert.Equal(compact, saved.CompactChat);
        Assert.Equal(options.Bindings.KeysOf(PlayAction.CycleChannel), saved.Bindings.KeysOf(PlayAction.CycleChannel));
        SettingsLayout.ResetHud(saved);
        Assert.True(saved.Hud.ShowChat && saved.Hud.FloatChat);
        saved.Sizes.Reset();
        Assert.True(saved.Hud.FloatChat);
        Assert.Equal(42, saved.Hud.ChatHeightPercent);
        Assert.True(saved.TrySet("hud.float_chat", "off", out _));
        Assert.True(PlayOptions.Parse(saved.ToText()).Hud.DockChatShown);
    }

    [Fact]
    public void FloatingOpensOnceAndUsesTheInventoryColumnOnlyWhileTabIsOpen()
    {
        var hud = new HudOptions { Layout = HudLayoutKind.Docked };
        var docked = ChatPlacement.For(hud, true, true, Pane);
        Assert.True(docked.InBar);
        Assert.Equal(Pane, docked.Column);
        hud.FloatChat = true;
        var floating = ChatPlacement.For(hud, true, true, Pane);
        Assert.True(floating.OpensAfter(docked));
        Assert.False(floating.InBar);
        Assert.Null(floating.Column);
        Assert.False(floating.OpensAfter(floating)); // Close stays closed
        var tab = ChatPlacement.For(hud, true, false, Inventory);
        Assert.Equal(Inventory, tab.Column);
        Assert.False(tab.InBar || tab.OpensAfter(floating) || floating.OpensAfter(tab));
        var own = new HudRect(64, 330, 620, 320);
        Assert.Equal(Inventory, ChatPlace.Docked(own, tab.Column));
        Assert.Equal(own, ChatPlace.Docked(own, floating.Column));
        hud.FloatChat = false;
        Assert.Equal(docked, ChatPlacement.For(hud, true, true, Pane));
        Assert.Equal(Pane, ChatPlace.Docked(own, docked.Column));
        Assert.Equal(own, ChatPlace.Docked(own, floating.Column));
    }

    private const string Human = "/mob/living/carbon/human", Ghost = "/mob/dead/observer";

    // where the chat stands for an own mob of this type with its HUD on the screen
    private static ChatPlacement As(HudOptions hud, string ownType)
    {
        bool human = ownType == Human, bar = HudFrame.Docks(hud.Layout, human, ownType, inventoryOpen: false, hudShown: true);
        return ChatPlacement.For(hud, true, bar, bar ? Pane : null, HudFrame.Barless(hud.Layout, human, ownType));
    }

    [Theory]
    [InlineData("/mob/living/silicon/robot")]
    [InlineData("/mob/living/silicon/ai")]
    [InlineData("/mob/living/silicon/pai")]
    [InlineData("/mob/living/carbon/alien/adult/drone")]
    [InlineData("/mob/living/basic/mouse")]
    [InlineData("/mob/eye/blob")]
    public void ABodyWithoutTheBarGetsTheChatInItsWindowAndAHumanGetsItBackInTheBar(string body)
    {
        var hud = new HudOptions { Layout = HudLayoutKind.Docked };
        ChatPlacement human = As(hud, Human), other = As(hud, body);
        Assert.True(human.InBar && other.Floating && other.OpensAfter(human)); // by itself, without typing first
        Assert.False(other.InBar || other.OpensAfter(other)); // closed by the player, it stays closed
        Assert.Null(other.Column);
        ChatPlacement back = As(hud, Human);
        Assert.Equal(human, back);
        Assert.False(back.OpensAfter(other));
        Assert.True(other.OpensAfter(As(hud, Ghost)));

        hud.ShowChat = false; // hidden in the settings: hidden for every body
        Assert.Equal(default, As(hud, body));
        hud = new HudOptions(); // the docked layout never chosen: the same window for every body
        Assert.Equal(As(hud, Human), As(hud, body));
        Assert.False(HudFrame.Barless(hud.Layout, false, body) || As(hud, body).OpensAfter(As(hud, Human)));
    }

    [Fact]
    public void AGhostsChatStaysInTheBarAndNoWindowOpensWhileABodyIsOnItsWay()
    {
        var hud = new HudOptions { Layout = HudLayoutKind.Docked };
        ChatPlacement human = As(hud, Human), ghost = As(hud, Ghost);
        Assert.Equal(human, ghost);
        Assert.False(ghost.OpensAfter(human) || As(hud, Human).OpensAfter(ghost));
        foreach (string type in new[] { null, Human, "/mob/dead/new_player", Ghost })
            Assert.False(HudFrame.Barless(hud.Layout, humanHud: false, type));
    }

    [Fact]
    public void LobbyAndUpstreamKeepTheirOwnRules()
    {
        var hud = new HudOptions { Layout = HudLayoutKind.Docked, FloatChat = true };
        var lobby = ChatPlacement.For(hud, false, true, Pane);
        Assert.Equal(default, lobby);
        var round = ChatPlacement.For(hud, true, true, Pane);
        Assert.True(round.OpensAfter(lobby));
        hud.ShowChat = false;
        var hidden = ChatPlacement.For(hud, true, false, Inventory);
        Assert.Equal(default, hidden);
        hud.ShowChat = true;
        Assert.True(ChatPlacement.For(hud, true, true, Pane).OpensAfter(hidden));
        hud.Layout = HudLayoutKind.Upstream;
        Assert.True(ChatPlacement.For(hud, true, false, null).Floating);
        Assert.Equal(Inventory, ChatPlacement.For(hud, true, false, Inventory).Column);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UpstreamOpensOnceARound(bool savedFloat)
    {
        var hud = new HudOptions { FloatChat = savedFloat };
        var lobby = ChatPlacement.For(hud, false, false, null);
        var play = ChatPlacement.For(hud, true, false, null);
        Assert.False(lobby.Floating);
        Assert.True(play.Floating && play.OpensAfter(lobby));
        Assert.False(play.InBar);
        Assert.Null(play.Column);
        Assert.Equal(play, ChatPlacement.For(hud, true, true, Pane)); // a stale bar cannot claim the window
        // Opening and closing the inventory does not open it again.
        var tab = ChatPlacement.For(hud, true, false, Inventory);
        Assert.Equal(Inventory, tab.Column);
        Assert.False(play.OpensAfter(play) || tab.OpensAfter(play) || play.OpensAfter(tab));
        Assert.True(play.OpensAfter(ChatPlacement.For(hud, false, false, null)));
        hud.ShowChat = false;
        Assert.False(ChatPlacement.For(hud, true, false, null).OpensAfter(lobby));
        Assert.Equal(savedFloat, hud.FloatChat);
    }

    [Fact]
    public void FloatingChatFreesTheBarAndTheSavedChatSplitSurvivesMapEdits()
    {
        var options = new PlayOptions();
        var hud = options.Hud;
        hud.Layout = HudLayoutKind.Docked;
        hud.FloatChat = true;
        hud.ChatHeightPercent = 42;
        var metrics = options.HudMetricsAt(1920, 1080);
        hud.ResizeMap(metrics, 55, 720);
        Assert.Equal((55, 42), (hud.MapHeightPercent, hud.ChatHeightPercent));
        Assert.True(hud.Arrangement.PopOut(HudModule.Map));
        var candidate = hud.Arrangement.WithDocked(HudModule.Map);
        var dock = HudFrame.Docked(metrics, 0, hud.DockedChatMinimumWidth, 200, arrangement: candidate,
            mapHeightPercent: hud.MapHeightPercent, chatHeightPercent: hud.DockChatHeightPercent, showChat: hud.DockChatShown);
        Assert.Equal(0f, dock.Chat.Height);
        Assert.Null(HudFrame.DockRefusal(dock, HudModule.Map, showChat: hud.DockChatShown));
        hud.FloatChat = false;
        Assert.True(hud.DockChatShown);
        Assert.Equal(42, hud.ChatHeightPercent);
    }

    [Theory]
    [InlineData(DockSide.Left)]
    [InlineData(DockSide.Right)]
    public void SavedChatSplitDoesNotStretchTheAutomaticMapInAWideBar(DockSide side)
    {
        var options = new PlayOptions();
        var hud = options.Hud;
        hud.Layout = HudLayoutKind.Docked;
        hud.BarSide = side;
        hud.PanelWidth = 800;
        hud.FloatChat = true;
        var metrics = options.HudMetricsAt(1920, 1080);
        DockedLayout Layout() => HudFrame.Docked(metrics, hud.PanelWidth, hud.DockedChatMinimumWidth, 200f, hud.BarSide,
            mapHeightPercent: hud.MapHeightPercent, chatHeightPercent: hud.DockChatHeightPercent, showChat: hud.DockChatShown);

        var automatic = Layout();
        Assert.Equal(800f, automatic.Bar.Width);
        Assert.True(automatic.Minimap.Height > 0f);
        hud.ChatHeightPercent = 42;
        Assert.Equal(0, hud.DockChatHeightPercent);
        Assert.Equal(automatic.Minimap, Layout().Minimap);
        Assert.Equal(automatic.Of(HudModule.Pane).Body, Layout().Of(HudModule.Pane).Body);
        hud.MapHeightPercent = 25;
        Assert.Equal(270f, Layout().Of(HudModule.Pane).Body.Height);
        hud.FloatChat = false;
        Assert.Equal((25, 42), (hud.MapHeightPercent, hud.DockChatHeightPercent));
        Assert.Equal(454f, Layout().Chat.Height);
        hud.ShowChat = false;
        hud.MapHeightPercent = 0;
        Assert.Equal(automatic.Minimap, Layout().Minimap);
    }

    [Fact]
    public void ReadoutUsesTheCorrectTextSettingAndTheMapKeepsItsLayout()
    {
        var options = new PlayOptions { ChatScalePercent = 75, ChatLinesScalePercent = 80 };
        options.Hud.ChatText = 20;
        options.Hud.Layout = HudLayoutKind.Docked;
        var bar = HudSizeReadout.For(options, 1080);
        Assert.Equal(23, bar.Chat);
        options.Hud.FloatChat = true;
        Assert.Equal(bar with { Chat = 27 }, HudSizeReadout.For(options, 1080));
        options.Hud.Layout = HudLayoutKind.Upstream;
        Assert.Equal(27, HudSizeReadout.For(options, 1080).Chat);
        Assert.Equal(36, HudSizeReadout.ChatPixels(options, 1080, false));
        options.Sizes.Chat = 125;
        Assert.Equal(45, HudSizeReadout.ChatPixels(options, 1080, false));
        Assert.Equal(34, HudSizeReadout.ChatPixels(options, 1080, false, true));
        options.Sizes.Reset();
        Assert.Equal(18, HudSizeReadout.ChatPixels(options, 1080, true));
        Assert.Equal(18, HudSizeReadout.ChatPixels(options, 1080, false, true));
        Assert.Equal(18, HudSizeReadout.ChatPixels(options, 1080, false));
    }

    [Fact]
    public void OlderFloatingWindowsUseTheSavedWindowScaleAndMinimumLogSize()
    {
        var options = PlayOptions.Parse("options_version=11\nhud.layout=docked\nhud.float_chat=on\nchat_scale=100\n");
        Assert.True(options.Sizes.Legacy);
        Assert.Equal(26, HudSizeReadout.For(options, 1080).Chat);
        Assert.Equal(7, HudSizeReadout.For(options, 240).Chat);
    }

    [Fact]
    public void RedockingKeepsTheSameEntryInViewAfterWrappingChanges()
    {
        float[] wide = { 0, 20, 60, 80 }, narrow = { 0, 60, 140, 180 };
        var anchor = ChatScrollAnchor.Capture(30, 3, i => wide[i]);
        Assert.Equal(1, anchor.Paragraph);
        Assert.Equal(80d, anchor.Position(i => narrow[i]));
        Assert.Equal(30d, ChatScrollAnchor.Capture(80, 3, i => narrow[i]).Position(i => wide[i]));
        Assert.Equal(2, ChatScrollAnchor.Capture(60, 3, i => wide[i]).Paragraph);
    }
}
