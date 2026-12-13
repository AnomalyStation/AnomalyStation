using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Client.Render;

namespace Anomaly.Server.Tests.Client.Play;

public class SettingsPreviewTests
{
    [Theory]
    [InlineData(720, 53, 14, 67, 60)]
    [InlineData(900, 67, 15, 84, 75)]
    [InlineData(1080, 80, 18, 101, 90)]
    [InlineData(1440, 107, 24, 101, 90)]
    [InlineData(2160, 160, 36, 101, 90)]
    public void ComparisonUsesTheOldCapsAndKeepsPreferences(int height, int slot, int text, int oldActions, int oldBar)
    {
        var options = new PlayOptions();
        string before = options.ToText();
        var example = new SettingsPreview { Height = height };
        var proposed = new SettingsPreviewLayout(options, example);
        Assert.Equal(slot, proposed.Wave.Box.Width);
        Assert.Equal(slot, proposed.Gauze.Box.Width);
        Assert.Equal(text, proposed.Sizes.Chat);
        Assert.True(proposed.WindowChat);
        Assert.Equal(text, proposed.ChatFont);
        Assert.True(proposed.ChatTabs.Bottom < proposed.ChatLine(0).Top);
        example.Compare125 = true;
        var old = new SettingsPreviewLayout(options, example);
        Assert.Equal(oldActions, old.Wave.Box.Width);
        Assert.Equal(oldBar, old.Gauze.Box.Width);
        Assert.False(old.WindowChat);
        Assert.True(old.Chat.Height > 0);
        Assert.Equal(Math.Min(18, height / 60), old.Sizes.Chat);
        Assert.Equal(before, options.ToText());
    }

    [Theory]
    [InlineData(true, false, 27)]
    [InlineData(false, false, 27)]
    [InlineData(true, true, 20)]
    [InlineData(false, true, 20)]
    public void UpstreamShowsThePassiveWindowAndMeasuresItsOwnFont(bool compact, bool legacy, int windowPixels)
    {
        var options = legacy ? PlayOptions.Parse("options_version=11\n") : new PlayOptions();
        options.CompactChat = compact;
        options.ChatScalePercent = 75;
        options.ChatLinesScalePercent = 80;
        var sample = new SettingsPreview();
        string before = options.ToText();
        var scene = new SettingsPreviewLayout(options, sample);
        Assert.True(scene.WindowChat && !scene.DockChat && !scene.Docked);
        Assert.Equal(windowPixels, scene.Sizes.Chat);
        Assert.Equal(windowPixels, scene.ChatFont);
        Assert.Equal(HudSizeReadout.For(options, sample.Height), scene.Sizes);
        Assert.NotEqual(HudSizeReadout.ChatPixels(options, sample.Height, docked: false), scene.ChatFont);
        Assert.Equal(default(HudRect), scene.ChatEntry);
        Assert.True(scene.Chat.Top < scene.ChatHeader.Top && scene.ChatHeader.Bottom < scene.ChatTabs.Top);
        Assert.True(scene.ChatTabs.Bottom < scene.ChatLine(0).Top && scene.ChatLine(2).Bottom < scene.Chat.Bottom);
        Assert.True(scene.Chat.Bottom < scene.Cells.Single(c => c.Id == "left").Box.Top);
        Assert.Equal((compact ? 20 : 22) * scene.ChatFrameScale, scene.ChatHeader.Height, 3);
        Assert.Equal(0.39f * sample.Width, scene.Chat.Width, 3);
        Assert.Equal(before, options.ToText());

        options.ChatLinesScalePercent = 25;
        Assert.Equal(windowPixels, new SettingsPreviewLayout(options, sample).ChatFont);
        options.Hud.ShowChat = false;
        var hidden = new SettingsPreviewLayout(options, sample);
        Assert.False(hidden.WindowChat || hidden.DockChat);
        Assert.Equal(default(HudRect), hidden.Chat);
        Assert.Equal(default(HudRect), hidden.ChatHeader);
        Assert.Equal(default(HudRect), hidden.ChatTabs);
    }

    [Fact]
    public void RestingChatFadesTheHeaderAndOnlyScalesItsBackgroundWithOpacity()
    {
        var options = new PlayOptions { ChatOpacityPercent = 0 };
        var scene = new SettingsPreviewLayout(options, new SettingsPreview());
        Assert.True(scene.WindowChat);
        Assert.Equal(0.35f, scene.ChatChromeAlpha);
        Assert.Equal(0f, scene.ChatBackingAlpha);
        Assert.Equal(0f, scene.SelectedChatTabAlpha);

        options.ChatOpacityPercent = 50;
        Assert.Equal(0.175f, scene.ChatBackingAlpha, 5);
        Assert.Equal(0.021f, scene.SelectedChatTabAlpha, 5);
        options.ChatOpacityPercent = 100;
        Assert.Equal(0.35f, scene.ChatChromeAlpha);
        Assert.Equal(0.35f, scene.ChatBackingAlpha);
        Assert.Equal(0.042f, scene.SelectedChatTabAlpha, 5);
    }

