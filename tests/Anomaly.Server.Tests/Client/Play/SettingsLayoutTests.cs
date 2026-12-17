using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

public class SettingsLayoutTests
{
    [Fact]
    public void FreshWindowIsCentredWithoutSavingPlacement()
    {
        var options = new PlayOptions();
        var frame = SettingsLayout.Window(options, 1280, 720);
        Assert.Equal(1203.2f, frame.Width, 2);
        Assert.Equal(676.8f, frame.Height, 2);
        Assert.Equal(38.4f, frame.X, 2);
        Assert.Equal(21.6f, frame.Y, 2);
        Assert.Empty(options.WindowPositions);
        Assert.Empty(options.WindowSizes);
    }

    [Fact]
    public void WideFreshWindowsAreBoundedInLogicalPixelsButManualResizesAreKept()
    {
        var options = new PlayOptions();
        Assert.Equal((970f, 245f, 1500f, 950f, 1f), SettingsLayout.Window(options, 3440, 1440));
        Assert.Equal((420f, 130f, 1500f, 950f, 2f), SettingsLayout.Window(options, 3840, 2160, 2));
        Assert.Empty(options.WindowSizes);
        options.WindowScreen = (3440, 1440);
        options.WindowSizes["settings"] = (3300, 1260);
        Assert.Equal((70f, 90f, 3300f, 1260f, 1f), SettingsLayout.Window(options, 3440, 1440));
    }

    [Theory]
    [InlineData(340, 0, 0)]
    [InlineData(742, 0, 0)]
    [InlineData(960, 0, 0)]
    [InlineData(961, 0, 1)]
    [InlineData(1602, 321, 321)]
    [InlineData(3221, 1130, 1131)]
    public void ContentIsCentredWithinItsCurrentPane(int width, int left, int right)
    {
        Assert.Equal((left, right), SettingsLayout.PageInsets(width));
        Assert.Equal(Math.Min(width, 960), width - left - right);
    }

    [Fact]
    public void OldPositionAloneCannotHideTheCloseButtonOrGrip()
    {
        var options = new PlayOptions { WindowScreen = (1280, 720) };
        options.WindowPositions["settings"] = (600, 90);
        var frame = SettingsLayout.Window(options, 1280, 720);
        Assert.Equal(76.8f, frame.X, 2);
        Assert.Equal(43.2f, frame.Y, 2);
        Assert.Equal(1280f, frame.X + frame.Width * frame.Scale, 2);
        Assert.Equal(720f, frame.Y + frame.Height * frame.Scale, 2);
        Assert.Equal((600, 90), options.WindowPositions["settings"]);
        Assert.Empty(options.WindowSizes);
    }

    [Fact]
    public void SizeAloneIsCentredAtItsSavedScreenShare()
    {
        var options = new PlayOptions { WindowScreen = (1280, 720) };
        options.WindowSizes["settings"] = (600, 620);
        var frame = SettingsLayout.Window(options, 1920, 1080);
        Assert.Equal((510f, 75f, 900f, 930f, 1f), frame);
        Assert.Empty(options.WindowPositions);
        Assert.Equal((600, 620), options.WindowSizes["settings"]);
    }

    [Fact]
    public void PairedValuesAreKeptWhenTheyFitAndRestoredAfterANarrowViewport()
    {
        var options = new PlayOptions { WindowScreen = (1280, 720) };
        options.WindowPositions["settings"] = (600, 90);
        options.WindowSizes["settings"] = (600, 620);
        var original = SettingsLayout.Window(options, 1280, 720);
        Assert.Equal((600f, 90f, 600f, 620f, 1f), original);
        var narrow = SettingsLayout.Window(options, 480, 360);
        Assert.Equal((140f, 45f, 340f, 310f, 1f), narrow);
        Assert.False(SettingsLayout.For((int)narrow.Width, true, false).Split);
        Assert.Equal(original, SettingsLayout.Window(options, 1280, 720));
        Assert.Equal((1280, 720), options.WindowScreen);
        Assert.Equal((600, 90), options.WindowPositions["settings"]);
        Assert.Equal((600, 620), options.WindowSizes["settings"]);
    }

