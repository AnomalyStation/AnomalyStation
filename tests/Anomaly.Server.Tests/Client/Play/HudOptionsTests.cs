using System.Collections.Generic;
using System.IO;
using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>The HUD's own options (<see cref="HudOptions"/>): their <c>hud.</c> lines in the options file.</summary>
public class HudOptionsTests
{
    private static string ShippedDefaults([System.Runtime.CompilerServices.CallerFilePath] string here = "")
    {
        string dir = Path.GetDirectoryName(here);
        while (!File.Exists(Path.Combine(dir, "AnomalyStation.sln")))
            dir = Path.GetDirectoryName(dir);
        return File.ReadAllText(Path.Combine(dir, "godot", "default-options.cfg"));
    }

    // the defaults write no hud. line: a file that never set one loads and saves as before
    [Fact]
    public void AnOptionsFileWithoutHudLinesSavesWithoutThem()
    {
        var errors = new List<string>();
        PlayOptions shipped = PlayOptions.Parse(ShippedDefaults(), errors);
        Assert.Empty(errors);
        Assert.DoesNotContain("hud.", shipped.ToText());
        Assert.DoesNotContain("hud.", new PlayOptions().ToText());
    }

    [Fact]
    public void DockedLayoutRoundTripsIndependentlyOfCompactAndHands()
    {
        var errors = new List<string>();
        PlayOptions old = PlayOptions.Parse("hud.containers=compact\nhud.hands=together\n", errors);
        Assert.Equal(HudLayoutKind.Upstream, old.Hud.Layout);
        Assert.Equal(0, old.Hud.PanelWidth);

        old.Hud.Layout = HudLayoutKind.Docked;
        old.Hud.PanelWidth = 540;
        PlayOptions saved = PlayOptions.Parse(old.ToText(), errors);
        Assert.Equal(HudLayoutKind.Docked, saved.Hud.Layout);
        Assert.Equal(540, saved.Hud.PanelWidth);
        Assert.Equal(ContainerView.Compact, saved.Hud.Containers);
        Assert.Equal(HandsArrangement.Together, saved.Hud.Hands);

        saved.Hud.Layout = HudLayoutKind.Upstream;
        PlayOptions current = PlayOptions.Parse(saved.ToText(), errors);
        Assert.Equal(HudLayoutKind.Upstream, current.Hud.Layout);
        Assert.Equal(540, current.Hud.PanelWidth);
        Assert.Empty(errors);
    }

    [Fact]
    public void HidingTheActionBarPreservesEmptySlotsAndInventoryVisibility()
    {
        var errors = new List<string>();
        PlayOptions options = PlayOptions.Parse("hud.action_row=all\n", errors);
        Assert.True(options.Hud.ActionBar);
        options.Hud.ActionBar = false;
        PlayOptions saved = PlayOptions.Parse(options.ToText(), errors);
        Assert.Empty(errors);
        Assert.False(saved.Hud.ActionBar);
        Assert.True(saved.Hud.ActionRow);
        Assert.True(saved.Hud.RowFor(false).Equipment);
        Assert.False(saved.Hud.BeltCellsShown);
        saved.Hud.ActionBar = true;
        Assert.DoesNotContain("hud.action_bar", saved.ToText());
    }

    [Theory]
    [InlineData(HudLayoutKind.Upstream)]
    [InlineData(HudLayoutKind.Docked)]
    public void IgnoringTheRetiredBeltSwitchPreservesTheEquipmentAndActionChoices(HudLayoutKind layout)
    {
        var errors = new List<string>();
        var options = new PlayOptions();
        options.Hud.Layout = layout;
        options.Hud.SetBeltContents(true, beltHotbar: false);
        HudOptions saved = PlayOptions.Parse(options.ToText(), errors).Hud;
        Assert.Empty(errors);
        Assert.False(saved.BeltCellsShown);
        Assert.True(saved.ActionBar);
        Assert.True(saved.RowFor(false).Equipment);
        Assert.True(saved.RowFor(true).Equipment);
        saved.Layout = layout == HudLayoutKind.Upstream ? HudLayoutKind.Docked : HudLayoutKind.Upstream;
        Assert.False(saved.BeltCellsShown);
    }

