using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;

namespace Anomaly.Server.Tests.Client.Play;

public class StatusIconTests
{
    private sealed class Surface(params HudDrawn[] entries) : IHudSurface
    {
        public void Collect(List<HudDrawn> drawn) => drawn.AddRange(entries);
    }

    private static readonly Dictionary<TgKeyButton, (float Width, float Height)> Art =
        Enum.GetValues<TgKeyButton>().ToDictionary(key => key, key => key switch
        {
            TgKeyButton.Run => (32f, 32f),
            TgKeyButton.FloorChanger => (32f, 16f),
            _ => (32f, 13f),
        });

    private static void Separate(HudRect room, params HudRect[] cells)
    {
        for (int i = 0; i < cells.Length; i++)
        {
            HudRect a = cells[i];
            Assert.True(a.Width > 0 && a.Height > 0 && a.Left >= room.Left && a.Top >= room.Top
                && a.Right <= room.Right && a.Bottom <= room.Bottom, $"{a} outside {room}");
            for (int j = 0; j < i; j++)
            {
                HudRect b = cells[j];
                Assert.True(a.Right <= b.Left || b.Right <= a.Left || a.Bottom <= b.Top || b.Bottom <= a.Top, $"{a} overlaps {b}");
            }
        }
    }

    [Fact]
    public void Hiding_shortcuts_never_hides_the_floor_or_brings_docked_buttons_back_in_the_corner()
    {
        var hud = new HudOptions { ShowStatusShortcuts = false };
        foreach (var role in new[] { LiveHudRole.MoveIntent, LiveHudRole.Pull, LiveHudRole.Resist, LiveHudRole.Rest })
        {
            Assert.Equal(LiveHudRole.Hidden, LiveHud.Placed(role, true, shortcuts: hud.ShowStatusShortcuts));
            Assert.Equal(LiveHudRole.Hidden, LiveHud.Placed(role, true, docked: true));
            Assert.Equal(role, LiveHud.Placed(role, true));
            Assert.Equal(LiveHudRole.Tg, LiveHud.Placed(role, false, shortcuts: false));
        }
        foreach (var role in new[] { LiveHudRole.ZoneSelector, LiveHudRole.Crafting, LiveHudRole.FloorChanger, LiveHudRole.CombatToggle })
            Assert.Equal(role, LiveHud.Placed(role, true, shortcuts: false));

        Assert.True(HudFrame.KeyShown(hud, TgKeyButton.Run));
        hud.KeyButtonsHidden.Add(TgKeyButton.Run);
        Assert.False(HudFrame.KeyShown(hud, TgKeyButton.Run));
        hud.ShowStatusShortcuts = true;
        hud.KeyButtons = false;
        var visible = Art.Keys.Where(k => HudFrame.KeyShown(hud, k)).ToHashSet();
        Assert.Equal(TgKeyButton.FloorChanger, Assert.Single(visible));
        hud.KeyButtonsHidden.Add(TgKeyButton.FloorChanger);
        Assert.False(HudFrame.KeyShown(hud, TgKeyButton.FloorChanger));
    }

    [Theory]
    [InlineData(DockSide.Left)]
    [InlineData(DockSide.Right)]
    public void Floor_without_a_key_row_keeps_the_scaled_theme_art_and_both_click_directions(DockSide side)
    {
        var options = new PlayOptions();
        options.Sizes.SetIconPercent("zone", 125);
        var metrics = options.HudMetricsAt(1920, 1080);
        var floor = new HashSet<TgKeyButton> { TgKeyButton.FloorChanger };
        var dock = HudFrame.Docked(metrics, 0, 180, 360, side, keys: false, visibleKeys: floor);
        var place = Assert.Single(HudFrame.KeyRowPlaces(dock, Art));
        Assert.Equal(TgKeyButton.FloorChanger, place.Key);
        Assert.Equal((80f, 40f, dock.ZoneSelector.Top), (place.Value.Width, place.Value.Height, place.Value.Bottom));
        HudRect language = LiveHud.DrawnPart(LiveHudRole.Language, dock.UtilitySquare(LiveHudRole.Language));
        Assert.Equal(40f, language.Width);
        Separate(dock.World, dock.ZoneSelector, place.Value, language);

        var sprite = new Raster(32, 32);
        for (int y = 8; y < 24; y++)
        for (int x = 0; x < 32; x++)
            sprite.Pixels[(y * 32 + x) * 4 + 3] = 255;
        HudRect picture = HudFrame.KeyPicture(place.Value, new HudRect(0, 8, 32, 16), 32, 32, 0, 0);
        float mid = place.Value.Left + 40f;
        var picker = new HudPicker(new Surface(new HudDrawn(5, picture, sprite, 0, 0, null, mid)));
        Assert.Equal((byte)8, picker.PickScreen(mid - 1, place.Value.Top + 4).IconY);
        Assert.Equal((byte)24, picker.PickScreen(mid, place.Value.Top + 4).IconY);
        Assert.Equal(PickHit.None, picker.PickScreen(mid, place.Value.Top - 1));
        Assert.Equal(PickHit.None, picker.PickScreen(mid, place.Value.Bottom));
        var vertical = HudFrame.Docked(metrics, 0, 180, 360, side, visibleKeys: floor, floorSquare: true);
        Assert.Equal(vertical.ZoneSelector.Width, vertical.FloorChanger.Height);
        Assert.Equal(vertical.ZoneSelector.Top, vertical.FloorChanger.Bottom);
    }