    [Fact]
    public void ScaledAndOversizedWindowsFitWithoutOverwritingTheSavedSize()
    {
        var options = new PlayOptions { WindowScreen = (1280, 720) };
        options.WindowPositions["settings"] = (-200, 90);
        options.WindowSizes["settings"] = (1900, 1100); // (the size seen on the screen, larger than it)
        var frame = SettingsLayout.Window(options, 1280, 720, 1.5f);
        Assert.Equal(0f, frame.X, 2);
        Assert.Equal(0f, frame.Y, 2);
        Assert.Equal(1280f, frame.Width * frame.Scale, 2);
        Assert.Equal(720f, frame.Height * frame.Scale, 2);
        var tiny = SettingsLayout.Window(options, 320, 240);
        Assert.Equal(0.8f, tiny.Scale, 2);
        Assert.True(tiny.Width * tiny.Scale + tiny.X <= 320);
        Assert.True(tiny.Height * tiny.Scale + tiny.Y <= 240);
        Assert.Equal((1900, 1100), options.WindowSizes["settings"]);
    }

    [Fact]
    public void TheSavedSizeIsTheOneSeenOnTheScreenAtEveryScale()
    {
        var options = new PlayOptions { WindowScreen = (1920, 1080) };
        options.WindowSizes["settings"] = (1133, 851);
        var small = SettingsLayout.Window(options, 1920, 1080, 0.9f);
        var large = SettingsLayout.Window(options, 3840, 2160, 1.8f);
        Assert.Equal(1133f, small.Width * small.Scale, 1);
        Assert.Equal(2266f, large.Width * large.Scale, 1);
        Assert.Equal(1702f, large.Height * large.Scale, 1);
    }

    [Theory]
    [InlineData(340)]
    [InlineData(600)]
    [InlineData(999)]
    public void NarrowPrimaryPagesCanSwitchBothWays(int width)
    {
        Assert.Equal(new SettingsLayout(0, true, false), SettingsLayout.For(width, true, false));
        Assert.Equal(new SettingsLayout(0, false, true), SettingsLayout.For(width, true, true));
    }

    [Theory]
    [InlineData(1000, 492)]
    [InlineData(1500, 742)]
    [InlineData(3220, 1602)]
    [InlineData(3840, 1912)]
    public void WidePrimaryPagesShareSpaceEvenAfterOpeningPreview(int width, int pageWidth)
    {
        var split = new SettingsLayout(pageWidth, true, true);
        Assert.Equal(split, SettingsLayout.For(width, true, false));
        Assert.Equal(split, SettingsLayout.For(width, true, true));
        Assert.True(split.Split);
        Assert.Equal(width, 2 * split.PageWidth + SettingsLayout.GripWidth);
    }

    [Theory]
    [InlineData("HUD", true)]
    [InlineData("Sizes", true)]
    [InlineData("Controls", true)]
    [InlineData("Gameplay", false)]
    [InlineData("Graphics", false)]
    [InlineData("Audio", false)]
    [InlineData("TTS/STT", false)]
    [InlineData("Chat", false)]
    [InlineData("Accessibility", false)]
    [InlineData("Developer", false)]
    public void OnlyTheThreePreviewPagesUseTheDivider(string page, bool expected)
    {
        bool eligible = SettingsLayout.HasPreview(page);
        Assert.Equal(expected, eligible);
        Assert.Equal(expected, SettingsLayout.For(3220, eligible, false).Split);
        Assert.Equal(expected, SettingsLayout.For(340, eligible, true).ShowPreview);
    }

