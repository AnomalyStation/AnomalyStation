using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

public class ChatHudSizeTests
{
    [Theory]
    [InlineData(720, 75, 75, 11)]
    [InlineData(720, 100, 100, 14)]
    [InlineData(720, 100, 85, 12)]
    [InlineData(720, 60, 60, 11)]
    [InlineData(2160, 150, 200, 108)]
    [InlineData(1080, 100, 100, 18)]
    [InlineData(1080, 125, 135, 30)]
    [InlineData(2160, 100, 100, 36)]
    public void BothLayoutsFitNarrowPanesWithoutShrinkingTheLog(int height, int overall, int fine, int pixels)
    {
        var options = new PlayOptions();
        options.Sizes.Overall = overall;
        options.Sizes.Chat = fine;
        Assert.Equal((float)pixels, options.ChatTextPixels(height, false));
        Assert.Equal((float)pixels, options.ChatTextPixels(height, false, true));
        float requested = options.ChatTextPixels(height, true);
        Assert.Equal((float)pixels, requested);
        foreach (bool compact in new[] { true, false })
        {
            var box = new HudRect(0, 0, 185, 165);
            var fit = ChatChrome.Fit(requested / ChatChrome.LogFontSize, compact, box, 1280, height);
            Assert.Equal(requested, fit.Frame * fit.Log * ChatChrome.LogFontSize, 3);
            Assert.True(fit.Frame * ChatChrome.PreferredWidth(ChatChrome.LogFontSize, compact) <= box.Width + 0.01f);
            Assert.True(fit.Frame * ChatChrome.LeastHeight <= box.Height);
        }
    }

    [Theory]
    [InlineData(DockSide.Left)]
    [InlineData(DockSide.Right)]
    public void AutomaticMapUsesItsFineSizeAndPreservesChatSpace(DockSide side)
    {
        var options = new PlayOptions();
        var metrics = options.HudMetricsAt(1920, 1080);
        foreach (int fine in new[] { 75, 100, 135 })
        {
            options.Sizes.Minimap = fine;
            float floating = MinimapLayout.FloatingSide(metrics, options.MinimapSizePercent);
            var dock = HudFrame.Docked(metrics, 0f, 180f, floating, side, keys: true);
            Assert.NotNull(dock);
            float nominal = MathF.Round(360f * fine / 100f);
            Assert.Equal(nominal, dock.Minimap.Height + dock.MapCut);
            // At 75% the Status minimum makes the pane wider than the nominal map.
            Assert.Equal(Math.Max(nominal, 323f), dock.Minimap.Width);
            var pane = dock.Of(HudModule.Pane).Body;
            Assert.Equal(pane.Width - 2 * MathF.Round(HudFrame.SectionPad * UiTokens.Unit(metrics)), dock.Minimap.Width);
            Assert.True(dock.Minimap.Left >= pane.Left && dock.Minimap.Right <= pane.Right);
            Assert.True(dock.Minimap.Top >= pane.Top && dock.Minimap.Bottom <= pane.Bottom);
            Assert.True(dock.Minimap.Height > 0f && pane.Bottom < dock.Status.Top && dock.Status.Bottom < dock.Chat.Top);
            Assert.True(dock.Chat.Height >= dock.Chat.Bottom - dock.Bar.Height / 2f - 1f);
        }
    }

    [Fact]
    public void LegacyAutomaticMapKeepsItsOldWidthUntilTheFineAdjustmentChanges()
    {
        var options = PlayOptions.Parse("options_version=11\nui_scale=125\nhud.layout=docked\n");
        var metrics = options.HudMetricsAt(1920, 1080);
        var old = HudFrame.Docked(new HudMetrics(1920, 1080, 1.25f), 0f, 180f, 200f);
        DockedLayout Layout() => HudFrame.Docked(metrics, 0f, 180f, 200f);
        Assert.True(options.Sizes.Legacy);
        Assert.Equal(old.Minimap.Width, Layout().Minimap.Width);
        options.Sizes.Minimap = 120;
        Assert.Equal(MathF.Round(old.Minimap.Width * 1.2f), Layout().Minimap.Width);
    }