    [Fact]
    public void LargeFloatingTextShowsFewerWholeLinesAndKeepsTheActualSampleSize()
    {
        var options = new PlayOptions { ChatScalePercent = PlayOptions.MaxWindowScale };
        options.Sizes.Overall = 125;
        options.Sizes.Chat = 135;
        var scene = new SettingsPreviewLayout(options, new SettingsPreview());
        Assert.Equal(182, scene.Sizes.Chat);
        Assert.Equal(scene.Sizes.Chat, scene.ChatFont);
        Assert.Equal(default(HudRect), scene.ChatLine(0));
        Assert.True(scene.ChatLine(2).Top >= scene.ChatTabs.Bottom);
        Assert.True(scene.ChatLine(2).Bottom < scene.Chat.Bottom);

        options.Sizes.Overall = HudSizes.MaxOverall;
        options.Sizes.Chat = HudSizes.MaxChat;
        scene = new SettingsPreviewLayout(options, new SettingsPreview());
        Assert.Equal(324, scene.Sizes.Chat);
        Assert.Equal(scene.Sizes.Chat, scene.ChatFont);
        Assert.Equal(default(HudRect), scene.ChatLine(0));
    }

    [Fact]
    public void UnfittedSamplesTrackIconsOnceEvenWhenTheRowsAreHidden()
    {
        var options = new PlayOptions();
        options.Hud.ActionBar = options.Hud.UpstreamEquipment = options.Hud.ShowChat = false;
        options.Sizes.Overall = 125;
        options.Sizes.Inventory = 75;
        options.Sizes.Actions = 125;
        options.Sizes.Chat = 125;
        options.Sizes.SetIconPercent("a1", 75);
        options.Sizes.SetIconPercent("g4", 125);
        var example = new SettingsPreview();
        var proposed = new SettingsPreviewLayout(options, example);
        Assert.Equal(94f, proposed.Wave.Box.Width);
        Assert.Equal(94f, proposed.Gauze.Box.Width);
        Assert.Equal(28, proposed.Sizes.Chat);
        Assert.DoesNotContain(proposed.Cells, c => c.Id is "a1" or "g4");
        Assert.Equal(0f, proposed.Chat.Height);
        example.Compare125 = true;
        var old = new SettingsPreviewLayout(options, example);
        Assert.Equal(101f, old.Wave.Box.Width);
        Assert.Equal(90f, old.Gauze.Box.Width);
        Assert.Equal(18, old.Sizes.Chat);
        Assert.Equal(75, options.Sizes.IconPercent("a1"));
    }

    [Fact]
    public void ExistingAdvancedValuesDifferFromTheStockEstimate()
    {
        var options = PlayOptions.Parse("options_version=11\nhud_bar_scale=100\nhud_actions_scale=75\nminimap_size=125\n");
        var example = new SettingsPreview { Height = 1440 };
        var layout = new SettingsPreviewLayout(options, example);
        Assert.Equal(54f, layout.Wave.Box.Width);
        Assert.Equal(72f, layout.Gauze.Box.Width);
        Assert.Equal(500f, layout.Map.Width);
        example.Compare125 = true;
        Assert.Equal(200f, new SettingsPreviewLayout(options, example).Map.Width);
        Assert.True(options.Sizes.Legacy);
    }

