using System.Linq;
using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

public class HudSizeSelectionTests
{
    private static void AssertTargets(HudSizeSelection selection, params string[] expected)
        => Assert.Equal(expected.Order().ToArray(), selection.Targets(selection.Scope).Order().ToArray());

    [Fact]
    public void Area_choices_include_hidden_slots_and_only_applying_a_preset_changes_the_options()
    {
        var options = new PlayOptions();
        options.Hud.ActionBar = options.Hud.UpstreamEquipment = false;
        options.Sizes.Actions = 120;
        string before = options.ToText();
        var selection = new HudSizeSelection();
        selection.SelectArea("Action bar");
        AssertTargets(selection, Enumerable.Range(0, 20).Select(i => "a" + i).ToArray());
        selection.SelectArea("Wearables");
        AssertTargets(selection, "wear");
        selection.SelectArea(HudSizeSelection.Bottom);
        AssertTargets(selection, "left", "right", "g0", "g1", "g2", "g3", "g4", "g5");
        Assert.Equal(before, options.ToText());
        selection.Apply(options.Sizes, 125);
        Assert.Equal((8, (int?)125), selection.Summary(options.Sizes));
        Assert.Equal(100, options.Sizes.IconPercent("wear"));
        Assert.Equal(120, options.Sizes.Actions);
        selection.SelectArea(HudSizeSelection.All);
        Assert.Equal((42, (int?)null), selection.Summary(options.Sizes));
    }

    [Theory]
    [InlineData(DockSide.Left, "Left status panel", "Left targeting")]
    [InlineData(DockSide.Right, "Right status panel", "Right targeting")]
    public void Docked_status_matches_the_preview_and_leaves_targeting_beside_the_dock(DockSide side, string title, string targeting)
    {
        var options = new PlayOptions();
        HudOptions hud = options.Hud;
        hud.Layout = HudLayoutKind.Docked;
        hud.BarSide = side;
        var selection = new HudSizeSelection();
        selection.SelectArea(HudSizeSelection.Status);
        Assert.Equal(title, selection.Label(hud));
        Assert.Null(HudSizeSelection.AreaLabel(HudSizeSelection.Corner, hud));
        Assert.Null(HudSizeSelection.AreaLabel("Status icons", hud));
        AssertTargets(selection, "doll", "health", "mood", "stamina", "combat", "move", "pull", "throw", "rest", "resist", "drop", "swap");
        var preview = new SettingsPreviewLayout(options, new SettingsPreview());
        HudRect panel = preview.Status;
        AssertTargets(selection, preview.Cells.Where(c => c.Box.Left >= panel.Left && c.Box.Right <= panel.Right
            && c.Box.Top >= panel.Top && c.Box.Bottom <= panel.Bottom).Select(c => c.Id).ToArray());
        hud.KeyButtons = false;
        hud.KeyButtonsHidden.Add(TgKeyButton.Throw);
        selection.Apply(options.Sizes, 75);
        Assert.Equal(75, options.Sizes.IconPercent(StatusIcons.KeyId(TgKeyButton.Throw)));
        Assert.Equal(100, options.Sizes.IconPercent("zone"));
        selection.SelectArea("zone");
        Assert.Equal(targeting, selection.Label(hud));
        AssertTargets(selection, "zone");
    }

    [Fact]
    public void Layout_switches_keep_the_previous_targets_even_if_the_area_button_disappears()
    {
        var hud = new HudOptions { Layout = HudLayoutKind.Upstream, BarSide = DockSide.Left };
        var selection = new HudSizeSelection();
        Assert.Null(HudSizeSelection.AreaLabel(HudSizeSelection.Status, hud));
        selection.SelectArea("Status icons");
        Assert.Equal("Right vitals", selection.Label(hud));
        AssertTargets(selection, "doll", "health", "mood", "stamina");
        selection.SelectArea(HudSizeSelection.Corner);
        Assert.Equal("Bottom right", selection.Label(hud));
        AssertTargets(selection, "combat", "move", "pull", "rest", "resist");
        hud.Layout = HudLayoutKind.Docked;
        Assert.Equal("Upstream corner", selection.Label(hud));
        AssertTargets(selection, "combat", "move", "pull", "rest", "resist");
        selection.SelectArea(HudSizeSelection.Status);
        string[] status = selection.Targets(selection.Scope).ToArray();
        hud.BarSide = DockSide.Right;
        Assert.Equal("Right status panel", selection.Label(hud));
        AssertTargets(selection, status);
        hud.Layout = HudLayoutKind.Upstream;
        Assert.Equal("Docked status panel", selection.Label(hud));
        AssertTargets(selection, status);
    }

