using System.IO;
using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>DV1098: read the real starter file, old options and the new saved format through the same parser.</summary>
public class HudSizesTests
{
    private static string Starter([System.Runtime.CompilerServices.CallerFilePath] string here = "")
    {
        string dir = Path.GetDirectoryName(here);
        while (!File.Exists(Path.Combine(dir, "AnomalyStation.sln")))
            dir = Path.GetDirectoryName(dir);
        return File.ReadAllText(Path.Combine(dir, "godot", "default-options.cfg"));
    }

    private static PlayOptions Read(string text)
    {
        var errors = new List<string>();
        PlayOptions options = PlayOptions.Parse(text, errors);
        Assert.Empty(errors);
        Assert.Equal(PlayOptions.FileVersion, options.ReadVersion);
        return options;
    }

    private static void Fresh(PlayOptions options)
    {
        HudSizes sizes = options.Sizes;
        Assert.False(sizes.Legacy);
        Assert.Equal((100, 100, 100, 100, 100), (sizes.Overall, sizes.Actions, sizes.Inventory, sizes.Minimap, sizes.Chat));
        Assert.Equal((100, 100), (sizes.MenuText, sizes.HudLabels));
        HudMetrics m = options.HudMetricsAt(1920, 1080);
        Assert.Same(sizes, m.Sizes);
        Assert.Equal(80f, UiTokens.HotbarSlot * UiTokens.BarUnit(m), 3);
        Assert.Equal(80f, UiTokens.HotbarSlot * UiTokens.ActionsUnit(m), 3);
        Assert.Equal(1f, UiTokens.MinimapUnit(m));
        Assert.Equal(100, options.MinimapSizePercent);
        Assert.Equal(18f, options.ChatTextPixels(1080, true));
        Assert.Equal(18f, options.ChatTextPixels(1080, false));
        Assert.Equal(18f, options.ChatTextPixels(1080, false, window: true));
    }

    [Fact]
    public void TheStarterGetsFreshSizesAndStillMigratesItsVersionSevenKeys()
    {
        string starter = Starter();
        Assert.Contains("options_version=7", starter);
        PlayOptions shipped = Read(starter);
        Assert.Equal(new[] { "Key1", "Kp1" }, shipped.Bindings.KeysOf(PlayAction.SlotSuitStorage));
        PlayOptions changed = Read(starter + "\nbind.hotbar1=Kp1\n"); // the starter names no key: the default layout's stand
        Assert.Equal(new[] { "Kp1" }, changed.Bindings.KeysOf(PlayAction.SlotSuitStorage));
        Fresh(shipped);
        Fresh(Read(shipped.ToText()));
        Fresh(Read(null));
        Fresh(Read($"options_version={PlayOptions.FileVersion}\n"));
        Fresh(new PlayOptions());
        Assert.True(Read(starter.Replace("sizes.legacy=false", "")).Sizes.Legacy);
        Assert.True(Read("ui_scale=150\n").Sizes.Legacy);
    }