    [Fact]
    public void Upstream_scales_individual_icons_once_and_picks_the_new_doll_and_selector_pixels()
    {
        var options = new PlayOptions();
        var metrics = options.HudMetricsAt(1920, 1080);
        LiveHudLayout initial = LiveHud.Layout(metrics, human: true);
        Assert.Equal((68f, 54f, 54f, 54f), (initial.Doll.Width, initial.Health.Width, initial.Mood.Width, initial.Stamina.Width));
        options.Sizes.SetIconPercent("doll", 75);
        options.Sizes.SetIconPercent("health", 125);
        options.Sizes.SetIconPercent("move", 75);
        options.Sizes.SetIconPercent("combat", 125);
        options.Sizes.SetIconPercent("zone", 125);
        LiveHudLayout layout = LiveHud.Layout(metrics, human: true);
        HudRect At(LiveHudRole role) => LiveHud.CornerSquare(role, metrics, layout).Value;
        HudRect zone = At(LiveHudRole.ZoneSelector);
        Assert.Equal((51f, 68f, 54f, 54f), (layout.Doll.Width, layout.Health.Width, layout.Mood.Width, layout.Stamina.Width));
        Assert.Equal(layout.Health.Left, layout.Left);
        Assert.Equal((45f, 75f, 80f), (At(LiveHudRole.MoveIntent).Width, At(LiveHudRole.CombatToggle).Width, zone.Width));
        var picker = new HudPicker(new Surface(LiveHud.DollDrawn(1, layout), new HudDrawn(2, zone, null, 0, 0)));
        foreach ((long id, HudRect cell) in new[] { (1L, layout.Doll), (2L, zone) })
        {
            PickHit hit = picker.PickScreen(cell.Left + cell.Width / 4, cell.Top + cell.Height * 3 / 4);
            Assert.Equal((id, (byte)9, (byte)8), (hit.Id, hit.IconX, hit.IconY));
            Assert.Equal(PickHit.None, picker.PickScreen(cell.Right, cell.Top + 1));
        }
    }

    [Theory]
    [InlineData(1920, 1080, 100)]
    [InlineData(1280, 720, 125)]
    [InlineData(1024, 768, 125)]
    [InlineData(960, 540, 75)]
    public void Corner_quarters_short_buttons_and_vitals_fit_without_stealing_each_others_pixels(int width, int height, int overall)
    {
        var options = new PlayOptions();
        options.Sizes.Overall = overall;
        foreach (string id in new[] { "zone", "pull", "rest", "move", "stamina" })
            options.Sizes.SetIconPercent(id, 125);
        options.Sizes.SetIconPercent("resist", 75);
        var metrics = options.HudMetricsAt(width, height);
        var layout = LiveHud.Layout(metrics, human: true);
        Assert.True(layout.Vitals);
        var parts = new List<HudRect> { layout.Doll, layout.Health, layout.Mood, layout.Stamina };
        foreach (var role in Enum.GetValues<LiveHudRole>().Where(LiveHud.InCorner))
            parts.Add(LiveHud.DrawnPart(role, LiveHud.CornerSquare(role, metrics, layout).Value));
        Separate(new HudRect(0, 0, width, height), parts.ToArray());
    }