    [Fact]
    public void HiddenChatReleasesThePaneWithoutOverwritingTheManualSplit()
    {
        var options = new PlayOptions();
        var hud = options.Hud;
        hud.PanelWidth = 620;
        hud.MapHeightPercent = 25;
        hud.ChatHeightPercent = 42;
        var metrics = options.HudMetricsAt(1920, 1080);
        DockedLayout Layout() => HudFrame.Docked(metrics, hud.PanelWidth, hud.DockedChatMinimumWidth, 200f,
            mapHeightPercent: hud.MapHeightPercent, chatHeightPercent: hud.ChatHeightPercent, showChat: hud.ShowChat);
        var first = Layout();
        Assert.Equal(620f, first.Bar.Width);
        Assert.Equal(454f, first.Chat.Height);
        options.Sizes.Minimap = 135;
        options.Sizes.Chat = 135;
        Assert.Equal(first.Minimap, Layout().Minimap);
        hud.ShowChat = false;
        var hidden = Layout();
        Assert.Equal(0f, hidden.Chat.Height);
        Assert.Equal(270f, hidden.Of(HudModule.Pane).Body.Height);
        Assert.True(HudFrame.DropLine(hidden, HudFrame.DropIndex(hidden, 1080), 2, 4).Width > 0f);
        hud.ShowChat = true;
        Assert.Equal(first.Chat, Layout().Chat);
        Assert.Equal((25, 42), (hud.MapHeightPercent, hud.ChatHeightPercent));
    }

    [Fact]
    public void RedockingATallMapOnlyReservesHalfTheBarWhenChatIsVisible()
    {
        var options = new PlayOptions();
        var metrics = options.HudMetricsAt(1920, 1080);
        var hud = options.Hud;
        hud.MapHeightPercent = 55;
        hud.PanesLocked = false;
        var arrangement = hud.Arrangement;
        hud.ShowChat = false;
        Assert.True(arrangement.PopOut(HudModule.Map));
        var candidate = arrangement.WithDocked(HudModule.Map);
        DockedLayout Layout(HudArrangement modules) => HudFrame.Docked(metrics, 0f, hud.DockedChatMinimumWidth, 200f,
            arrangement: modules, keys: true, mapHeightPercent: hud.MapHeightPercent, showChat: hud.ShowChat);

        var hidden = Layout(candidate);
        Assert.True(Layout(arrangement).Minimap.Width > 0f);
        Assert.Equal(0f, hidden.Chat.Height);
        Assert.True(hidden.Chat.Top > hidden.Bar.Height / 2f);
        Assert.Equal(594f, hidden.Of(HudModule.Pane).Body.Height);
        Assert.Null(HudFrame.DockRefusal(hidden, HudModule.Map, Layout(new HudArrangement()).MapCut, hud.ShowChat));
        Assert.NotNull(HudFrame.DockRefusal(hidden with { Minimap = default }, HudModule.Map, showChat: false));
        var overflow = hidden with { Chat = hidden.Chat with { Top = hidden.Bar.Bottom + 1f } };
        Assert.NotNull(HudFrame.DockRefusal(overflow, HudModule.Map, showChat: false));
        Assert.NotNull(HudFrame.DockRefusal(hidden with { MapCut = 10f }, HudModule.Actions, 0f, showChat: false));
        Assert.Null(HudFrame.DockRefusal(hidden with { MapCut = 10f }, HudModule.Actions, 10f, showChat: false));

        hud.ShowChat = true;
        var visible = Layout(candidate);
        Assert.True(visible.Chat.Height > 0f);
        Assert.NotNull(HudFrame.DockRefusal(visible, HudModule.Map, Layout(new HudArrangement()).MapCut, hud.ShowChat));
        hud.MapHeightPercent = 0;
        Assert.Null(HudFrame.DockRefusal(Layout(candidate), HudModule.Map, showChat: true));
    }

    [Fact]
    public void FloatingChatFitsWithoutChangingTheSavedSizeAndDockedChatKeepsItsHeightWithTheMapOff()
    {
        var large = (Width: 720f, Height: 390f);
        Assert.Equal(new HudRect(0, 0, 1000, 600), ChatPlace.Placed(default, 1000, 600, 2f, null, large));
        Assert.Equal(new HudRect(0, 0, 1440, 780), ChatPlace.Placed(default, 1920, 1080, 2f, null, large));
        var metrics = new PlayOptions().HudMetricsAt(1920, 1080);
        var dock = HudFrame.Docked(metrics, 0f, 180f, 0f, chatHeightPercent: 40);
        Assert.Equal(432f, dock.Chat.Height);
        Assert.True(dock.Status.Bottom < dock.Chat.Top);
    }

    [Fact]
    public void RecentLinesRespectGameplayVisibilityAndNeverDuplicateAnOpenLog()
    {
        Assert.True(ChatPlace.Recent(true, false, false, false));
        Assert.False(ChatPlace.Recent(false, false, false, false));
        Assert.False(ChatPlace.Recent(true, false, false, true));
        Assert.True(ChatPlace.Recent(false, true, false, false));
        Assert.False(ChatPlace.Recent(true, true, true, false));
        Assert.False(ChatPlace.Recent(true, false, true, false));
    }
}