    [Fact]
    public void BothPreviewsShowOnlySixEquipmentBindingsAndKeepPocketInspection()
    {
        var options = new PlayOptions();
        options.Bindings.Set(PlayAction.ActionButton2, "Ctrl_MouseMiddle");
        options.Bindings.Set(PlayAction.SlotLeftPocket, "Alt_K");
        options.Bindings.Set(PlayAction.SlotId, "F7");
        options.Bindings.Unbind(PlayAction.SlotSuitStorage);
        options.Hud.ShowKeyLabels = false;
        string before = options.ToText();
        foreach (bool compare in new[] { false, true })
        {
            var scene = new SettingsPreviewLayout(options, new SettingsPreview { Compare125 = compare });
            Assert.Equal("Action 2 · Wave · Ctrl+MMB", scene.Wave.Hint);
            Assert.Equal("Alt+K", scene.Gauze.Binding);
            Assert.Equal("F7", scene.Cells.Single(c => c.Id == "g1").Binding);
            Assert.Equal("Unbound", scene.Cells.Single(c => c.Id == "g0").Binding);
            Assert.Equal("Worn belt", scene.Cells.Single(c => c.Id == "g2").Name);
            var pocket = scene.Cells.Single(c => c.Id == "g4");
            Assert.True(pocket.Inspect);
            Assert.Equal("Left pocket · Gauze · Alt+K", pocket.Hint);
            Assert.Equal(new[] { "pocket", "gauze_3" }, pocket.Layers);
            Assert.Equal(pocket.Id, scene.At(pocket.Box.Left + 1, pocket.Box.Top + 1)?.Id);
            Assert.Equal(8, scene.Cells.Count(c => c.Inspect));
        }
        Assert.Equal(before, options.ToText());
    }

    [Theory]
    [InlineData(HudLayoutKind.Upstream, DockSide.Right)]
    [InlineData(HudLayoutKind.Docked, DockSide.Right)]
    [InlineData(HudLayoutKind.Docked, DockSide.Left)]
    public void BothHandsAndTheBagAreReachableWithLargeEquipment(HudLayoutKind layout, DockSide side)
    {
        var options = new PlayOptions();
        options.Hud.Layout = layout;
        options.Hud.BarSide = side;
        options.Hud.ActionRow = true;
        options.Hud.WornTab = options.Hud.DockWornTab = false;
        options.Hud.Hands = options.Hud.DockHands = HandsArrangement.Together;
        options.Sizes.Overall = 125;
        options.Sizes.Inventory = options.Sizes.Actions = options.Sizes.Minimap = 135;
        foreach (var icon in HudSizes.Icons)
            options.Sizes.SetIconPercent(icon.Id, 125);
        var example = new SettingsPreview { Height = 720 };
        example.TryHeadset();
        var scene = new SettingsPreviewLayout(options, example);
        Assert.Equal(6, scene.Cells.Count(c => c.Id.Length == 2 && c.Id[0] == 'g' && char.IsDigit(c.Id[1])));
        Assert.Contains(scene.Cells, c => c.Headset);
        Assert.Contains(scene.Cells, c => c.Id == "a8");
        Assert.True(scene.Cells.Single(c => c.Id == "g3").Box.Right <= scene.Cells.Single(c => c.Id == "left").Box.Left);
        var pocket = scene.Cells.Single(c => c.Id == "g4");
        Assert.Equal(scene.FittedInventory, pocket.Box.Width < scene.Gauze.Box.Width * 0.99f);
        Assert.True(scene.Cells.Single(c => c.Id == "right").Box.Right <= pocket.Box.Left);
        foreach (var cell in scene.Cells)
        {
            HudRect r = cell.Box;
            Assert.True(r.Width > 0 && r.Height > 0 && r.Left >= 0 && r.Top >= 0 && r.Right <= example.Width && r.Bottom <= example.Height,
                $"{cell.Id} {r}");
            Assert.Equal(cell.Id, scene.At(r.Left + r.Width / 2, r.Top + r.Height / 2)?.Id);
        }
        Assert.False(options.Hud.WornTabShown);
        example.ToggleBag();
        Assert.DoesNotContain(new SettingsPreviewLayout(options, example).Cells, c => c.Headset || c.Id == "wear");
    }

    [Fact]
    public void HandPlacementAndStorageFollowTheSelectedLayout()
    {
        var options = new PlayOptions();
        var example = new SettingsPreview();
        options.Hud.Hands = HandsArrangement.Together;
        options.Hud.DockHands = HandsArrangement.Split;
        string[] Row() => new SettingsPreviewLayout(options, example).Cells
            .Where(c => c.Inspect).OrderBy(c => c.Box.Left).Select(c => c.Id).ToArray();
        Assert.Equal(new[] { "g0", "g1", "g2", "g3", "left", "right", "g4", "g5" }, Row());
        options.Hud.Layout = HudLayoutKind.Docked;
        Assert.Equal(new[] { "left", "g0", "g1", "g2", "g3", "g4", "g5", "right" }, Row());
    }