    [Fact]
    public void Combining_areas_and_refining_groups_and_individuals_never_edits_unselected_icons()
    {
        var options = new PlayOptions();
        options.Sizes.SetIconPercent("a1", 75);
        string before = options.ToText();
        var selection = new HudSizeSelection { CombineAreas = true };
        selection.SelectArea(HudSizeSelection.Bottom);
        selection.SelectArea("Action bar");
        Assert.Equal((28, (int?)null), selection.Summary(options.Sizes)); // the bottom row's 8 and the action bar's 20
        selection.SelectArea("Action bar");
        selection.Choose("Equipment", false);
        selection.Choose("Status icons", true);
        selection.Choose("doll", false);
        AssertTargets(selection, "left", "right", "health", "mood", "stamina");
        Assert.Equal(before, options.ToText());
        selection.Apply(options.Sizes, 125);
        Assert.Equal(75, options.Sizes.IconPercent("a1"));
        Assert.Equal(100, options.Sizes.IconPercent("g0"));
        Assert.Equal(100, options.Sizes.IconPercent("doll"));
        Assert.Equal(125, options.Sizes.IconPercent("mood"));
        selection.ChooseAll(false);
        selection.Choose("Status shortcuts", true);
        selection.Choose("Status shortcuts", false);
        Assert.Equal((0, (int?)null), selection.Summary(options.Sizes));
        selection.Apply(options.Sizes, 75);
        Assert.Equal(125, options.Sizes.IconPercent("left"));
        selection.Choose("throw", true);
        Assert.Equal("Throw", selection.Label(options.Hud));
        selection.Reset(options.Sizes);
        Assert.False(selection.CombineAreas);
        Assert.False(selection.HasCustom);
        Assert.Equal((42, (int?)100), selection.Summary(options.Sizes));
    }

    [Fact]
    public void Pixel_readouts_follow_the_preview_height_and_layout_before_any_icon_presets()
    {
        var options = new PlayOptions();
        options.Hud.Layout = HudLayoutKind.Upstream;
        Assert.Equal(new HudSizeReadout(80, 80, 200, 18), HudSizeReadout.For(options, 1080));
        Assert.Equal(new HudSizeReadout(160, 160, 400, 36), HudSizeReadout.For(options, 2160));
        options.Hud.Layout = HudLayoutKind.Docked;
        options.Sizes.Minimap = 110;
        Assert.Equal(new HudSizeReadout(80, 80, 396, 18), HudSizeReadout.For(options, 1080));
        new HudSizeSelection().Apply(options.Sizes, 125);
        Assert.Equal(new HudSizeReadout(80, 80, 396, 18), HudSizeReadout.For(options, 1080));
    }

    [Fact]
    public void Overall_and_fine_adjustments_compose_once_and_reset_independently()
    {
        var options = new PlayOptions();
        options.Hud.Layout = HudLayoutKind.Upstream;
        HudSizes sizes = options.Sizes;
        (sizes.Overall, sizes.Actions, sizes.Inventory, sizes.Minimap, sizes.Chat) = (125, 75, 125, 80, 80);
        sizes.SetIconPercent("a0", 75);
        Assert.Equal(new HudSizeReadout(75, 125, 200, 18), HudSizeReadout.For(options, 1080));
        sizes.Actions = 100;
        Assert.Equal(new HudSizeReadout(100, 125, 200, 18), HudSizeReadout.For(options, 1080));
        sizes.Overall = 100;
        Assert.Equal(new HudSizeReadout(80, 100, 160, 14), HudSizeReadout.For(options, 1080));
        Assert.Equal(11, HudSizeReadout.For(options, 720).Chat);
        Assert.Equal(75, sizes.IconPercent("a0"));
    }

    [Fact]
    public void A_slider_reset_keeps_the_legacy_base_until_a_full_size_reset()
    {
        var errors = new List<string>();
        PlayOptions options = PlayOptions.Parse("options_version=11\nui_scale=100\nhud_bar_scale=150\nhud_actions_scale=125\n"
            + "minimap_size=110\nminimap_zoom=300\nchat_lines_scale=50\n", errors);
        Assert.Empty(errors);
        options.Hud.Layout = HudLayoutKind.Upstream;
        options.Sizes.Actions = 125;
        Assert.Equal(75, HudSizeReadout.For(options, 1080).Actions);
        options.Sizes.Actions = 100;
        Assert.True(options.Sizes.Legacy);
        Assert.Equal(new HudSizeReadout(60, 72, 220, 13), HudSizeReadout.For(options, 1080));
        Assert.Equal(15, HudSizeReadout.ChatPixels(options, 1080, docked: false));

        new HudSizeSelection().Reset(options.Sizes);
        Assert.False(options.Sizes.Legacy);
        Assert.Equal(new HudSizeReadout(80, 80, 200, 18), HudSizeReadout.For(options, 1080));
        Assert.Equal(300, options.MinimapZoomPercent);
    }