    [Theory]
    [InlineData(DockSide.Right, 450, 0, 0)]
    [InlineData(DockSide.Left, 900, 0, 0)]
    [InlineData(DockSide.Left, 0, 100, 970)]
    [InlineData(DockSide.Right, 0, 330, 40)]
    [InlineData(DockSide.Right, 0, 980, 60)]
    public void Docked_and_floating_status_fit_mixed_sizes_and_keep_each_shortcut_in_its_column(DockSide side, int bar, int width, int height)
    {
        var options = new PlayOptions();
        options.Sizes.SetIconPercent("pull", 75);
        options.Sizes.SetIconPercent("throw", 125);
        options.Sizes.SetIconPercent("mood", 75);
        options.Sizes.SetIconPercent("combat", 125);
        var metrics = options.HudMetricsAt(1920, 1080);
        var arrangement = new HudArrangement();
        if (width > 0)
        {
            Assert.True(arrangement.PopOut(HudModule.Status, (1800, 900)));
            arrangement.Resize(HudModule.Status, (width, height));
        }
        var dock = HudFrame.Docked(metrics, bar, 180, 360, side, arrangement: arrangement, keys: true, visibleKeys: Art.Keys.ToHashSet());
        Assert.NotNull(dock);
        Assert.Equal(bar == 900, dock.KeysFlat);
        var places = HudFrame.KeyRowPlaces(dock, Art);
        Assert.Equal(Art.Count, places.Count);
        Assert.Equal((68f, 54f, 41f, 74f), (dock.Vitals.Doll.Width, dock.Vitals.Health.Width, dock.Vitals.Mood.Width, dock.Combat.Width));
        Assert.Equal((44f, 74f), (places[TgKeyButton.Pull].Width, places[TgKeyButton.Throw].Width));
        Assert.True(places[TgKeyButton.Pull].Bottom < places[TgKeyButton.Throw].Top);
        var cells = new List<HudRect> { dock.Vitals.Doll, dock.Vitals.Health, dock.Vitals.Mood, dock.Vitals.Stamina, dock.Combat };
        cells.AddRange(places.Where(p => p.Key != TgKeyButton.FloorChanger).Select(p => p.Value));
        Separate(dock.Status, cells.ToArray());
        if (width > 0)
        {
            Assert.Equal(4, dock.KeyCells.Count);
            Assert.True(dock.Of(HudModule.Status).Heading.Top >= 0);
            Separate(dock.World, dock.Status, dock.ZoneSelector, dock.FloorChanger);
            Assert.Equal(width < 980, dock.Vitals.Doll.Bottom < dock.KeyCells[3].Top);
        }
    }

    private static HudDrawn ShortButton(long id, HudRect place)
    {
        var shortButton = new Raster(32, 32);
        for (int y = 8; y < 21; y++)
        for (int x = 0; x < 32; x++)
            shortButton.Pixels[(y * 32 + x) * 4 + 3] = 255;
        var picture = HudFrame.KeyPicture(place, new HudRect(0, 8, 32, 13), 32, 32, 0, 0);
        return new HudDrawn(id, picture, shortButton, 0, 0);
    }