    [Fact]
    public void DockAndUpstreamKeepTheirOwnSwitchesAndMapZoomStaysLocal()
    {
        var options = new PlayOptions();
        options.Hud.ShowStatusShortcuts = false;
        options.Hud.KeyButtons = true;
        options.Hud.KeyButtonsHidden.Add(TgKeyButton.Drop);
        options.Hud.ActionRow = false;
        var example = new SettingsPreview();
        var floating = new SettingsPreviewLayout(options, example);
        Assert.DoesNotContain(floating.Cells, c => c.Id is "pull" or "a5");
        Assert.Equal(200f, floating.Map.Width);
        options.Hud.Layout = HudLayoutKind.Docked;
        var dock = new SettingsPreviewLayout(options, example);
        Assert.Contains(dock.Cells, c => c.Id == "pull");
        Assert.DoesNotContain(dock.Cells, c => c.Id == "drop");
        Assert.Equal(360f, dock.Map.Width);
        options.Hud.KeyButtons = false;
        var hidden = new SettingsPreviewLayout(options, example);
        Assert.DoesNotContain(hidden.Cells, c => c.Id == "pull");
        Assert.Contains(hidden.Cells, c => c.Name == "Floor changer");
        options.Hud.KeyButtonsHidden.Add(TgKeyButton.FloorChanger);
        Assert.DoesNotContain(new SettingsPreviewLayout(options, example).Cells, c => c.Name == "Floor changer");
        example.StepZoom(1);
        Assert.Equal(300, example.Zoom);
        Assert.Equal(200, options.MinimapZoomPercent);
        Assert.Equal(360f, new SettingsPreviewLayout(options, example).Map.Width);
        options.Minimap = false;
        Assert.Equal(0f, new SettingsPreviewLayout(options, example).Map.Width);
    }

    [Fact]
    public void CaptainAccessAndCycleAreIndependentAndLocal()
    {
        var first = new SettingsPreview();
        var second = new SettingsPreview();
        Assert.Equal(7, SettingsPreview.Captain.Length);
        Assert.All(SettingsPreview.Captain, c =>
        {
            Assert.True(first.RadioOn(c.Prefix));
            Assert.True(first.InCycle(c.Prefix));
        });
        first.SetRadio(":c ", false);
        first.SetCycle(":s ", false);
        Assert.True(first.InCycle(":c "));
        Assert.True(first.RadioOn(":s "));
        first.NextChannel();
        Assert.Equal("Engineering", first.Channel);
        first.SetRadio(":e ", false);
        Assert.Equal(SayChannels.Radio, first.Channel);
        first.SetRadio(":c ", true);
        first.NextChannel();
        Assert.Equal("Command", first.Channel);
        first.SetCycle(":c ", false);
        Assert.Equal(SayChannels.Radio, first.Channel);
        foreach (var (prefix, _) in SettingsPreview.Captain)
            first.SetRadio(prefix, false);
        first.NextChannel();
        Assert.Equal(SayChannels.Me, first.Channel);
        Assert.True(second.RadioOn(":c "));
        Assert.True(second.InCycle(":s "));
        Assert.Equal(SayChannels.Radio, second.Channel);
    }

    [Theory]
    [InlineData(DockSide.Left, true, false)]
    [InlineData(DockSide.Right, true, false)]
    [InlineData(DockSide.Left, false, false)]
    [InlineData(DockSide.Right, false, false)]
    [InlineData(DockSide.Left, false, true)]
    [InlineData(DockSide.Right, false, true)]
    public void LargeDockFitsChatBetweenItsHeaderAndEntryWithoutChangingSamples(DockSide side, bool legacy, bool tuned)
    {
        PlayOptions options = legacy ? PlayOptions.Parse("options_version=11\n")
            : tuned ? PlayOptions.Parse("options_version=12\nsizes.legacy=false\nsizes.minimap=110\n") : new PlayOptions();
        options.UiScalePercent = legacy ? 150 : 225;
        options.Hud.Layout = HudLayoutKind.Docked;
        options.Hud.BarSide = side;
        options.Hud.ShowChat = options.Hud.KeyButtons = true;
        options.Sizes.Minimap = 110;
        foreach (var icon in HudSizes.Icons)
            options.Sizes.SetIconPercent(icon.Id, 125);

        var scene = new SettingsPreviewLayout(options, new SettingsPreview());
        Assert.Equal(1.5f, scene.Unit);
        Assert.Equal(side == DockSide.Left, scene.West);
        Assert.Equal(legacy ? 126f : tuned ? 120f : 150f, scene.Wave.Box.Width);
        Assert.Equal(legacy ? 113f : tuned ? 120f : 150f, scene.Gauze.Box.Width);
        Assert.Equal(legacy ? 19 : 27, scene.Sizes.Chat);
        Assert.Equal(scene.Sizes.Chat, scene.ChatFont);
        Assert.Equal(594, scene.Sizes.Minimap);
        Assert.Equal(48f, scene.HeaderHeight);
        Assert.Equal(54f, scene.ChatEntry.Height);
        CheckDockedChat(scene);

        options.Hud.ShowChat = false;
        var noChat = new SettingsPreviewLayout(options, new SettingsPreview());
        Assert.Equal(0f, noChat.Chat.Height);
        Assert.Equal(0f, noChat.ChatEntry.Height);
        Assert.Equal(0f, noChat.ChatLine(0).Height);
        Assert.True(scene.Map.Height < noChat.Map.Height);
        Assert.Equal(scene.Sizes, noChat.Sizes);
    }