    [Theory]
    [InlineData("shown")]
    [InlineData("hidden")]
    public void RetiredContentsPreferencesDoNotOverrideEquipment(string old)
    {
        var errors = new List<string>();
        var options = PlayOptions.Parse($"hud.belt_cells={old}\nhud.upstream_belt_cells={old}\n", errors);
        Assert.DoesNotContain("belt_cells=", options.ToText());
        foreach (HudLayoutKind layout in new[] { HudLayoutKind.Upstream, HudLayoutKind.Docked })
        {
            options.Hud.Layout = layout;
            Assert.True(options.Hud.RowFor(false).Equipment);
            Assert.False(options.Hud.RowFor(true).Contents);
            Assert.Equal(options.Hud.RowFor(false), options.Hud.RowFor(true));
        }
        options.Hud.DockEquipment = options.Hud.UpstreamEquipment = false;
        var saved = PlayOptions.Parse(options.ToText(), errors).Hud;
        Assert.Empty(errors);
        Assert.False(saved.RowFor(true).Equipment);
        saved.Layout = HudLayoutKind.Upstream;
        Assert.False(saved.RowFor(false).Equipment);
    }

    // the retired public dock saved its own lines; they load without an error and nothing of them is kept
    [Fact]
    public void ARetiredPublicDockLineLoadsWithoutError()
    {
        var errors = new List<string>();
        PlayOptions options = PlayOptions.Parse(
            "hud.layout=current\nhud.dock_width=540\nhud.dock_order=map,status,chat\nhud.dock_locked=on\nhud.dock_vitals=125\n"
            + "hud.dock_height.map=224\nhud.dock_float.status=42,96\n", errors);
        Assert.Empty(errors);
        Assert.Equal(HudLayoutKind.Upstream, options.Hud.Layout);
        Assert.DoesNotContain("dock_", options.ToText());
    }

    [Fact]
    public void DockedPaneHeightsLockAndLooksRoundTrip()
    {
        var errors = new List<string>();
        var options = new PlayOptions();
        HudOptions hud = options.Hud;
        (hud.Layout, hud.MapHeightPercent, hud.StatusHeightPercent, hud.ChatHeightPercent, hud.PanesLocked) = (HudLayoutKind.Docked, 30, 20, 40, true);
        (hud.BarSide, hud.ViewCentre, hud.VitalsSize, hud.ChatText) = (DockSide.Left, ViewCentring.Screen, VitalsSize.Large, 20);
        hud.KeyButtonsHidden.Add(TgKeyButton.FloorChanger);

        HudOptions saved = PlayOptions.Parse(options.ToText(), errors).Hud;
        Assert.Empty(errors);
        Assert.Equal((30, 20, 40, true), (saved.MapHeightPercent, saved.StatusHeightPercent, saved.ChatHeightPercent, saved.PanesLocked));
        Assert.Equal((DockSide.Left, ViewCentring.Screen, VitalsSize.Large, 20), (saved.BarSide, saved.ViewCentre, saved.VitalsSize, saved.ChatText));
        Assert.Contains(TgKeyButton.FloorChanger, saved.KeyButtonsHidden);
    }

    [Fact]
    public void ChangingBeltHandPlacementPreservesLegacySlotKeyHandSize()
    {
        var errors = new List<string>();
        PlayOptions options = PlayOptions.Parse("hud.hands=together\n", errors);
        Assert.Equal(HandsArrangement.Together, options.Hud.HandBoxSize(false));
        options.Hud.SetBeltHandPlacement(HandsArrangement.Split);
        options.Hud.Layout = HudLayoutKind.Docked;
        PlayOptions saved = PlayOptions.Parse(options.ToText(), errors);
        Assert.Empty(errors);
        Assert.Equal(HandsArrangement.Split, saved.Hud.HandBoxSize(true));
        Assert.Equal(HandsArrangement.Together, saved.Hud.HandBoxSize(false));
        Assert.Equal(HudLayoutKind.Docked, saved.Hud.Layout);
    }

    [Fact]
    public void AnUnknownHudLineIsReportedAndSkipped()
    {
        var errors = new List<string>();
        PlayOptions options = PlayOptions.Parse("hud.no_such_option=1\n", errors);
        Assert.Single(errors);
        Assert.DoesNotContain("hud.", options.ToText());
    }
}