    [Theory]
    [InlineData(DockSide.Left, false)]
    [InlineData(DockSide.Right, false)]
    [InlineData(DockSide.Left, true)]
    [InlineData(DockSide.Right, true)]
    public void Docked_status_wraps_each_column_at_its_own_width_and_picks_the_pair_together(DockSide side, bool legacy)
    {
        var options = legacy ? PlayOptions.Parse("options_version=11\nui_scale=125\n") : new PlayOptions();
        var metrics = options.HudMetricsAt(1920, 1080);
        var visible = Art.Keys.ToHashSet();
        foreach (VitalsSize size in Enum.GetValues<VitalsSize>())
        {
            DockedLayout At(float width) => HudFrame.Docked(metrics, width, 180, 360, side, keys: true, vitals: size, visibleKeys: visible);
            var wide = At(1000);
            Assert.True(wide.KeysFlat);
            float inset = wide.Vitals.Doll.Left - wide.Bar.Left;
            float threshold = wide.KeyCells[1].Right - wide.Bar.Left + inset;
            var narrow = At(threshold - 1);
            var exact = At(threshold);
            Assert.False(exact.KeysFlat);
            Assert.Equal(narrow.KeyCells[0].Top, narrow.Combat.Top);
            Assert.Equal(narrow.Vitals.Doll.Left, narrow.KeyCells[1].Left);
            Assert.True(narrow.KeyCells[1].Top > narrow.KeyCells[0].Bottom);
            Assert.Equal(exact.Combat.Top, exact.KeyCells[1].Top);
            Assert.Equal(exact.Vitals.Doll.Left, exact.KeyCells[2].Left);
            Assert.True(exact.KeyCells[2].Top > exact.KeyCells[1].Bottom);
            Assert.True(wide.Status.Height < exact.Status.Height);
            foreach (var dock in new[] { narrow, exact })
            {
                Assert.Equal(wide.Vitals.Health.Width, dock.Vitals.Health.Width);
                Assert.Equal(wide.Combat.Width, dock.Combat.Width);
                Assert.Equal(default, dock.StatusMost);
                Separate(dock.Bar, dock.Status, dock.Of(HudModule.Pane).Body, dock.Chat);
                var cells = new[] { dock.Info, dock.Vitals.Doll, dock.Vitals.Health, dock.Vitals.Mood, dock.Vitals.Stamina, dock.Combat };
                Separate(dock.Status, cells.Concat(dock.KeyCells.Values).ToArray());
                Separate(dock.Status, cells.Concat(dock.KeyTargets.Values).ToArray());
                var places = HudFrame.KeyRowPlaces(dock, Art);
                Separate(dock.World, dock.ZoneSelector, dock.FloorChanger);
                HudRect pull = places[TgKeyButton.Pull], toss = places[TgKeyButton.Throw];
                Separate(dock.KeyCells[1], pull, toss);
                var picker = new HudPicker(new Surface(ShortButton(1, pull), ShortButton(2, toss), LiveHud.DollDrawn(3, dock.Vitals),
                    new HudDrawn(4, dock.Combat, null, 0, 0)));
                Assert.Equal(1L, picker.PickScreen(pull.Left + 2, pull.Bottom - 1).Id);
                Assert.Equal(2L, picker.PickScreen(toss.Left + 2, toss.Top + 1).Id);
                Assert.Equal(PickHit.None, picker.PickScreen(toss.Left + 2, toss.Top - 1));
                Assert.Equal(3L, picker.PickScreen(dock.Vitals.Doll.Left + 2, dock.Vitals.Doll.Top + 2).Id);
                Assert.Equal(4L, picker.PickScreen(dock.Combat.Right - 2, dock.Combat.Bottom - 2).Id);
            }
        }
    }

    [Theory]
    [InlineData(DockSide.Left)]
    [InlineData(DockSide.Right)]
    public void Redocking_uses_the_bar_width_and_manual_height_without_spending_the_chat_split(DockSide side)
    {
        var options = new PlayOptions();
        var metrics = options.HudMetricsAt(1920, 1080);
        var hud = options.Hud;
        hud.Layout = HudLayoutKind.Docked;
        var arrangement = hud.Arrangement;
        Assert.True(arrangement.PopOut(HudModule.Status, (0, 50)));
        arrangement.Resize(HudModule.Status, (140, 800));
        DockedLayout At(HudArrangement modules, int width = 0, int height = 0) => HudFrame.Docked(metrics, width, 180, 360, side,
            arrangement: modules, keys: true, mapHeightPercent: hud.MapHeightPercent, statusHeightPercent: height,
            chatHeightPercent: hud.DockChatHeightPercent, visibleKeys: Art.Keys.ToHashSet());
        var candidate = arrangement.WithDocked(HudModule.Status);
        Assert.Null(HudFrame.DockRefusal(At(candidate), HudModule.Status, At(new HudArrangement()).MapCut, hud.DockChatShown));
        arrangement.Take(candidate);
        Assert.True(At(arrangement).Of(HudModule.Status).Docked);
        hud.ChatHeightPercent = 42;
        hud.MapHeightPercent = 25;
        var automatic = At(arrangement);
        Assert.True(automatic.Combat.Left > automatic.Vitals.Stamina.Right);
        Assert.Equal(automatic.Vitals.Doll.Left, automatic.KeyCells[0].Left);
        var manual = At(arrangement, 450, 30);
        Assert.Equal(324f, manual.Status.Height);
        Assert.Equal(manual.Combat.Top, manual.KeyCells[0].Top);
        Assert.Equal(manual.Vitals.Doll.Left, manual.KeyCells[1].Left);
        Assert.True(manual.Status.Height > automatic.Status.Height);
        var wide = At(arrangement, 800, 30);
        Assert.True(wide.KeysFlat);
        Assert.Equal(manual.Status.Height, wide.Status.Height);
        foreach (var dock in new[] { automatic, manual, wide })
        {
            Assert.Equal(454f, dock.Chat.Height);
            Assert.Equal(270f, dock.Of(HudModule.Pane).Body.Height + dock.MapCut);
            Assert.True(dock.Info.Bottom < dock.Vitals.Doll.Top);
            Assert.Equal(8f, dock.Status.Bottom - Math.Max(dock.Vitals.Doll.Bottom, dock.Keys.Bottom));
            Separate(dock.Bar, dock.Status, dock.Of(HudModule.Pane).Body, dock.Chat);
        }
    }