    [Fact]
    public void ExtremeLegacyTextCanFitTheSceneWhileTheCardShowsTheFullSize()
    {
        var options = PlayOptions.Parse("options_version=11\nui_scale=300\nhud.chat_text=24\n");
        options.Hud.Layout = HudLayoutKind.Docked;
        options.Sizes.Overall = 125;
        options.Sizes.Chat = options.Sizes.Minimap = 135;
        foreach (var icon in HudSizes.Icons)
            options.Sizes.SetIconPercent(icon.Id, 125);
        var scene = new SettingsPreviewLayout(options, new SettingsPreview { Height = 720 });
        Assert.Equal(65, scene.Sizes.Chat);
        Assert.InRange(scene.ChatFont, 11, scene.Sizes.Chat - 1);
        CheckDockedChat(scene);
    }

    [Theory]
    [InlineData(DockSide.Left, false, 36)]
    [InlineData(DockSide.Right, false, 36)]
    [InlineData(DockSide.Left, true, 26)]
    [InlineData(DockSide.Right, true, 26)]
    public void FloatingChatUsesWindowTextAndFreesTheDock(DockSide side, bool legacy, int pixels)
    {
        var options = legacy ? PlayOptions.Parse("options_version=11\n") : new PlayOptions();
        options.UiScalePercent = legacy ? 150 : 225;
        options.ChatScalePercent = 100;
        options.Hud.Layout = HudLayoutKind.Docked;
        options.Hud.BarSide = side;
        options.Hud.ShowChat = options.Hud.KeyButtons = true;
        options.Sizes.Minimap = 110;
        foreach (var icon in HudSizes.Icons)
            options.Sizes.SetIconPercent(icon.Id, 125);
        var sample = new SettingsPreview();
        var dock = new SettingsPreviewLayout(options, sample);
        Assert.True(dock.DockChat);
        Assert.False(dock.WindowChat);
        CheckDockedChat(dock);

        options.Hud.FloatChat = true;
        string before = options.ToText();
        var window = new SettingsPreviewLayout(options, sample);
        Assert.True(window.Docked && window.WindowChat && !window.DockChat);
        Assert.Equal(pixels, window.Sizes.Chat);
        Assert.Equal(pixels, window.ChatFont);
        Assert.Equal(default(HudRect), window.ChatEntry);
        Assert.Equal(0.39f * sample.Width, window.Chat.Width, 3);
        Assert.True(window.Chat.Left >= window.World.Left && window.Chat.Right <= window.World.Right);
        Assert.True(window.Chat.Bottom < window.Cells.Single(c => c.Id == "left").Box.Top);
        Assert.True(window.Map.Height > dock.Map.Height);
        Assert.True(window.Status.Bottom < window.Rail.Bottom);
        Assert.True(window.Chat.Top < window.ChatHeader.Top && window.ChatHeader.Bottom < window.ChatTabs.Top);
        float previous = window.ChatTabs.Bottom;
        for (int i = 0; i < 3; ++i)
        {
            var line = window.ChatLine(i);
            Assert.True(line.Top >= previous - 0.001f && line.Bottom < window.Chat.Bottom);
            Assert.True(line.Height >= pixels && line.Left >= window.Chat.Left && line.Right <= window.Chat.Right);
            previous = line.Bottom;
        }
        var old = new SettingsPreviewLayout(options, new SettingsPreview { Compare125 = true });
        Assert.Equal(13, old.Sizes.Chat);
        Assert.True(old.WindowChat);
        Assert.Equal(before, options.ToText());

        options.Hud.ShowChat = false;
        var hidden = new SettingsPreviewLayout(options, sample);
        Assert.False(hidden.WindowChat || hidden.DockChat);
        Assert.Equal(default(HudRect), hidden.Chat);
        Assert.Equal(default(HudRect), hidden.ChatLine(0));
        Assert.Equal(window.Map, hidden.Map);
        Assert.Equal(window.Status, hidden.Status);
        options.Hud.FloatChat = false;
        options.Hud.ShowChat = true;
        Assert.Equal(dock.Chat, new SettingsPreviewLayout(options, sample).Chat);
    }