    [Fact]
    public void VersionTwelveWithoutSizeMetadataKeepsScaleAndCustomKeysUntilReset()
    {
        const string saved = "options_version=12\nui_scale=125\nhud_bar_scale=150\nbind.open_backpack=V\n";
        var loaded = Read(saved);
        Assert.True(loaded.Sizes.Legacy);
        var again = Read(loaded.ToText());
        Assert.True(again.Sizes.Legacy);
        Assert.Equal(125, again.UiScalePercent);
        Assert.Equal(150, again.BarScalePercent);
        Assert.Equal(PlayAction.OpenBackpack, again.Bindings.ActionOf("V"));
        Assert.Empty(again.Bindings.KeysOf(PlayAction.AnatomicalFocus));
        again.Sizes.Reset();
        Assert.True(again.Sizes.Calibrated);
        Assert.Equal(PlayAction.OpenBackpack, again.Bindings.ActionOf("V"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Shift_V")]
    public void VersionTwelveKeepsAnExplicitFocusChoice(string key)
    {
        var options = Read($"options_version=12\nbind.open_backpack=V\nbind.anatomical_focus={key}\n");
        var saved = Read(options.ToText());
        Assert.Equal(PlayAction.OpenBackpack, saved.Bindings.ActionOf("V"));
        Assert.Equal(key, string.Join(",", saved.Bindings.KeysOf(PlayAction.AnatomicalFocus)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void VersionTwelveRetainsExplicitCalibrationAndSs14Backpack(bool calibrated)
    {
        var loaded = Read("options_version=12\nsizes.legacy=false\nsizes.calibrated=" +
            (calibrated ? "true" : "false") + "\nsizes.inventory=115\ncontrol_preset=ss14\n");
        var again = Read(loaded.ToText());
        Assert.False(again.Sizes.Legacy);
        Assert.Equal(calibrated, again.Sizes.Calibrated);
        Assert.Equal(115, again.Sizes.Inventory);
        Assert.Equal(PlayAction.OpenBackpack, again.Bindings.ActionOf("V"));
        Assert.Empty(again.Bindings.KeysOf(PlayAction.AnatomicalFocus));
    }

    [Fact]
    public void VersionElevenAndBareMetricsKeepTheOldCappedRowsAndUncappedMap()
    {
        PlayOptions old = Read("options_version=11\n");
        Assert.True(old.Sizes.Legacy);
        var bare = new HudMetrics(2560, 1440, 1.5f) { BarScale = 1.25f, ActionsScale = 1.4f };
        Assert.Null(bare.Sizes);
        foreach (HudMetrics m in new[] { bare, old.HudMetricsAt(2560, 1440), Read(old.ToText()).HudMetricsAt(2560, 1440) })
        {
            Assert.Equal(1.5f, UiTokens.HudUnit(m));
            Assert.Equal(90f, 48f * UiTokens.BarUnit(m), 3);
            Assert.Equal(100.8f, 48f * UiTokens.ActionsUnit(m), 3);
            Assert.Equal(2f, UiTokens.MinimapUnit(m));
        }
        Assert.Equal(18f, old.ChatTextPixels(1440, false), 3);
        Assert.Equal(25.6f, old.ChatTextPixels(1440, true), 3);
        Assert.Equal(13f * 1440f / 1080f, old.ChatTextPixels(1440, false, true), 3);
    }

    private const string Custom = "options_version=11\nui_scale=125\nhud_bar_scale=150\nhud_actions_scale=80\n"
        + "minimap_size=180\nminimap_zoom=400\nminimap_text=140\nchat_lines_scale=60\nchat_scale=75\nhud.chat_text=21\n";

    [Fact]
    public void ACustomFileKeepsItsMeasurementsAndNewAdjustmentsAcrossSaves()
    {
        PlayOptions old = Read(Custom);
        old.Sizes.Overall = 125;
        old.Sizes.Inventory = 80;
        old.Sizes.Actions = 135;
        old.Sizes.Minimap = 75;
        old.Sizes.Chat = 120;
        string saved = old.ToText();
        Assert.Contains($"options_version={PlayOptions.FileVersion}\n", saved);
        Assert.Contains("sizes.legacy=true\n", saved);
        PlayOptions back = Read(saved);
        Assert.Equal(saved, back.ToText());
        Assert.True(back.Sizes.Legacy);
        HudMetrics m = back.HudMetricsAt(3840, 2160);
        Assert.Equal(90f * 1.25f * .8f, 48f * UiTokens.BarUnit(m), 3);
        Assert.Equal(48f * 1.25f * 1.35f, 48f * UiTokens.ActionsUnit(m), 3);
        Assert.Equal(900f * 1.25f * .75f, 200f * UiTokens.MinimapUnit(m) * (back.MinimapSizePercent / 100f), 3);
        Assert.Equal(42f * 1.5f, back.ChatTextPixels(2160, true), 3);
        Assert.Equal(39f * 1.5f, back.ChatTextPixels(2160, false, true), 3);
        Assert.Equal(22.5f * 1.5f, back.ChatTextPixels(2160, false), 3);
        back.Sizes.Inventory = 100;
        Assert.Equal(90f * 1.25f, 48f * UiTokens.BarUnit(back.HudMetricsAt(3840, 2160)), 3);
        Assert.True(back.Sizes.Legacy);
    }

    [Fact]
    public void ScreenHeightOverallAndEachFineControlApplyOnce()
    {
        var options = new PlayOptions();
        Assert.Equal(11f, options.ChatTextPixels(540, false));
        options.Sizes.Overall = 125;
        options.Sizes.Actions = 75;
        options.Sizes.Inventory = 135;
        options.Sizes.Minimap = 80;
        options.Sizes.Chat = 105;
        options.Sizes.SetIconPercent("left", 75);
        HudMetrics m = Read(options.ToText()).HudMetricsAt(3840, 2160);
        Assert.Equal(1.5f, options.UiScale);
        Assert.Equal(1.875f, m.Scale);
        Assert.Equal(2.5f, UiTokens.HudUnit(m));
        Assert.Equal(150f, 48f * UiTokens.ActionsUnit(m), 3);
        Assert.Equal(270f, 48f * UiTokens.BarUnit(m), 3);
        Assert.Equal(2f, UiTokens.MinimapUnit(m));
        Assert.Equal(47f, options.ChatTextPixels(2160, false));
        Assert.Equal(47f, options.ChatTextPixels(2160, false, true));
        Assert.Equal(47f, options.ChatTextPixels(2160, true));
    }

    [Fact]
    public void AdvancedControlsStillAdjustFreshSizesRelativeToTheirOwnDefaults()
    {
        var options = new PlayOptions { UiScalePercent = 120, BarScalePercent = 100, ActionsScalePercent = 175,
            ChatScalePercent = 100, ChatLinesScalePercent = 50 };
        options.Hud.ChatText = 20;
        HudMetrics m = options.HudMetricsAt(1920, 1080);
        Assert.Equal(51.2f, 48f * UiTokens.BarUnit(m), 3);
        Assert.Equal(80f, 48f * UiTokens.ActionsUnit(m), 3);
        Assert.Equal(.8f, UiTokens.MinimapUnit(m), 3);
        Assert.Equal(18f, options.ChatTextPixels(1080, true));
        Assert.Equal(18f, options.ChatTextPixels(1080, false));
        Assert.Equal(36f, options.ChatTextPixels(1080, false, true));
    }

    [Fact]
    public void ResetRestoresFreshSizesAndPreservesThePlayersOtherChoices()
    {
        PlayOptions old = Read(Custom + "hud.key_buttons=off\nhud.key_buttons.hide=floor,drop\nhud.worn_tab=on\n"
            + "hud.dock_worn_tab=off\nhud.layout=docked\nhud.panel_width=540\nwindow_scale=130\nbind.scoreboard=\n");
        Assert.True(old.Hud.ShowChat && old.Hud.ShowKeyLabels && old.Hud.ShowStatusShortcuts);
        old.Hud.ShowChat = old.Hud.ShowKeyLabels = old.Hud.ShowStatusShortcuts = false;
        old.Sizes.Overall = old.Sizes.Actions = old.Sizes.Inventory = old.Sizes.Chat = old.Sizes.Minimap = 80;
        old.Sizes.MenuText = 135;
        old.Sizes.HudLabels = 75;
        old.Sizes.SetIconPercent("move", 125);
        PlayOptions back = Read(old.ToText());
        HudSizes sizes = back.Sizes;
        sizes.Reset();
        Assert.Same(sizes, back.Sizes);
        Fresh(back);
        Assert.Equal(100, sizes.IconPercent("move"));
        PlayOptions saved = Read(back.ToText());
        Fresh(saved);
        Assert.Equal((400, 140, 130), (saved.MinimapZoomPercent, saved.MinimapTextPercent, saved.WindowScalePercent));
        Assert.Empty(saved.Bindings.KeysOf(PlayAction.Scoreboard));
        HudOptions hud = saved.Hud;
        Assert.False(hud.ShowChat || hud.ShowKeyLabels || hud.ShowStatusShortcuts || hud.KeyButtons);
        Assert.Contains(TgKeyButton.FloorChanger, hud.KeyButtonsHidden);
        Assert.Contains(TgKeyButton.Drop, hud.KeyButtonsHidden);
        hud.ShowStatusShortcuts = true;
        Assert.False(hud.KeyButtons);
        Assert.Equal(540, hud.PanelWidth);
        Assert.False(hud.WornTabShown);
        hud.Layout = HudLayoutKind.Upstream;
        Assert.True(hud.WornTabShown);
    }

    [Fact]
    public void IconOverridesUseStableKeysAndOmitNormalSizes()
    {
        string[] ids = ("a0 a1 a2 a3 a4 a5 a6 a7 a8 a9 a10 a11 a12 a13 a14 a15 a16 a17 a18 a19 g0 g1 g2 g3 g4 g5 left right wear "
            + "move zone combat pull throw rest resist drop swap doll health mood stamina").Split(' ');
        Assert.Equal(ids, HudSizes.Icons.Select(i => i.Id));
        var options = new PlayOptions();
        foreach (string id in ids)
            options.Sizes.SetIconPercent(id, 75);
        options.Sizes.SetIconPercent("a0", 125);
        options.Sizes.SetIconPercent("g5", 100);
        string text = options.ToText();
        Assert.DoesNotContain("sizes.icon.g5", text);
        HudSizes back = Read(text).Sizes;
        foreach (string id in ids)
            Assert.Equal(id == "a0" ? 125 : id == "g5" ? 100 : 75, back.IconPercent(id));
        Assert.Equal(100, back.IconPercent("future"));
    }

    [Fact]
    public void LegacyBeltIconSizesAreIgnoredWithoutLosingEquipmentOrActionSizes()
    {
        string legacy = string.Concat(Enumerable.Range(0, 7).Select(i => $"sizes.icon.b{i}=125\n"));
        var options = Read("options_version=12\nsizes.icon.g2=75\n" + legacy + "sizes.icon.a8=125\n");
        Assert.DoesNotContain("sizes.icon.b", options.ToText());
        Assert.False(options.TrySet("sizes.icon.b7", "125", out _));
        Assert.Equal(75, options.Sizes.IconPercent("g2"));
        Assert.Equal(125, options.Sizes.IconPercent("a8"));
        for (int i = 0; i < 7; i++)
            Assert.Equal(100, options.Sizes.IconPercent($"b{i}"));
    }

    [Theory]
    [InlineData("options_version=11\n")]
    [InlineData("options_version=12\n")]
    public void MenuAndLabelTextRoundTripIndependentlyAndOnlySaveChanges(string file)
    {
        var options = Read(file);
        string baseline = options.ToText();
        Assert.DoesNotContain("sizes.menu_text=", baseline);
        Assert.DoesNotContain("sizes.hud_labels=", baseline);
        Assert.Equal((100, 100), (options.Sizes.MenuText, options.Sizes.HudLabels));
        options.Sizes.MenuText = 135;
        string menuOnly = options.ToText();
        Assert.Contains("sizes.menu_text=135\n", menuOnly);
        Assert.DoesNotContain("sizes.hud_labels=", menuOnly);
        options.Sizes.HudLabels = 75;
        var restored = Read(options.ToText());
        Assert.Equal((135, 75), (restored.Sizes.MenuText, restored.Sizes.HudLabels));
        Assert.Equal(options.ToText(), restored.ToText());
        restored.Sizes.MenuText = 100;
        Assert.DoesNotContain("sizes.menu_text=", restored.ToText());
        Assert.Contains("sizes.hud_labels=75\n", restored.ToText());
        restored.Sizes.HudLabels = 100;
        Assert.Equal(baseline, restored.ToText());
    }

    [Theory]
    [InlineData("55")]
    [InlineData("180")]
    [InlineData("82")]
    [InlineData("100.0")]
    [InlineData("large")]
    public void InvalidTextValuesDoNotReplaceTheLastValidChoice(string bad)
    {
        var errors = new List<string>();
        var options = PlayOptions.Parse("options_version=12\nsizes.menu_text=115\nsizes.hud_labels=90\n"
            + $"sizes.menu_text={bad}\nsizes.hud_labels={bad}\n", errors);
        Assert.Equal(2, errors.Count);
        Assert.Equal((115, 90), (options.Sizes.MenuText, options.Sizes.HudLabels));
    }

    [Fact]
    public void MenuFontsUseTheOriginalPixelsWithoutAffectingChatWindowsOrHudCells()
    {
        var options = new PlayOptions { WindowScalePercent = 125 };
        HudSizes sizes = options.Sizes;
        float window = options.WindowScaleFor(1440);
        float chat = options.ChatTextPixels(1440, true);
        float inventory = UiTokens.BarUnit(options.HudMetricsAt(2560, 1440));
        Assert.Equal(17, sizes.MenuPixels(17));
        sizes.MenuText = 134;
        sizes.HudLabels = 72;
        Assert.Equal((135, 70), (sizes.MenuText, sizes.HudLabels));
        Assert.Equal(23, sizes.MenuPixels(17));
        Assert.Equal(26, sizes.MenuPixels(19));
        Assert.Equal(window, options.WindowScaleFor(1440));
        Assert.Equal(chat, options.ChatTextPixels(1440, true));
        Assert.Equal(inventory, UiTokens.BarUnit(options.HudMetricsAt(2560, 1440)));
        sizes.Overall = 125;
        sizes.HudLabels = 135;
        sizes.MenuText = 75;
        Assert.Equal(13, sizes.MenuPixels(17));
        sizes.MenuText = 100;
        Assert.Equal(17, sizes.MenuPixels(17));
        sizes.Reset();
        Assert.Equal((100, 100), (sizes.MenuText, sizes.HudLabels));
        Assert.Equal(125, options.WindowScalePercent);
    }

    [Fact]
    public void EarlierCustomSizesKeepTheirBasisAcrossEditsAndSavesUntilReset()
    {
        const string old = "options_version=12\nsizes.legacy=false\n";
        Assert.True(Read(old).Sizes.Calibrated);
        foreach (string line in new[] { "sizes.inventory=105", "sizes.chat=90", "sizes.icon.g0=125", "hud_bar_scale=105", "ui_scale=100" })
        {
            PlayOptions options = Read(old + line + "\n");
            Assert.False(options.Sizes.Calibrated);
            options.Sizes.Inventory = 100;
            var saved = Read(options.ToText());
            Assert.False(saved.Sizes.Calibrated);
            Assert.Equal(HudSizeReadout.For(options, 720), HudSizeReadout.For(saved, 720));
            saved.Sizes.Reset();
            Assert.True(saved.Sizes.Calibrated);
            Assert.Equal(80, HudSizeReadout.For(saved, 1080).Inventory);
            Assert.Equal(14, HudSizeReadout.For(saved, 720).Chat);
        }
        var prior = Read(old + "sizes.actions=125\nsizes.icon.left=75\n");
        Assert.Equal(new HudSizeReadout(80, 64, 200, 18), HudSizeReadout.For(prior, 1080));
        Assert.Equal(12, HudSizeReadout.For(prior, 720).Chat);
        Assert.Equal(75, Read(prior.ToText()).Sizes.IconPercent("left"));
    }

    [Theory]
    [InlineData(720, 53, 133, 14, 67, 60, 9)]
    [InlineData(1080, 80, 200, 18, 101, 90, 13)]
    [InlineData(1440, 107, 267, 24, 101, 90, 17)]
    [InlineData(2160, 160, 400, 36, 101, 90, 26)]
    public void DefaultRowsFollowTheLiveMetricsAndTheUpgradedWindowKeepsItsScale(
        int height, int slot, int map, int chat, int oldAction, int oldInventory, int oldWindow)
    {
        foreach (var options in new[] { new PlayOptions(), Read(Starter()), Read("options_version=11\n") })
        {
            options.Hud.Layout = HudLayoutKind.Upstream;
            var readout = HudSizeReadout.For(options, height);
            if (options.Sizes.Legacy)
                Assert.Equal((oldAction, oldInventory, oldWindow), (readout.Actions, readout.Inventory, readout.Chat));
            else
                Assert.Equal(new HudSizeReadout(slot, slot, map, chat), readout);
            var metrics = options.HudMetricsAt(height * 16 / 9, height);
            Assert.Equal(readout.Actions, SettingsPreview.Round(UiTokens.HotbarSlot * UiTokens.ActionsUnit(metrics)));
            Assert.Equal(readout.Inventory, SettingsPreview.Round(UiTokens.HotbarSlot * UiTokens.BarUnit(metrics)));
            Assert.Equal(readout.Chat, HudSizeReadout.ChatPixels(options, height, false, true));
            options.Hud.Layout = HudLayoutKind.Docked;
            options.Hud.FloatChat = false;
            Assert.Equal(HudSizeReadout.ChatPixels(options, height, true), HudSizeReadout.For(options, height).Chat);
        }
    }

    [Theory]
    [InlineData(60, 60, 60, 70, 60)]
    [InlineData(150, 160, 200, 160, 175)]
    public void ExpandedEndpointsRoundTripAndStayIndependentOfIconPresets(int overall, int fine, int chat, int menu, int labels)
    {
        var options = new PlayOptions();
        HudSizes sizes = options.Sizes;
        int extreme = overall < 100 ? int.MinValue : int.MaxValue;
        sizes.Overall = sizes.Inventory = sizes.Actions = sizes.Minimap = extreme;
        sizes.MenuText = sizes.HudLabels = sizes.Chat = extreme;
        sizes.SetIconPercent("left", 125);
        var saved = Read(options.ToText());
        Assert.True(saved.Sizes.Calibrated);
        Assert.Equal((overall, fine, fine, fine), (saved.Sizes.Overall, saved.Sizes.Inventory, saved.Sizes.Actions, saved.Sizes.Minimap));
        Assert.Equal((chat, menu, labels), (saved.Sizes.Chat, saved.Sizes.MenuText, saved.Sizes.HudLabels));
        Assert.Equal(125, saved.Sizes.IconPercent("left"));
        Assert.Equal(options.ToText(), saved.ToText());
    }

    [Fact]
    public void BadFileValuesReportErrorsAndLeaveValidChoicesAlone()
    {
        var errors = new List<string>();
        PlayOptions options = PlayOptions.Parse($"options_version={PlayOptions.FileVersion}\nsizes.overall=85\nsizes.overall=155\nsizes.chat=83\n"
            + "sizes.inventory=-1\nsizes.actions=165\nsizes.minimap=big\nsizes.legacy=maybe\nsizes.future=90\n"
            + "sizes.icon.a0=75\nsizes.icon.a0=80\nsizes.icon.a20=100\nhud.show_key_labels=never\n", errors);
        Assert.Equal(10, errors.Count);
        HudSizes s = options.Sizes;
        Assert.Equal((85, 100, 100, 100, 100), (s.Overall, s.Actions, s.Inventory, s.Minimap, s.Chat));
        Assert.Equal(75, s.IconPercent("a0"));
        Assert.False(s.Legacy);
        Assert.True(options.Hud.ShowKeyLabels);
        s.Overall = int.MaxValue;
        s.Chat = 133;
        s.Inventory = 72;
        Assert.Equal((150, 135, 70), (s.Overall, s.Chat, s.Inventory));
    }
}