    [Theory]
    [InlineData(DockSide.Left)]
    [InlineData(DockSide.Right)]
    public void Oversized_docked_icons_wrap_across_vitals_then_fit_above_automatic_chat(DockSide side)
    {
        var options = new PlayOptions { VitalsScalePercent = 200, CornerScalePercent = 200 };
        options.Sizes.SetIconPercent("swap", 75);
        var metrics = options.HudMetricsAt(1920, 1080);
        var dock = HudFrame.Docked(metrics, 420, 180, 360, side, infoOpen: true, keys: true, vitals: VitalsSize.Large,
            visibleKeys: Art.Keys.ToHashSet());
        Assert.True(dock.Vitals.Stamina.Top > dock.Vitals.Doll.Bottom);
        Assert.True(dock.Info.Height >= MathF.Ceiling(HudFrame.InfoFolded * UiTokens.Unit(metrics)));
        Assert.True(dock.Chat.Height >= 516f);
        Assert.True(dock.Minimap.Height > 0f);
        Separate(dock.Bar, dock.Status, dock.Of(HudModule.Pane).Body, dock.Chat);
        var cells = new[] { dock.Info, dock.Vitals.Doll, dock.Vitals.Health, dock.Vitals.Mood, dock.Vitals.Stamina, dock.Combat };
        Separate(dock.Status, cells.Concat(dock.KeyCells.Values).ToArray());
        Separate(dock.Status, cells.Concat(dock.KeyTargets.Values).ToArray());
        var places = HudFrame.KeyRowPlaces(dock, Art);
        Assert.True(places[TgKeyButton.Swap].Width < places[TgKeyButton.Drop].Width);
        Separate(dock.KeyCells[3], places[TgKeyButton.Drop], places[TgKeyButton.Swap]);
    }

    [Theory]
    [InlineData(420, 50, 9)]
    [InlineData(390, 75, 13)]
    public void An_overcommitted_chat_split_keeps_both_shortcuts_inside_the_smallest_column(int width, int cornerScale, int hitHeight)
    {
        var options = new PlayOptions { VitalsScalePercent = 200, CornerScalePercent = cornerScale };
        options.Hud.ChatHeightPercent = 100;
        options.Sizes.SetIconPercent("doll", 125);
        options.Sizes.SetIconPercent("pull", 75);
        options.Sizes.SetIconPercent("throw", 75);
        var dock = HudFrame.Docked(options.HudMetricsAt(1920, 1080), width, 180, 360, keys: true,
            chatHeightPercent: options.Hud.DockChatHeightPercent, visibleKeys: Art.Keys.ToHashSet());
        var places = HudFrame.KeyRowPlaces(dock, Art);
        Assert.Equal(100, options.Hud.ChatHeightPercent);
        Assert.True(dock.Chat.Height >= ChatPlace.MinHeight);
        Assert.Equal(width == 420, dock.KeysFlat);
        Separate(dock.Bar, dock.Status, dock.Of(HudModule.Pane).Body, dock.Chat);
        Separate(dock.KeyCells[1], dock.KeyTargets[TgKeyButton.Pull], dock.KeyTargets[TgKeyButton.Throw]);
        HudRect pull = places[TgKeyButton.Pull], toss = places[TgKeyButton.Throw];
        Separate(dock.KeyCells[1], pull, toss);
        var picker = new HudPicker(new Surface(ShortButton(1, pull), ShortButton(2, toss)));
        Assert.Equal((float)hitHeight, pull.Height);
        Assert.Equal((float)hitHeight, toss.Height);
        for (int y = 0; y < hitHeight; y++)
        {
            Assert.Equal(1L, picker.PickScreen(pull.Left + 2, pull.Top + y + 0.5f).Id);
            Assert.Equal(2L, picker.PickScreen(toss.Left + 2, toss.Top + y + 0.5f).Id);
        }
        Assert.Equal(PickHit.None, picker.PickScreen(pull.Left + 2, pull.Bottom + 0.5f));
    }