    private static void CheckDockedChat(SettingsPreviewLayout scene)
    {
        Assert.True(scene.Map.Height > 0 && scene.Map.Height == scene.Map.Width);
        Assert.True(scene.Map.Bottom < scene.Status.Top && scene.Status.Bottom < scene.Chat.Top);
        Assert.Equal(scene.Rail.Bottom, scene.ChatEntry.Bottom, 3);
        float previous = scene.Chat.Top + scene.HeaderHeight;
        for (int i = 0; i < 3; ++i)
        {
            HudRect line = scene.ChatLine(i);
            Assert.True(line.Top >= previous - 0.001f && line.Bottom < scene.ChatEntry.Top);
            Assert.True(line.Left >= scene.Chat.Left && line.Right <= scene.Chat.Right);
            Assert.True(line.Height >= scene.ChatFont && scene.ChatFont >= 11);
            previous = line.Bottom;
        }
    }

    [Fact]
    public void LobbyPictureIsCroppedAtTheCenterWithoutChangingAspect()
    {
        Assert.Equal(new HudRect(40, 0, 80, 90), SettingsPreviewDeck.Cover(160, 90, new HudRect(80, 0, 160, 180)));
        Assert.Equal(new HudRect(0, 30, 160, 30), SettingsPreviewDeck.Cover(160, 90, new HudRect(0, 0, 320, 60)));
        Assert.Equal(new HudRect(0, 0, 160, 90), SettingsPreviewDeck.Cover(160, 90, new HudRect(0, 0, 320, 180)));
        Assert.Equal(default(HudRect), SettingsPreviewDeck.Cover(160, 90, default));
    }

    private static MinimapMessage Level()
    {
        var map = new MinimapMessage { Z = 3, MinX = 10, MinY = 20, Width = 4, Height = 3 };
        map.Colours.Add(0x5B97BCFF);
        map.PixelRuns.Add(new TurfRun(12, 1));
        map.AreaNames.Add("Engineering");
        map.AreaCodes.Add("ENG");
        map.AreaRuns.Add(new TurfRun(12, 1));
        return map;
    }

    [Fact]
    public void PreviewRejectsHiddenMissingEmptyAndStaleLevels()
    {
        var map = Level();
        Assert.True(SettingsPreviewDeck.Available(map, 3, true, 11, 21, 0));
        Assert.False(SettingsPreviewDeck.Available(null, 3, true, 11, 21, 0));
        Assert.False(SettingsPreviewDeck.Available(map, 3, false, 11, 21, 0));
        Assert.False(SettingsPreviewDeck.Available(map, 0, true, 11, 21, 0));
        Assert.False(SettingsPreviewDeck.Available(map, 4, true, 11, 21, 0));
        Assert.False(SettingsPreviewDeck.Available(map, 3, true, 11, 21, float.NaN));
        Assert.False(SettingsPreviewDeck.Available(map, 3, true, 14, 21, 0));
        map.PixelRuns.Clear();
        Assert.False(SettingsPreviewDeck.Available(map, 3, true, 11, 21, 0));
        Assert.Equal(default(SettingsPreviewDeck), SettingsPreviewDeck.Project(null, 11, 21, new HudRect(0, 0, 40, 40), 2));
    }

    [Fact]
    public void CurrentLevelUsesNorthUpPixelCentersAndClipsTheOriginalTextureAtBothZooms()
    {
        var level = new MinimapLayout(Level());
        var whole = SettingsPreviewDeck.Project(level.Map, 11, 21, new HudRect(100, 50, 16, 12), 2);
        Assert.Equal(new HudRect(0, 0, 4, 3), whole.Source);
        Assert.Equal(new HudRect(105, 53, 8, 6), whole.Destination);
        Assert.Equal((108f, 56f), whole.ToPanel(11, 21));
        Assert.Equal((110f, 54f), whole.ToPanel(12, 22));
        var label = Assert.Single(level.Visible(2, _ => 6, 4));
        Assert.Equal((108f, 56f), whole.ToPanel(label.X, label.Y));

        var panel = new HudRect(20, 30, 8, 6);
        var cropped = SettingsPreviewDeck.Project(level.Map, 11, 21, panel, 4);
        Assert.Equal(panel, cropped.Destination);
        Assert.Equal(new HudRect(0.5f, 0.75f, 2, 1.5f), cropped.Source);
        var corner = SettingsPreviewDeck.Project(level.Map, 10, 22, panel, 4);
        Assert.Equal(new HudRect(22, 31, 6, 5), corner.Destination);
        Assert.Equal(new HudRect(0, 0, 1.5f, 1.25f), corner.Source);
    }