    [Theory]
    [InlineData(300, 72)]
    [InlineData(420, 110)]
    [InlineData(1240, 148)]
    public void WrappedTabsLeaveRoomForTheCurrentPage(int height, int limit)
    {
        Assert.Equal(limit, SettingsLayout.NavigationLimit(height));
        Assert.InRange(limit, 2 * 34 + 4, height / 3);
    }

    [Theory]
    [InlineData(1000, -10, 400)]
    [InlineData(1000, 1200, 584)]
    [InlineData(3220, 0, 400)]
    [InlineData(3220, 5000, 2804)]
    [InlineData(3220, 1125, 1125)]
    public void DividerClampProtectsBothPanes(int width, int requested, int expected)
    {
        float share = SettingsLayout.ShareAfterDrag(width, requested);
        SettingsLayout layout = SettingsLayout.For(width, true, false, share);
        Assert.Equal(expected, layout.PageWidth);
        Assert.True(layout.PageWidth >= 400);
        Assert.True(width - layout.PageWidth - SettingsLayout.GripWidth >= 400);
    }

    [Fact]
    public void ReuseTheRequestedShareAcrossPageSwitchesAndTemporaryWidthLimits()
    {
        float share = SettingsLayout.ShareAfterDrag(3220, 801);
        Assert.Equal(0.25f, share);
        Assert.Equal(801, SettingsLayout.For(3220, true, false, share).PageWidth);
        Assert.Equal(400, SettingsLayout.For(1000, true, false, share).PageWidth);
        Assert.Equal(new SettingsLayout(0, true, false), SettingsLayout.For(999, true, false, share));
        Assert.Equal(new SettingsLayout(0, true, false), SettingsLayout.For(3220, false, false, share));
        Assert.Equal(801, SettingsLayout.For(3220, true, false, share).PageWidth);
        Assert.Equal(600, SettingsLayout.For(2416, true, false, share).PageWidth);
    }

    [Fact]
    public void HeadsetRequestRevealsTheHiddenPreviewAtTheChosenWidth()
    {
        float share = SettingsLayout.ShareAfterDrag(3220, 1900);
        Assert.Equal(new SettingsLayout(0, true, false), SettingsLayout.For(3220, true, false, share, true));
        Assert.Equal(new SettingsLayout(1900, true, true), SettingsLayout.For(3220, true, true, share, true));
        Assert.Equal(new SettingsLayout(0, false, true), SettingsLayout.For(600, true, true, share, true));
        Assert.Equal(new SettingsLayout(0, true, false), SettingsLayout.For(600, true, false, share, true));
    }

    [Theory]
    [InlineData(340)]
    [InlineData(1920)]
    public void SecondaryPagesAlwaysGetTheWholeWindow(int width)
    {
        Assert.Equal(new SettingsLayout(0, true, false), SettingsLayout.For(width, false, true));
        Assert.Equal(new SettingsLayout(0, true, false), SettingsLayout.For(width, false, false));
    }

    [Fact]
    public void SizeControlsFollowLayoutAndChatVisibilityWithoutDroppingPaneChoices()
    {
        var options = new PlayOptions();
        options.Hud.Layout = HudLayoutKind.Upstream;
        options.Hud.ShowChat = true;
        options.Hud.FloatChat = false;
        options.Hud.ChatHeightPercent = 32;
        Assert.Equal((true, false, false), SettingsLayout.SizeControls(options));
        options.Hud.Layout = HudLayoutKind.Docked;
        Assert.Equal((false, true, true), SettingsLayout.SizeControls(options));
        options.Hud.FloatChat = true;
        Assert.Equal((false, true, false), SettingsLayout.SizeControls(options));
        options.Hud.FloatChat = false;
        options.Hud.ShowChat = false;
        Assert.Equal((false, true, false), SettingsLayout.SizeControls(options));
        options.Hud.ShowChat = true;
        Assert.Equal((false, true, true), SettingsLayout.SizeControls(options));
        Assert.Equal(32, options.Hud.ChatHeightPercent);
    }

