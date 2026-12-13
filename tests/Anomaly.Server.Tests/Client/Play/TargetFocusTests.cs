using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

public class TargetFocusTests
{
    private static string Shader(string file, [System.Runtime.CompilerServices.CallerFilePath] string here = "")
    {
        string dir = Path.GetDirectoryName(here);
        while (dir != null && !File.Exists(Path.Combine(dir, "AnomalyStation.sln")))
            dir = Path.GetDirectoryName(dir);
        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(dir, "godot", "shaders", file));
    }

    [Fact]
    public void FlatPicturesUseTwoScreenPixelsAndNeverSampleAcrossTheAtlasBoundary()
    {
        string common = Shader("target_focus.gdshaderinc");
        Assert.Contains("radius = i < 4 ? 2.0 : 1.0", common);
        Assert.Contains("texel.x < 0.0 || texel.y < 0.0 || texel.x >= extent.x || texel.y >= extent.y", common);
        foreach (string file in new[] { "target_picture.gdshader", "prop_atlas.gdshaderinc" })
        {
            string source = Shader(file);
            bool sprite = file == "target_picture.gdshader";
            string extent = sprite ? "extent" : "v_rect.zw";
            string pixel = sprite ? "pixel" : "local";
            Assert.Contains($"mat2(dFdx({pixel}), dFdy({pixel}))", source);
            Assert.Contains("footprint * focus_offset(i)", source);
            Assert.Contains($"clamp(tap, vec2(0.0), {extent} - vec2(1.0))", source);
            Assert.Contains($"focus_outside(tap, {extent})", source);
            Assert.Contains(sprite ? "texelFetch(picture, cell, 0)" : "texelFetch(atlas, ivec3(origin + cell, int(page)), 0)", source);
            Assert.Contains("edge = 1.0;", source);
        }
    }

    [Fact]
    public void OpaqueMeshEdgesIgnoreSwatchUvsAndGrazingNormals()
    {
        string common = Shader("target_focus.gdshaderinc");
        Assert.Contains("focus_depth : hint_depth_texture, filter_nearest", common);
        Assert.Contains("abs(scene - depth)", common);
        Assert.Contains("depth - other > dot(abs(slope), abs(delta)) + tolerance", common);
        Assert.Contains("depth - other > other - beyond + tolerance", common);
        string picture = Shader("target_picture.gdshader");
        string atlas = Shader("prop_atlas.gdshaderinc");
        Assert.Contains("if (volume && !blended && opacity >= 0.999)", picture);
        Assert.DoesNotContain("edge = 0.43", picture);
        Assert.DoesNotContain("edge = max(edge, pow", atlas);
        foreach (string source in new[] { picture, atlas })
        {
            Assert.Contains("focus_mesh_edge(SCREEN_UV, VIEWPORT_SIZE, FRAGCOORD.z, slope)", source);
            Assert.DoesNotContain("focus_reach(", source);
        }
    }

    [Theory]
    [InlineData(5, 6, 2, false, true)]
    [InlineData(6, 7, 2, false, true)]
    [InlineData(7, 6, 2, false, false)]
    [InlineData(5, 6, 3, false, false)]
    [InlineData(5, 6, 3, true, true)]
    public void OnlyOutlineFollowsTheCrosshairReach(int x, int y, int z, bool openAbove, bool expected)
    {
        var hit = new PickHit(PickSurface.Billboard, TargetKind.Entity, 17, x, y, z, 1, 0, 0, 0, 16, 26);
        bool reach = WorldPicker.InReach(5, 6, 2, hit, openAbove);
        Assert.Equal(expected, reach);
        var body = new PickShape { Surface = hit.Surface, HitMask = Raster.Solid(32, 32, 0xFFFFFFFF) };
        var options = new PlayOptions { TargetOutline = TargetScope.All, TargetHologram = TargetScope.Bodies };
        var ink = TargetInk.For(options, body, AimZone.Eyes, reach);
        Assert.Equal(expected, ink.Outline);
        Assert.True(ink.Hologram);
        Assert.Null(ink.PartName);
        options.TargetHologram = TargetScope.Off;
        Assert.Equal(expected, TargetInk.For(options, body, AimZone.Eyes, reach).Visible);
        var model = new PickShape { Surface = PickSurface.StaticProp };
        Assert.Equal(expected, TargetInk.For(options, model, AimZone.None, reach).Visible);
    }

    [Fact]
    public void TheOutlineInvertsTheOpaqueSceneBeforeCombiningWithTheOptionalRedFill()
    {
        string common = Shader("target_focus.gdshaderinc");
        Assert.Contains("focus_scene : hint_screen_texture, filter_nearest, repeat_disable", common);
        Assert.Contains("focus_inverse(textureLod(focus_scene, screen_uv, 0.0).rgb, is_srgb)", common);
        Assert.Contains("if (is_srgb)", common);
        Assert.Contains("chroma < 0.16 && luma > 0.25 && luma < 0.75", common);
        Assert.Contains("return luma < 0.46 ? vec3(1.0) : vec3(0.0)", common);
        Assert.Contains("return inverse_rgb", common);
        Assert.Contains("1.055 * pow(c, vec3(1.0 / 2.4))", common);
        Assert.Contains("vec3 inverse_rgb = vec3(1.0) - display", common);
        Assert.Contains("pow((inverse_rgb + vec3(0.055)) / 1.055, vec3(2.4))", common);
        Assert.Contains("focus_hologram && selected ? 0.60 + 0.08 * scan : 0.0", common);
        Assert.Contains("if (!focus_outline || edge <= 0.0)", common);
        Assert.Contains("return vec4(red, fill)", common);
        Assert.Contains("covered = edge + (1.0 - edge) * fill", common);
        Assert.Contains("mix(red, rim, edge / covered), covered", common);
        foreach (string file in new[] { "target_picture.gdshader", "prop_atlas.gdshaderinc" })
        {
            string source = Shader(file);
            Assert.Contains("if (focus_outline)", source);
            Assert.Contains("SCREEN_UV, OUTPUT_IS_SRGB", source);
            Assert.Contains("ALBEDO = ink.rgb", source);
            Assert.Contains("ALPHA = ink.a", source);
        }
    }

    [Theory]
    [InlineData(11, "", TargetScope.Off)]
    [InlineData(12, "target_hologram=false", TargetScope.Off)]
    [InlineData(12, "target_hologram=true", TargetScope.All)]
    [InlineData(12, "target_hologram=on", TargetScope.All)]
    public void LegacySwitchInitializesBothChoicesAndPreservesTileAndBox(int version, string line, TargetScope expected)
    {
        var errors = new List<string>();
        var options = PlayOptions.Parse($"options_version={version}\nhighlight_tile=false\nhighlight_thing=true\n{line}\n", errors);
        Assert.Empty(errors);
        Assert.Equal(expected, options.TargetHologram);
        Assert.Equal(expected, options.TargetOutline);
        Assert.Equal(expected != TargetScope.Off, options.TargetPartName);
        string text = options.ToText();
        Assert.DoesNotContain("target_hologram=", text);
        var saved = PlayOptions.Parse(text, errors);
        Assert.Empty(errors);
        Assert.Equal(expected, saved.TargetHologram);
        Assert.Equal(expected, saved.TargetOutline);
        Assert.False(saved.HighlightTile);
        Assert.True(saved.HighlightThing);
        saved.TargetOutline = TargetScope.Bodies;
        var edited = PlayOptions.Parse(saved.ToText(), errors);
        Assert.Empty(errors);
        Assert.Equal(expected, edited.TargetHologram);
        Assert.Equal(TargetScope.Bodies, edited.TargetOutline);
    }

    [Fact]
    public void ExplicitScopesOverrideOnlyTheirOwnLegacyValueInEitherOrder()
    {
        var fresh = new PlayOptions();
        Assert.Equal(TargetScope.Off, fresh.TargetHologram);
        Assert.Equal(TargetScope.Off, fresh.TargetOutline);
        var red = PlayOptions.Parse("target_hologram_scope=bodies\ntarget_hologram=true");
        Assert.Equal(TargetScope.Bodies, red.TargetHologram);
        Assert.Equal(TargetScope.All, red.TargetOutline);
        var rim = PlayOptions.Parse("target_hologram=true\ntarget_outline_scope=off");
        Assert.False(rim.TrySet("target_hologram", "sometimes", out _));
        Assert.False(rim.TrySet("target_hologram_scope", "2", out _));
        Assert.False(rim.TrySet("target_outline_scope", "unknown", out _));
        Assert.Equal(TargetScope.All, rim.TargetHologram);
        Assert.Equal(TargetScope.Off, rim.TargetOutline);
    }

    [Theory]
    [InlineData(TargetScope.Off, TargetScope.Off)]
    [InlineData(TargetScope.Off, TargetScope.Bodies)]
    [InlineData(TargetScope.Off, TargetScope.All)]
    [InlineData(TargetScope.Bodies, TargetScope.Off)]
    [InlineData(TargetScope.Bodies, TargetScope.Bodies)]
    [InlineData(TargetScope.Bodies, TargetScope.All)]
    [InlineData(TargetScope.All, TargetScope.Off)]
    [InlineData(TargetScope.All, TargetScope.Bodies)]
    [InlineData(TargetScope.All, TargetScope.All)]
    public void IndependentChoicesFollowTheCurrentBodyOrObject(TargetScope red, TargetScope outline)
    {
        var options = new PlayOptions { TargetHologram = red, TargetOutline = outline, HighlightTile = true, HighlightThing = false };
        var errors = new List<string>();
        var saved = PlayOptions.Parse(options.ToText(), errors);
        Assert.Empty(errors);
        Assert.Equal(red, saved.TargetHologram);
        Assert.Equal(outline, saved.TargetOutline);
        Assert.True(saved.HighlightTile);
        Assert.False(saved.HighlightThing);
        Assert.False(TargetInk.For(saved, null, AimZone.Eyes, inReach: true).Visible);

        var shape = new PickShape { Surface = PickSurface.Billboard, HitMask = Raster.Solid(32, 32, 0xFFFFFFFF) };
        foreach (var pose in new[] { PickShapeKind.Standing, PickShapeKind.Flat })
        {
            shape.Kind = pose;
            var body = TargetInk.For(saved, shape, AimZone.LeftArm, inReach: true);
            Assert.Equal(red != TargetScope.Off, body.Hologram);
            Assert.Equal(outline != TargetScope.Off, body.Outline);
            Assert.Null(body.PartName);
            Assert.Equal(red != TargetScope.Off || outline != TargetScope.Off, body.Visible);
            saved.TargetPartName = true;
            var labeled = TargetInk.For(saved, shape, AimZone.Head, inReach: false);
            Assert.True(labeled.Visible);
            Assert.Equal("Head", labeled.PartName);
            Assert.Equal(body.Hologram, labeled.Hologram);
            Assert.False(labeled.Outline);
            Assert.Equal(body.Visible, TargetInk.For(saved, shape, AimZone.None, inReach: true).Visible);
            Assert.Null(TargetInk.For(saved, shape, AimZone.None, inReach: true).PartName);
            saved.TargetPartName = false;
        }

        // No body mask on an unzoned mob, moving item, static model or table. A stale name must not carry over.
        saved.TargetPartName = true;
        shape.HitMask = null;
        foreach (var surface in new[] { PickSurface.Billboard, PickSurface.StaticProp, PickSurface.Piece })
        {
            shape.Surface = surface;
            var item = TargetInk.For(saved, shape, AimZone.LeftArm, inReach: true);
            Assert.Equal(red == TargetScope.All, item.Hologram);
            Assert.Equal(outline == TargetScope.All, item.Outline);
            Assert.Equal(red == TargetScope.All || outline == TargetScope.All, item.Visible);
            Assert.Null(item.PartName);
        }
    }

    [Theory]
    [InlineData(PickSurface.Billboard)]
    [InlineData(PickSurface.StaticProp)]
    [InlineData(PickSurface.Piece)]
    public void OnlyTheCurrentWorldPickCanBeShown(PickSurface surface)
    {
        var hit = new PickHit(surface, TargetKind.Entity, 8, 4, 5, 2, 1, 7, 9, 0, 6, 8, (6, 8));
        var shape = new PickShape { EntityId = 8, Surface = surface, TileX = 4, TileY = 5, TileZ = 2 };
        var hover = ClickTarget.Of(hit);
        Assert.True(TargetFocusMask.Matches(hit, shape, hover, VisionState.Normal));
        Assert.False(TargetFocusMask.Matches(hit, null, hover, VisionState.Normal));
        Assert.False(TargetFocusMask.Matches(default, shape, hover, VisionState.Normal));
        Assert.False(TargetFocusMask.Matches(hit, shape, hover, VisionState.Normal with { Sight = SightFlags.Blind }));
        Assert.False(TargetFocusMask.Matches(hit, shape, hover with { Kind = TargetKind.Screen }, VisionState.Normal));
        Assert.False(TargetFocusMask.Matches(hit, shape, hover with { Picture = (6, 9) }, VisionState.Normal));
        Assert.False(TargetFocusMask.Matches(hit with { Id = 12 }, shape, hover, VisionState.Normal));
        Assert.False(TargetFocusMask.Matches(hit with { Z = 3 }, shape, hover, VisionState.Normal));
        Assert.False(TargetFocusMask.Matches(hit with { Kind = TargetKind.Turf }, shape, hover, VisionState.Normal));
        shape.SpriteOpacity = 0;
        Assert.False(TargetFocusMask.Matches(hit, shape, hover, VisionState.Normal));
    }

    private static int Index(int x, int y) => (y - 1) * 32 + x - 1;

    private static BodyZoneMap Human()
    {
        var parts = new AimZone[32 * 32];
        for (int x = 12; x <= 20; ++x)
        for (int y = 10; y <= 29; ++y)
            parts[Index(x, y)] = y >= 23 ? AimZone.Head : AimZone.Chest;
        parts[Index(9, 18)] = AimZone.RightArm;
        parts[Index(23, 18)] = AimZone.LeftArm;
        parts[Index(13, 5)] = AimZone.RightLeg;
        parts[Index(19, 5)] = AimZone.LeftLeg;
        return BodyZoneMap.Build(parts, 2);
    }

    [Theory]
    [InlineData(16, 29, AimZone.Head, "Head")]
    [InlineData(16, 26, AimZone.Eyes, "Eyes")]
    [InlineData(16, 23, AimZone.Mouth, "Mouth")]
    [InlineData(16, 16, AimZone.Chest, "Chest")]
    [InlineData(16, 10, AimZone.Groin, "Groin")]
    [InlineData(9, 18, AimZone.RightArm, "Right arm")]
    [InlineData(23, 18, AimZone.LeftArm, "Left arm")]
    [InlineData(13, 5, AimZone.RightLeg, "Right leg")]
    [InlineData(19, 5, AimZone.LeftLeg, "Left leg")]
    public void ZoneTexelsFollowTheNamedPartInTheSourceFrame(int x, int y, AimZone part, string label)
    {
        var shape = new PickShape { Image = Raster.Solid(32, 32, 0xFFFFFFFF) };
        var texels = TargetFocusMask.Zones(shape, Human(), Affine.Identity);
        Assert.Equal((byte)part, texels[(32 - y) * 32 + x - 1]);
        var hover = new ClickTarget(TargetKind.Entity, 1, 0, 0, 0, Aim: part, Picture: (x, y));
        Assert.True(TargetFocusMask.HasZone(shape, texels, hover));
        Assert.Equal(label, TabInventory.PartName(hover.Aim));
        Assert.False(TargetFocusMask.HasZone(shape, texels, hover with { Aim = AimZone.None }));
        Assert.False(TargetFocusMask.HasZone(shape, texels, hover with { Picture = (1, 1) }));
    }

    [Fact]
    public void UnclampedTurnedPictureUndoesPlacementAndKeepsClearPixelsClear()
    {
        var shape = new PickShape { Image = Raster.Solid(48, 42, 0xFFFFFFFF), OriginX = 2, OriginY = 3 };
        // Source (16,26) maps to (35,16). Read that centre back through the inverse quarter turn.
        var back = new Affine(0, 1, 0, -1, 0, 60);
        var hover = new ClickTarget(TargetKind.Entity, 1, 0, 0, 0, 32, 16, AimZone.Eyes, (35, 16));
        var zones = TargetFocusMask.Zones(shape, Human(), back);
        Assert.True(TargetFocusMask.HasZone(shape, zones, hover));
        Assert.False(TargetFocusMask.HasZone(shape, zones, hover with { Picture = (32, 16) }));
        shape.Image.Pixels[(23 * 48 + 36) * 4 + 3] = 100;
        Assert.False(TargetFocusMask.HasZone(shape, zones, hover));
        shape.SpriteBlended = true;
        Assert.True(TargetFocusMask.HasZone(shape, zones, hover));
        shape.Image.Pixels[(23 * 48 + 36) * 4 + 3] = 0;
        Assert.False(TargetFocusMask.HasZone(shape, TargetFocusMask.Zones(shape, Human(), back), hover));
    }

    [Fact]
    public void MissingLimbUnderOpaqueClothesDoesNotGetInvented()
    {
        var missing = new AimZone[32 * 32];
        missing[Index(23, 18)] = AimZone.LeftArm;
        var map = BodyZoneMap.Build(new AimZone[32 * 32], 2, missing);
        var shape = new PickShape { Image = Raster.Solid(32, 32, 0xFFFFFFFF) };
        Assert.Equal(AimZone.LeftArm, map.At(23, 18));
        var texels = TargetFocusMask.Zones(shape, map, Affine.Identity);
        Assert.Equal(0, texels[(32 - 18) * 32 + 22]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CurrentMovingOrPronePickAddressesTheSameArmInTheSharedMesh(bool flat)
    {
        var image = new Raster(32, 32);
        image.Pixels[((32 - 18) * 32 + 22) * 4 + 3] = 255;
        var rect = SpriteRect.OfFlat(32, 32, 0, 0);
        var shape = flat
            ? PickShape.FlatPicture(17, PickSurface.Billboard, 1, 1, 1, 0, 0, 0.75, rect, image, 0, 0, Math.PI / 2, 0.075)
            : PickShape.StandingPicture(17, PickSurface.Billboard, 1, 1, 1, 0, 0, 0, rect, image, 0, 0);
        shape.SpriteDepth = 0.075;
        // Source pixel (23,18) is (0.40625,0.09375) m from the centre. The upright picture moves right by 0.25 m.
        if (!flat)
            shape.SpriteTransform = Affine.Translate(0.25, 0);
        var ray = flat ? new PickRay(-0.09375, 0.40625, 2, 1, 0, 0, -1, 5)
            : new PickRay(0.65625, -2, 0.09375, 1, 0, 1, 0, 5, RightEast: 1);
        Assert.True(shape.TryHit(ray, 5, out _, out _, out _, out _, out byte x, out byte y, out int px, out int py));
        Assert.Equal((23, 18), (px, py));
        var hover = new ClickTarget(TargetKind.Entity, 17, 0, 0, 0, x, y, AimZone.LeftArm, (px, py));
        Assert.True(TargetFocusMask.HasZone(shape, TargetFocusMask.Zones(shape, Human(), Affine.Identity), hover));
        Assert.False(shape.TryHit(ray with { OriginEast = ray.OriginEast + 0.1 }, 5, out _, out _, out _, out _, out _, out _));
    }
}