    [Theory]
    [InlineData(320, 112, 220, true)]
    [InlineData(400, 112, 220, false)]
    [InlineData(570, 170, 340, false)]
    [InlineData(570, 205, 380, true)]
    public void ToolbarKeepsBothThemedControlGroupsInsideThePreview(int width, int choices, int tools, bool stacked)
    {
        var (left, right) = SettingsPreview.Toolbar(width, choices, 38, tools, 41);
        Assert.True(left.Width >= choices && right.Width >= tools);
        Assert.True(left.Height >= 38 && right.Height >= 41);
        Assert.True(left.Left >= 0 && left.Right <= width && right.Left >= 0 && right.Right <= width);
        Assert.Equal(stacked, left.Bottom < right.Top);
        Assert.True(stacked || left.Right < right.Left);
        Assert.True(SettingsPreview.MonitorHeight(width, 118 - right.Bottom - 6) > 0);
    }

    [Theory]
    [InlineData(3230, 1220)]
    [InlineData(1615, 420)]
    [InlineData(280, 620)]
    [InlineData(320, 118)]
    public void MonitorFitsTheEntireHudAboveTheSampleScroller(int width, int available)
    {
        float height = SettingsPreview.MonitorHeight(width, available);
        Assert.True(height > 0 && height < available);
        foreach (int resolution in SettingsPreview.Heights)
        {
            var sample = new SettingsPreview { Height = resolution };
            var fit = sample.Fit(width, height);
            Assert.True(fit.Left >= -0.001f && fit.Top >= -0.001f);
            Assert.True(fit.Right <= width + 0.001f && fit.Bottom <= height + 0.001f);
            Assert.Equal(16f / 9, fit.Width / fit.Height, 4);
            Assert.Equal(width / 2f, fit.Left + fit.Width / 2, 3);
            foreach (var mode in new[] { HudLayoutKind.Upstream, HudLayoutKind.Docked })
            {
                var options = new PlayOptions();
                options.Hud.Layout = mode;
                options.Hud.ActionRow = true;
                var cells = new SettingsPreviewLayout(options, sample).Cells;
                foreach (var id in new[] { "a0", "a8", "left", "right" })
                {
                    var box = cells.Single(c => c.Id == id).Box;
                    Assert.True(fit.Top + box.Top * fit.Height / resolution >= 0);
                    Assert.True(fit.Top + box.Bottom * fit.Height / resolution <= height);
                }
            }
        }
    }

    [Theory]
    [InlineData(HudLayoutKind.Upstream)]
    [InlineData(HudLayoutKind.Docked)]
    public void EmptySlotsSwitchAddsFourThemedFramesWithActualKeysAndHover(HudLayoutKind mode)
    {
        var options = new PlayOptions();
        options.Hud.Layout = mode;
        options.Bindings.Set(PlayAction.ActionButton9, "Shift_K");
        var sample = new SettingsPreview();
        PreviewCell[] Actions(SettingsPreviewLayout view) => view.Cells.Where(c => c.Id.Length == 2 && c.Id[0] == 'a').ToArray();
        options.Hud.ActionRow = false;
        var occupied = Actions(new SettingsPreviewLayout(options, sample));
        Assert.Equal(5, occupied.Length);
        Assert.All(occupied, cell => Assert.True(cell.Text != null || cell.Layers.Length > 1));
        options.Hud.ActionRow = true;
        var scene = new SettingsPreviewLayout(options, sample);
        var actions = Actions(scene);
        Assert.Equal(9, actions.Length);
        foreach (var slot in actions.Skip(5))
        {
            Assert.Equal("template", Assert.Single(slot.Layers));
            Assert.Null(slot.Text);
            Assert.Equal(slot.Id, scene.At(slot.Box.Left + slot.Box.Width / 2, slot.Box.Top + slot.Box.Height / 2)?.Id);
        }
        Assert.Equal("Shift+K", actions[8].KeyLabel(true));
        Assert.Null(actions[8].KeyLabel(false));
        Assert.Equal("Action 9 · Empty · Shift+K", actions[8].Hint);
        options.Hud.ActionRow = false;
        Assert.Equal(5, Actions(new SettingsPreviewLayout(options, sample)).Length);
        options.Hud.ActionBar = false;
        Assert.Empty(Actions(new SettingsPreviewLayout(options, sample)));
    }