    [Theory]
    [InlineData("Enabled", false, true, false, false, false)]
    [InlineData("Whole message", true, false, false, false, false)]
    [InlineData("Exact", true, true, true, false, false)]
    [InlineData("Case", true, true, false, true, false)]
    [InlineData("Sound", true, true, false, false, true)]
    public void EachLabelControlsOneSavedHighlightFlag(string label, bool enabled, bool whole, bool word, bool matchCase, bool sound)
    {
        var options = new PlayOptions();
        var rule = Assert.Single(options.Highlights.Settings);
        rule.Text = "captain";
        Assert.Equal(5, SettingsLayout.HighlightSwitches.Count);
        var flag = Assert.Single(SettingsLayout.HighlightSwitches, item => item.Label == label);
        bool before = flag.Read(rule);
        flag.Write(rule, !before);
        var saved = Assert.Single(PlayOptions.Parse(options.ToText()).Highlights.Settings);
        Assert.Equal(!before, flag.Read(saved));
        Assert.Equal((enabled, whole, word, matchCase, sound),
            (saved.Enabled, saved.WholeMessage, saved.MatchWord, saved.MatchCase, saved.PlaySound));
    }

    [Fact]
    public void RelocatedSettingsAndFoldChoicesSurviveBothResetsAndSaving()
    {
        var options = new PlayOptions
        {
            WindowScalePercent = 125, DevUiScalePercent = 180, CrosshairScalePercent = 130,
            TipScalePercent = 115, RadialScalePercent = 95, MinimapTextPercent = 140,
            InventoryList = true, Minimap = false, HintOpacityPercent = 75, ChatOpacityPercent = 35,
            CompactChat = false, ChatChannelButton = false, ChatTranslation = true,
        };
        options.Hud.FloatChat = true;
        options.Hud.ChatHeightPercent = 38;
        options.Hud.Containers = ContainerView.Compact;
        options.Hud.DockContainers = ContainerView.Inventory;
        options.GroupsOpen["interface.base"] = true;
        options.GroupsOpen["gameplay.chat_translation"] = true;
        options.GroupsOpen["sizes.chat"] = true;
        options.GroupsOpen["hud.interaction"] = false;
        SettingsLayout.ResetHud(options);
        options.Sizes.Reset();
        var errors = new List<string>();
        PlayOptions saved = PlayOptions.Parse(options.ToText(), errors);
        Assert.Empty(errors);
        Assert.Equal((125, 180, 130, 115, 95, 140), (saved.WindowScalePercent, saved.DevUiScalePercent,
            saved.CrosshairScalePercent, saved.TipScalePercent, saved.RadialScalePercent, saved.MinimapTextPercent));
        Assert.True(saved.InventoryList);
        Assert.False(saved.Minimap);
        Assert.Equal((75, 35), (saved.HintOpacityPercent, saved.ChatOpacityPercent));
        Assert.False(saved.CompactChat);
        Assert.False(saved.ChatChannelButton);
        Assert.True(saved.ChatTranslation);
        Assert.True(saved.Hud.FloatChat);
        Assert.Equal(38, saved.Hud.ChatHeightPercent);
        Assert.Equal((ContainerView.Compact, ContainerView.Inventory), (saved.Hud.Containers, saved.Hud.DockContainers));
        Assert.Equal(options.GroupsOpen, saved.GroupsOpen);
    }

    [Fact]
    public void MovingHandsKeepsTheSizeInheritedFromAnOlderProfile()
    {
        var hud = new HudOptions { Hands = HandsArrangement.Split };
        SettingsLayout.PlaceHands(hud, HandsArrangement.Together);
        Assert.Equal(HandsArrangement.Together, hud.Hands);
        Assert.Equal(HandsArrangement.Split, hud.HandBoxSize(false));
        hud.SlotHandSize = HandsArrangement.Together;
        SettingsLayout.PlaceHands(hud, HandsArrangement.Split);
        Assert.Equal(HandsArrangement.Together, hud.HandBoxSize(false));
    }