    [Fact]
    public void All_group_and_single_presets_only_change_the_targeted_icons()
    {
        var sizes = new PlayOptions().Sizes;
        var selection = new HudSizeSelection();
        Assert.Equal((42, (int?)100), selection.Summary(sizes));
        selection.Apply(sizes, 75);
        Assert.All(HudSizes.Icons, icon => Assert.Equal(75, sizes.IconPercent(icon.Id)));

        selection.Scope = HudSizes.Icons.Single(icon => icon.Id == "left").Group;
        Assert.Equal((2, (int?)75), selection.Summary(sizes));
        selection.Apply(sizes, 125);
        Assert.Equal(125, sizes.IconPercent("left"));
        Assert.Equal(125, sizes.IconPercent("right"));
        Assert.Equal(75, sizes.IconPercent("a0"));
        string hands = selection.Scope;
        selection.Scope = "right";
        selection.Apply(sizes, 100);
        Assert.Equal((1, (int?)100), selection.Summary(sizes));
        Assert.Equal(125, sizes.IconPercent("left"));
        selection.Scope = hands;
        Assert.Equal((2, (int?)null), selection.Summary(sizes));
        selection.Scope = HudSizeSelection.All;
        Assert.Equal((42, (int?)null), selection.Summary(sizes));
    }

    [Fact]
    public void A_custom_selection_survives_scope_changes_and_can_be_cleared_without_editing_sizes()
    {
        var sizes = new PlayOptions().Sizes;
        var selection = new HudSizeSelection { Scope = HudSizeSelection.Custom };
        selection.Apply(sizes, 75);
        Assert.Equal((0, (int?)null), selection.Summary(sizes));
        Assert.All(HudSizes.Icons, icon => Assert.Equal(100, sizes.IconPercent(icon.Id)));

        selection.Choose("g2", true);
        selection.Choose("health", true);
        selection.Choose("a8", true);
        selection.Choose("a8", false);
        selection.Scope = "health";
        selection.Apply(sizes, 75);
        selection.Scope = HudSizeSelection.Custom;
        Assert.Equal((2, (int?)null), selection.Summary(sizes));
        selection.Apply(sizes, 125);
        Assert.Equal((2, (int?)125), selection.Summary(sizes));
        Assert.Equal(125, sizes.IconPercent("g2"));
        Assert.Equal(125, sizes.IconPercent("health"));
        Assert.Equal(100, sizes.IconPercent("a8"));

        selection.ChooseAll(true);
        Assert.Equal((42, (int?)null), selection.Summary(sizes));
        selection.ChooseAll(false);
        Assert.Equal((0, (int?)null), selection.Summary(sizes));
        Assert.Equal(125, sizes.IconPercent("g2"));
    }

    [Fact]
    public void Text_sizes_are_independent_of_area_selection_and_presets_and_reset_with_the_page()
    {
        var options = new PlayOptions();
        HudSizes sizes = options.Sizes;
        (sizes.Chat, sizes.MenuText, sizes.HudLabels) = (90, 135, 75);
        var selection = new HudSizeSelection();
        string before = options.ToText();
        selection.SelectArea(HudSizeSelection.Status);
        Assert.Equal(before, options.ToText());
        selection.Apply(sizes, 125);
        Assert.Equal((90, 135, 75), (sizes.Chat, sizes.MenuText, sizes.HudLabels));
        sizes.MenuText = 100;
        Assert.Equal((90, 100, 75), (sizes.Chat, sizes.MenuText, sizes.HudLabels));
        sizes.MenuText = 125;
        sizes.HudLabels = 100;
        Assert.Equal((90, 125, 100), (sizes.Chat, sizes.MenuText, sizes.HudLabels));
        Assert.Equal(125, sizes.IconPercent("move"));
        sizes.HudLabels = 85;
        selection.Reset(sizes);
        Assert.Equal((100, 100, 100), (sizes.Chat, sizes.MenuText, sizes.HudLabels));
    }

    [Fact]
    public void Presets_leave_sliders_alone_and_the_page_reset_leaves_other_settings_alone()
    {
        var options = new PlayOptions();
        options.Hud.Layout = HudLayoutKind.Docked;
        options.Hud.ActionBar = false;
        HudSizes sizes = options.Sizes;
        (sizes.Overall, sizes.Actions, sizes.Inventory, sizes.Minimap, sizes.Chat) = (120, 90, 85, 135, 75);
        (sizes.MenuText, sizes.HudLabels) = (110, 85);
        var selection = new HudSizeSelection { Scope = HudSizeSelection.Custom };
        selection.Choose("g5", true);
        selection.Apply(sizes, 125);
        Assert.Equal((120, 90, 85, 135, 75), (sizes.Overall, sizes.Actions, sizes.Inventory, sizes.Minimap, sizes.Chat));
        Assert.Equal((110, 85), (sizes.MenuText, sizes.HudLabels));

        selection.Reset(sizes);
        Assert.Equal(HudSizeSelection.All, selection.Scope);
        Assert.False(selection.IsChosen("g5"));
        Assert.Equal((42, (int?)100), selection.Summary(sizes));
        Assert.Equal((100, 100, 100, 100, 100), (sizes.Overall, sizes.Actions, sizes.Inventory, sizes.Minimap, sizes.Chat));
        Assert.Equal((100, 100), (sizes.MenuText, sizes.HudLabels));
        Assert.Equal(HudLayoutKind.Docked, options.Hud.Layout);
        Assert.False(options.Hud.ActionBar);
    }
}