    [Theory]
    [InlineData(DockSide.Left, true)]
    [InlineData(DockSide.Right, true)]
    [InlineData(DockSide.Left, false)]
    [InlineData(DockSide.Right, false)]
    public void First_status_popout_keeps_both_bands_clear_of_targeting_before_any_resize(DockSide side, bool large)
    {
        var options = new PlayOptions();
        options.Hud.Layout = HudLayoutKind.Docked;
        options.Hud.DockEquipment = false;
        if (large)
        {
            options.UiScalePercent = 250;
            options.VitalsScalePercent = 200;
            options.CornerScalePercent = 200;
        }
        var metrics = options.HudMetricsAt(1920, 1080);
        var arrangement = new HudArrangement();
        Assert.True(arrangement.PopOut(HudModule.Status, (0, 555)));
        var dock = HudFrame.Docked(metrics, 800, 180, 360, side, arrangement: arrangement, keys: true,
            vitals: large ? VitalsSize.Large : VitalsSize.Normal, visibleKeys: Art.Keys.ToHashSet(),
            beltCells: false, wornTab: false, actionBar: false);
        Assert.NotNull(dock);
        Assert.Equal(800f, dock.Bar.Width);
        Assert.Equal(default, dock.StatusMost);
        Assert.Null(dock.KeyCells);
        Assert.False(dock.KeysFlat);
        Assert.True(dock.Vitals.Doll.Bottom < dock.Combat.Top);
        var zone = dock.ZoneSelector;
        var column = new HudRect(zone.Left, dock.FloorChanger.Top - zone.Width, zone.Width, 2 * zone.Width + dock.FloorChanger.Height);
        Separate(dock.World, dock.Of(HudModule.Status).Heading, dock.Status, column);
        var places = HudFrame.KeyRowPlaces(dock, Art);
        Assert.Equal(Art.Count, places.Count);
        var cells = new[] { dock.Vitals.Doll, dock.Vitals.Health, dock.Vitals.Mood, dock.Vitals.Stamina, dock.Combat };
        Separate(dock.Status, cells.Concat(dock.KeyTargets.Values).ToArray());
        Separate(dock.Status, cells.Concat(places.Where(p => p.Key != TgKeyButton.FloorChanger).Select(p => p.Value)).ToArray());
        Separate(dock.FloorChanger, places[TgKeyButton.FloorChanger]);

        if (large)
        {
            var picker = new HudPicker(new Surface(new HudDrawn(1, zone, null, 0, 0),
                new HudDrawn(2, places[TgKeyButton.Drop], null, 0, 0), new HudDrawn(3, places[TgKeyButton.Swap], null, 0, 0)));
            Assert.Equal(1L, picker.PickScreen(side == DockSide.Right ? 950 : 970, 920).Id);
        }
        else
        {
            Assert.Equal((68f, 59f, 555f), (dock.Vitals.Doll.Width, dock.Combat.Width, dock.Status.Top));
            Assert.Equal(side == DockSide.Right ? 0f : metrics.Width - dock.Status.Width, dock.Status.Left);
        }
    }