    [Fact]
    public void HudResetRestoresBothLayoutsAndTheIndependentFloorChoice()
    {
        var options = new PlayOptions { Theme = UiTheme.Classic };
        HudOptions hud = options.Hud;
        hud.Layout = HudLayoutKind.Docked;
        hud.BarSide = DockSide.Left;
        hud.DockHands = HandsArrangement.Split;
        hud.WornOpen = hud.WornTab = true;
        hud.DockWornTab = false;
        hud.ActionBar = hud.ActionRow = false;
        hud.KeyButtons = hud.ShowStatusShortcuts = false;
        hud.ShowChat = hud.ShowKeyLabels = false;
        hud.KeyButtonsHidden.Add(TgKeyButton.Throw);
        hud.KeyButtonsHidden.Add(TgKeyButton.FloorChanger);
        hud.UpstreamEquipment = false;
        hud.DockEquipment = false;

        SettingsLayout.ResetHud(options);

        Assert.Same(hud, options.Hud);
        Assert.Equal(UiTheme.GraphiteEmber, options.Theme);
        Assert.Equal(HudLayoutKind.Upstream, hud.Layout);
        Assert.Equal(DockSide.Right, hud.BarSide);
        Assert.Equal(HandsArrangement.Together, hud.Hands);
        Assert.Equal(HandsArrangement.Together, hud.DockHands);
        Assert.True(hud.ActionBar && hud.ActionRow);
        Assert.True(hud.KeyButtons && hud.ShowStatusShortcuts);
        Assert.True(hud.ShowChat && hud.ShowKeyLabels);
        Assert.Empty(hud.KeyButtonsHidden);
        Assert.False(hud.WornOpen);
        Assert.False(hud.WornTabShown);
        Assert.True(hud.UpstreamEquipment);
        Assert.False(hud.RowFor(false).Contents);
        hud.Layout = HudLayoutKind.Docked;
        Assert.True(hud.WornTabShown);
        Assert.True(hud.RowFor(false).Equipment);
        Assert.False(hud.RowFor(false).Contents);
    }

    [Fact]
    public void HudResetPreservesSizesKeysAdvancedSettingsAndArrangements()
    {
        var options = new PlayOptions { UiScalePercent = 105, MinimapSizePercent = 130, InventoryList = true };
        options.GroupsOpen["hud.details"] = false;
        options.Sizes.Overall = 85;
        options.Sizes.MenuText = 115;
        options.Sizes.HudLabels = 90;
        options.Sizes.SetIconPercent("a0", 125);
        options.Bindings.Bind(PlayAction.Rest, "Apostrophe");
        HudOptions hud = options.Hud;
        hud.Hands = HandsArrangement.Split;
        hud.ChatText = 21;
        hud.MapHeightPercent = 43;
        hud.PanesLocked = true;
        hud.UpstreamClientActions = "2,4";
        hud.DockedClientActions = "1,5";

        SettingsLayout.ResetHud(options);

        Assert.Equal(105, options.UiScalePercent);
        Assert.Equal(130, options.MinimapSizePercent);
        Assert.True(options.InventoryList);
        Assert.False(options.GroupsOpen["hud.details"]);
        Assert.Equal(85, options.Sizes.Overall);
        Assert.Equal((115, 90), (options.Sizes.MenuText, options.Sizes.HudLabels));
        Assert.Equal(125, options.Sizes.IconPercent("a0"));
        Assert.Contains("Apostrophe", options.Bindings.KeysOf(PlayAction.Rest));
        Assert.Equal(HandsArrangement.Split, hud.HandBoxSize(false));
        Assert.Equal(21, hud.ChatText);
        Assert.Equal(43, hud.MapHeightPercent);
        Assert.True(hud.PanesLocked);
        Assert.True(hud.RowFor(false).Storage);
        Assert.Equal("2,4", hud.UpstreamClientActions);
        Assert.Equal("1,5", hud.DockedClientActions);
    }
}