    [Fact]
    public void DockedSs14DistinguishesPlainActionsAndKeypadEquipment()
    {
        var options = new PlayOptions();
        options.LoadControlPreset(ControlPreset.Ss14);
        options.Hud.Layout = HudLayoutKind.Docked;
        options.Hud.DockEquipment = true;
        options.Hud.ActionBar = options.Hud.ActionRow = true;
        var sample = new SettingsPreview();
        var view = new SettingsPreviewLayout(options, sample);
        void Check(string id, string key)
        {
            var cell = view.Cells.Single(c => c.Id == id);
            Assert.Equal(key, cell.KeyLabel(true));
            Assert.Null(cell.KeyLabel(false));
            Assert.EndsWith(" · " + key, cell.Hint);
        }
        for (int n = 0; n < 9; ++n)
            Check($"a{n}", $"{n + 1}");
        Assert.Equal("Num 5", view.Gauze.KeyLabel(true));
        for (int n = 0; n < 6; ++n)
            Check($"g{n}", $"Num {n + 1}");
        options.Bindings.Set(PlayAction.SlotId, "Ctrl_L");
        view = new SettingsPreviewLayout(options, sample);
        Check("g1", "Ctrl+L");
    }

    [Theory]
    [InlineData(75, 13)]
    [InlineData(100, 18)]
    [InlineData(135, 24)]
    [InlineData(175, 31)]
    public void HudLabelsScaleOnceAndKeepCompleteNumberKeysInsideUnchangedSlots(int percent, int expected)
    {
        var options = new PlayOptions();
        options.LoadControlPreset(ControlPreset.Ss14);
        options.Hud.Layout = HudLayoutKind.Docked;
        options.Hud.ShowKeyLabels = true;
        var sample = new SettingsPreview();
        var baseline = new SettingsPreviewLayout(options, sample);
        options.Sizes.HudLabels = percent;
        options.Sizes.MenuText = 135;
        var view = new SettingsPreviewLayout(options, sample);
        Assert.Equal(baseline.Sizes, view.Sizes);
        Assert.Equal(baseline.Cells.Select(c => c.Box), view.Cells.Select(c => c.Box));
        Assert.Equal(expected, view.LabelPixels(80 * 0.22f));
        static float Width(string text, int size) => text.Length * size * 0.6f;
        static float Height(int size) => size * 1.3f;
        void Check(PreviewCell cell, string key, int max)
        {
            var (label, pixels) = view.KeyCap(cell, cell.Box.Width, Width, Height);
            Assert.Equal(key, label);
            Assert.Equal(Math.Min(expected, max), pixels);
            Assert.True(Width(label, pixels) <= cell.Box.Width * 0.83f && Height(pixels) < cell.Box.Height);
            Assert.EndsWith(" · " + key, cell.Hint);
        }
        Check(view.Wave, "2", 25);
        Check(view.Gauze, "Num 5", 22);
        Check(view.Cells.Single(c => c.Id == "g0"), "Num 1", 22);
        options.Hud.ShowKeyLabels = false;
        Assert.Null(view.KeyCap(view.Wave, 64, Width, Height).Label);
        sample.Compare125 = true;
        Assert.Equal(14, new SettingsPreviewLayout(options, sample).LabelPixels(64 * 0.22f));
    }

    [RealIconsFact]
    public void EveryIllustratedLayerExistsInTheConvertedGameArt()
    {
        var library = RealIcons.NewLibrary();
        var options = new PlayOptions();
        var example = new SettingsPreview();
        example.TryHeadset();
        var layers = new HashSet<string> { "toggle" };
        foreach (var layout in new[] { HudLayoutKind.Upstream, HudLayoutKind.Docked })
        {
            options.Hud.Layout = layout;
            var scene = new SettingsPreviewLayout(options, example);
            layers.UnionWith(scene.Cells.SelectMany(c => c.Layers));
        }
        Assert.Contains("com_headset", layers);
        Assert.Contains("gauze_3", layers);
        Assert.Contains("flashlight", layers);
        Assert.Equal(2, PreviewSprite.For("flashlight", UiTheme.GraphiteEmber).Direction);
        foreach (UiTheme theme in Enum.GetValues<UiTheme>())
        foreach (string layer in layers)
        {
            var sprite = PreviewSprite.For(layer, theme);
            Assert.True(library.TryGetIcon(sprite.Sheet, out var sheet), sprite.Sheet);
            Assert.True(sheet.TryGetState(layer, out var state), $"{sprite.Sheet} {layer}");
            Assert.InRange(sprite.Direction, 0, state.Dirs - 1);
            Assert.True(state.Get(sprite.Direction, 0).Width > 0);
        }
    }
}