    [Theory]
    [InlineData(DockSide.Left, 900)]
    [InlineData(DockSide.Right, 900)]
    [InlineData(DockSide.Left, 40)]
    [InlineData(DockSide.Right, 40)]
    public void Oversized_wrapped_status_keeps_the_heading_and_last_pair_in_the_view(DockSide side, int height)
    {
        var options = new PlayOptions { UiScalePercent = 250, VitalsScalePercent = 200, CornerScalePercent = 200 };
        if (height == 40)
            options.Sizes.SetIconPercent("drop", 75);
        var metrics = options.HudMetricsAt(1920, 1080);
        var arrangement = new HudArrangement();
        Assert.True(arrangement.PopOut(HudModule.Status, (side == DockSide.Right ? 1900 : 0, 1050)));
        arrangement.Resize(HudModule.Status, (800, height));
        var vitals = new HashSet<LiveHudRole> { LiveHudRole.Doll, LiveHudRole.Health, LiveHudRole.Mood,
            LiveHudRole.Stamina, LiveHudRole.CombatToggle };
        var dock = HudFrame.Docked(metrics, 1056, 180, 360, side, arrangement: arrangement, keys: true,
            vitals: VitalsSize.Large, visibleKeys: Art.Keys.ToHashSet(), visibleVitals: vitals);
        Assert.NotNull(dock);
        Assert.Equal(1056f, dock.Bar.Width);
        Assert.Equal(4, dock.KeyCells.Count);
        Assert.Equal(dock.StatusMost.Width, dock.Status.Width);
        Assert.True(dock.Status.Height <= dock.StatusMost.Height);
        HudRect heading = dock.Of(HudModule.Status).Heading;
        HudRect zone = dock.ZoneSelector;
        var column = new HudRect(zone.Left, dock.FloorChanger.Top - zone.Width, zone.Width, 2 * zone.Width + dock.FloorChanger.Height);
        Separate(dock.World, heading, dock.Status, column);

        var cells = new[] { dock.Vitals.Doll, dock.Vitals.Health, dock.Vitals.Mood, dock.Vitals.Stamina, dock.Combat };
        Separate(dock.Status, cells.Concat(dock.KeyCells.Values).ToArray());
        Separate(dock.Status, cells.Concat(dock.KeyTargets.Values).ToArray());
        var places = HudFrame.KeyRowPlaces(dock, Art);
        Assert.Equal(Art.Count, places.Count);
        Separate(dock.Status, cells.Concat(places.Where(p => p.Key != TgKeyButton.FloorChanger).Select(p => p.Value)).ToArray());
        HudRect last = dock.KeyCells[3], drop = places[TgKeyButton.Drop], swap = places[TgKeyButton.Swap];
        Separate(last, dock.KeyTargets[TgKeyButton.Drop], dock.KeyTargets[TgKeyButton.Swap]);
        Separate(last, drop, swap);
        Assert.Equal(height == 40, drop.Width < swap.Width);
        var picker = new HudPicker(new Surface(new HudDrawn(1, drop, null, 0, 0), new HudDrawn(2, swap, null, 0, 0)));
        Assert.Equal(1L, picker.PickScreen(drop.Left + 1, drop.Bottom - 1).Id);
        Assert.Equal(2L, picker.PickScreen(swap.Left + 1, swap.Bottom - 1).Id);
        Assert.Equal(PickHit.None, picker.PickScreen(swap.Left + 1, swap.Bottom));
    }

    [Fact]
    public void Overall_and_the_advanced_scales_apply_once_and_other_sliders_leave_the_corner_alone()
    {
        var options = new PlayOptions();
        options.Sizes.Overall = 120;
        options.Sizes.SetIconPercent("combat", 125);
        options.Sizes.SetIconPercent("zone", 75);
        options.Sizes.SetIconPercent("mood", 75);
        (float Combat, float Zone, float Mood) Measure()
        {
            var metrics = options.HudMetricsAt(1280, 720);
            var layout = LiveHud.Layout(metrics, true);
            return (LiveHud.CornerSquare(LiveHudRole.CombatToggle, metrics, layout).Value.Width,
                LiveHud.CornerSquare(LiveHudRole.ZoneSelector, metrics, layout).Value.Width, layout.Mood.Width);
        }
        var original = Measure();
        Assert.Equal((60f, 38f, 32f), original);
        options.Sizes.Inventory = 135;
        options.Sizes.Actions = 75;
        options.Sizes.Minimap = 125;
        options.Sizes.Chat = 125;
        Assert.Equal(original, Measure());
        options.VitalsScalePercent = 140;
        options.CornerScalePercent = 70;
        Assert.Equal((40f, 26f, 65f), Measure());
    }

    [Theory]
    [InlineData(DockSide.Left, 1080, HudLayoutKind.Upstream)]
    [InlineData(DockSide.Right, 1080, HudLayoutKind.Upstream)]
    [InlineData(DockSide.Left, 1024, HudLayoutKind.Docked)]
    [InlineData(DockSide.Right, 1024, HudLayoutKind.Docked)]
    public void The_selector_and_utilities_stay_clear_of_the_worn_panel_and_hands_on_a_narrow_view(DockSide side, int width, HudLayoutKind layout)
    {
        var options = new PlayOptions();
        options.Hud.Layout = layout;
        options.Sizes.Overall = 125;
        options.Sizes.Inventory = 135;
        options.Sizes.SetIconPercent("zone", 125);
        var metrics = options.HudMetricsAt(width, 720);
        var dock = HudFrame.Docked(metrics, 480, 180, 200, side, wornOpen: true, keys: true, beltCells: true,
            visibleKeys: Art.Keys.ToHashSet(), floorSquare: true);
        Assert.NotNull(dock);
        var hands = LiveHud.Hands(metrics, true, true, LiveHud.Layout(metrics, human: true), 1f,
            arrangement: HandsArrangement.Together, storageEnds: true, within: dock.HandsRoom, beltCells: true, wornTab: dock.WornTab);
        var zone = dock.ZoneSelector;
        var column = new HudRect(zone.Left, dock.FloorChanger.Top - zone.Width, zone.Width, zone.Width * 3);
        Assert.True(zone.Width >= 32f);
        Assert.True(dock.WornCell >= 32f);
        Assert.Equal(dock.WornTab.Left, dock.Worn.Left);
        Assert.Equal(3 * dock.WornCell + 2 * dock.WornGap, dock.Worn.Width);
        Separate(dock.World, column, dock.Worn, dock.WornTab);
        Assert.True(side == DockSide.Right ? column.Left >= dock.ViewMiddleX : column.Right <= dock.ViewMiddleX);
        Assert.Equal(default, hands.BeltItems);
        foreach (var occupied in new[] { dock.Worn, dock.WornTab, hands.Left, hands.Right, hands.Hotbar, LiveHud.HintSpan(metrics, hands) })
            if (occupied.Width > 0f)
                Assert.True(column.Right <= occupied.Left || column.Left >= occupied.Right || column.Top >= occupied.Bottom
                    || column.Bottom <= occupied.Top, $"{column} overlaps {occupied}");
    }

    [Fact]
    public void A_missing_vital_and_hidden_shortcut_leave_no_pick_and_the_other_half_keeps_its_size()
    {
        var options = new PlayOptions();
        options.Sizes.SetIconPercent("throw", 75);
        var metrics = options.HudMetricsAt(1920, 1080);
        var visible = new HashSet<TgKeyButton> { TgKeyButton.Pull, TgKeyButton.Throw };
        var vitals = new HashSet<LiveHudRole> { LiveHudRole.Doll, LiveHudRole.Stamina };
        DockedLayout Layout() => HudFrame.Docked(metrics, 0, 180, 360, keys: true, visibleKeys: visible, visibleVitals: vitals);
        var before = HudFrame.KeyRowPlaces(Layout(), Art);
        visible.Remove(TgKeyButton.Pull);
        var after = Layout();
        var single = Assert.Single(HudFrame.KeyRowPlaces(after, Art));
        Assert.Equal(TgKeyButton.Throw, single.Key);
        Assert.Equal(before[TgKeyButton.Throw].Width, single.Value.Width);
        Assert.Equal(default, after.Vitals.Mood);
        Assert.Equal(default, after.Vitals.Health);
        Assert.Equal(default, after.Combat);
        Assert.Equal(after.Vitals.Doll.Left, after.Vitals.Left);
        Separate(after.Status, after.Vitals.Doll, after.Vitals.Stamina, single.Value);
    }

    [Fact]
    public void Legacy_sizes_keep_the_original_dimensions_while_docked_rows_wrap_and_narrow_windows_keep_the_fallback()
    {
        var options = PlayOptions.Parse("options_version=11\nui_scale=125\n");
        var metrics = options.HudMetricsAt(1920, 1080);
        var bare = metrics with { Sizes = null };
        Assert.Equal(LiveHud.Layout(bare, true), LiveHud.Layout(metrics, true));
        var dock = HudFrame.Docked(metrics, 0, 180, 200, keys: true);
        var original = HudFrame.Docked(bare, 0, 180, 200, keys: true);
        Assert.Equal((original.Vitals.Doll.Width, original.Vitals.Health.Width, original.Combat.Width, original.KeyCell, original.ZoneSelector),
            (dock.Vitals.Doll.Width, dock.Vitals.Health.Width, dock.Combat.Width, dock.KeyCell, dock.ZoneSelector));
        Assert.True(dock.Combat.Left > dock.Vitals.Stamina.Right);
        Assert.Equal(dock.Vitals.Doll.Left, dock.KeyCells[0].Left);
        options.Sizes.SetIconPercent("health", 125);
        Assert.Equal(dock.Vitals.Health.Width * 1.25f, HudFrame.Docked(metrics, 0, 180, 200, keys: true).Vitals.Health.Width);
        Assert.Null(HudFrame.Docked(new PlayOptions().HudMetricsAt(420, 720), 0, 180, 200));
    }
}
