using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Light;
using Anomaly.Client.Shared.World;

namespace Anomaly.Server.Tests.Client.Light;

/// <summary>D168, D288: the graphics presets and the Graphics tab's settings, the options' own set, the shadow atlas sized for the count, the selector's line of sight.</summary>
public class ShadowBudgetTests
{
    [Fact]
    public void ThePresetsAreLowMediumHighAndMaxEachDrawingMoreLampsWithMoreShadows()
    {
        Assert.Equal(new[] { "low", "medium", "high", "max" }, RenderPreset.All.Select(p => p.Name));
        Assert.Equal(new[] { 4, 24, 64, 96 }, RenderPreset.All.Select(p => p.ShadowedLights));
        Assert.Equal(new[] { 0, 1, 1, 2 }, RenderPreset.All.Select(p => p.ObjectShadows));
        Assert.Equal(new[] { 4, 4, 8, 16 }, RenderPreset.All.Select(p => p.ObjectShadowLamps)); // the owner: max held the crates' shadows too short
        for (int i = 1; i < RenderPreset.All.Length; i++)
        {
            Assert.True(RenderPreset.All[i].LightDistance > RenderPreset.All[i - 1].LightDistance);
            Assert.True(RenderPreset.All[i].ViewDistance > RenderPreset.All[i - 1].ViewDistance);
            Assert.True(RenderPreset.All[i].SunShadow > RenderPreset.All[i - 1].SunShadow);
        }
        Assert.All(RenderPreset.All, p => Assert.Equal(0, p.Fog)); // the owner removed the haze (2026-10-24)
    }

    [Fact]
    public void EveryPresetsSettingIsOneTheGraphicsTabOffers()
    {
        foreach (RenderPreset preset in RenderPreset.All)
            foreach (GraphicsSetting setting in GraphicsSetting.All)
                Assert.True(setting.Offers(setting.Get(preset)), $"{preset.Name}: {setting.Id} = {setting.Get(preset)}");
        Assert.Equal(GraphicsSetting.All.Length, GraphicsSetting.All.Select(s => s.Id).Distinct().Count());
        foreach (GraphicsSetting setting in GraphicsSetting.All)
            foreach ((string _, int value) in setting.Choices)
                Assert.Equal(value, setting.Get(setting.Set(RenderPreset.Medium, value)));
    }

    [Fact]
    public void APresetsSettingsMatchItsNameAndAChangedOneIsCustom()
    {
        Assert.Equal("high", (RenderPreset.High with { Name = RenderPreset.CustomName }).Matching);
        Assert.Equal(RenderPreset.CustomName, (RenderPreset.High with { ShadowedLights = 2 }).Matching);
    }

    [Fact]
    public void TheAtlasHoldsTwoSlotsALampPlusTheCamerasSpotAtAUsableSlotSize()
    {
        foreach (RenderPreset preset in RenderPreset.All)
        {
            ShadowAtlasPlan plan = ShadowAtlasPlan.For(preset.ShadowedLights, preset.ShadowAtlas);
            Assert.True(plan.Slots >= 2 * preset.ShadowedLights + 1, $"{preset.Name}: {plan.Slots} slots");
            Assert.True(plan.SmallestSlotPixels >= 512, $"{preset.Name}: slot {plan.SmallestSlotPixels}");
        }
        // a quadrant of one slot would hold no omni lamp (its shadow takes two slots of one quadrant)
        Assert.Equal(new[] { 4, 4, 4, 4 }, ShadowAtlasPlan.For(0, 2048).Quadrants);
        Assert.Equal(new[] { 4, 4, 4, 4 }, ShadowAtlasPlan.For(-5, 2048).Quadrants);
        Assert.Equal(new[] { 4, 4, 4, 4 }, ShadowAtlasPlan.For(4, 2048).Quadrants); // low: 8 + 1 of 16
        // medium: 8 lamps and the spot are 17, more than 16: every quadrant cut finer
        ShadowAtlasPlan medium = ShadowAtlasPlan.For(8, 4096);
        Assert.Equal(new[] { 16, 16, 16, 16 }, medium.Quadrants);
        Assert.Equal((512, 512), (medium.SlotPixels, medium.SmallestSlotPixels));
        Assert.Equal(new[] { 64, 64, 64, 64 }, ShadowAtlasPlan.For(32, 8192).Quadrants); // max: 65 of 256
        Assert.Equal(512, ShadowAtlasPlan.For(32, 8192).SlotPixels);
        for (int n = 1; n <= 63; n++)
        {
            ShadowAtlasPlan plan = ShadowAtlasPlan.For(n, 4096);
            Assert.True(plan.Slots >= ShadowAtlasPlan.For(n - 1, 4096).Slots);
            // quadrants of different slot sizes make Godot draw a lamp's shadow again every frame (ShadowAtlasPlan)
            Assert.Single(plan.Quadrants.Distinct());
        }
    }

    [Fact]
    public void TheEffectsTakeTheShadowsFirstThenTheLightsOnBodiesThenTheLamps()
    {
        // the shipped table (godot/assets/light_priorities.json) and the built-in one it falls back to say the same
        var errors = new List<string>();
        LightPriorities shipped = LightPriorities.Parse(File.ReadAllText(Path.Combine(RepoRoot(), "godot", "assets", "light_priorities.json")), errors);
        Assert.Empty(errors);
        foreach (LightPriorities table in new[] { shipped, LightPriorities.BuiltIn() })
        {
            Assert.Equal(new[] { "effects", "flashlights", "carried", "lamps", "glows" }, table.Tiers.Select(t => t.Name));
            Assert.Equal(1, table.FlashlightTier);
            string Tier(string type, bool carried, float range) => table.Tiers[table.TierOf(type, carried, range)].Name;
            Assert.Equal("effects", Tier("/obj/effect/hotspot", false, 2)); // an explosion's fire
            Assert.Equal("effects", Tier("/obj/effect/particle_effect/sparks", false, 2));
            Assert.Equal("effects", Tier("/obj/effect/dummy/lighting_obj", true, 5)); // a flash, also one on a mob
            Assert.Equal("effects", Tier("/obj/projectile/beam/laser", false, 2));
            Assert.Equal("carried", Tier("/mob/living/carbon/human", true, 4)); // a flare or a lamp in hand
            Assert.Equal("carried", Tier("/mob/living/carbon/human", true, 1.4f)); // a glowing thing on a mob too
            Assert.Equal("lamps", Tier("/obj/machinery/light", false, 8));
            Assert.Equal("lamps", Tier("/obj/machinery/light/small", false, 4));
            Assert.Equal("lamps", Tier(null, false, 3)); // a light floor, the dev light room's sources
            Assert.Equal("glows", Tier("/obj/machinery/computer", false, 1.4f));
            Assert.Equal("glows", Tier("/obj/machinery/firealarm", false, 1.6f));
            // the short flashes get their shadows at once; the lamps keep theirs whichever way the view is turned
            Assert.True(table.Tiers[0].Instant);
            Assert.All(table.Tiers.Skip(1), t => Assert.False(t.Instant));
            Assert.False(table.Tiers.Single(t => t.Name == "lamps").InViewFirst);
            Assert.True(table.Tiers.Single(t => t.Name == "effects").InViewFirst);
        }
    }

    private static string RepoRoot()
    {
        string dir = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(dir, "AnomalyStation.sln")))
            dir = Path.GetDirectoryName(dir) ?? throw new InvalidOperationException("no AnomalyStation.sln above the tests");
        return dir;
    }

    [Fact]
    public void ALightPriorityTableIsEditedByTypeAndReportsWhatItCannotUse()
    {
        var errors = new List<string>();
        LightPriorities table = LightPriorities.Parse("""
            {
              // a designer's own order: the supermatter's glow before every lamp, the vending machines last
              "tiers": [ { "name": "first", "instant": true }, { "name": "lamps" }, { "name": "last", "inViewFirst": true } ],
              "types": { "/obj/machinery/power/supermatter_crystal": "first", "/obj/machinery/vending": "last", "/obj/machinery/light/": "lamps", "/obj/thing": "nowhere" },
              "carried": "lamps",
              "byRange": [ { "from": 0, "tier": "last" }, { "from": 3, "tier": "lamps" } ],
            }
            """, errors);
        Assert.Equal("types: /obj/thing: no tier named 'nowhere'", Assert.Single(errors));
        string Tier(string type, bool carried, float range) => table.Tiers[table.TierOf(type, carried, range)].Name;
        Assert.Equal("first", Tier("/obj/machinery/power/supermatter_crystal/engine", false, 4)); // the nearest listed parent type
        Assert.Equal("last", Tier("/obj/machinery/vending/cola", false, 8)); // a type's line beats its range
        Assert.Equal("lamps", Tier("/obj/machinery/light/small", false, 1)); // (a path may end in a slash)
        Assert.Equal("lamps", Tier("/obj/item/flashlight/flare", true, 1));
        Assert.Equal("lamps", Tier("/obj/thing", false, 3)); // the refused line is not there: by its range
        Assert.Equal("last", Tier("/obj/thing", false, 2.9f)); // (the lines of byRange in any order)
        Assert.Equal(3, table.FlashlightTier); // no tier named for the beams: they go after every tier
        Assert.True(table.Tiers[2].InViewFirst);

        // a file that cannot be read, or one with no tiers, is the built-in table, and says why
        errors.Clear();
        Assert.Equal(5, LightPriorities.Parse("{ not json", errors).Tiers.Count);
        Assert.Single(errors);
        errors.Clear();
        Assert.Equal(5, LightPriorities.Parse("""{ "tiers": [] }""", errors).Tiers.Count);
        Assert.Equal("tiers: none", Assert.Single(errors));
        Assert.Equal(5, LightPriorities.Parse(null).Tiers.Count);
    }

    [Fact]
    public void TheSunsShadowReachesFartherAtEachLevelAndNoneAtOff()
    {
        Assert.Equal(0, SunShadowPlan.For(0).Splits);
        for (int level = 2; level <= 4; level++)
            Assert.True(SunShadowPlan.For(level).Distance > SunShadowPlan.For(level - 1).Distance);
    }

    [Fact]
    public void TenShadowedLightsAreTheTenNearestWithALineOfSight()
    {
        var cells = new ArrayCells(40, 20);
        cells.Fill(20, 1, 20, 20, true); // a wall at x = 20
        var candidates = new List<ShadowCandidate>();
        // Twelve open lamps at distances 1..12 west of the camera's x = 19, two lamps close but behind the wall, one in the wall tile.
        for (int i = 1; i <= 12; i++)
            candidates.Add(new ShadowCandidate(100 + i, 19 - i, 10, 20f, 1f));
        candidates.Add(new ShadowCandidate(1, 22, 10, 20f, 1f));
        candidates.Add(new ShadowCandidate(2, 23, 11, 20f, 1f));
        candidates.Add(new ShadowCandidate(3, 20, 10, 20f, 1f)); // the end tile does not block
        var chosen = new List<ShadowCandidate>();
        var scratch = new List<(float, ShadowCandidate)>();
        ShadowedLightSelector.Select(cells, 1, 19f, 10f, candidates, 10, chosen, scratch);
        Assert.Equal(10, chosen.Count);
        Assert.Equal(new long[] { 3, 101, 102, 103, 104, 105, 106, 107, 108, 109 }, chosen.Select(c => c.Key).ToArray());
        Assert.DoesNotContain(chosen, c => c.Key is 1 or 2);
    }

    [Fact]
    public void AChangedSettingMakesTheCustomSetWhichRoundTrips()
    {
        var options = new PlayOptions();
        Assert.Equal("medium", options.Quality);
        Assert.Equal(RenderPreset.Medium, options.Graphics);
        Assert.DoesNotContain("gfx.", options.ToText());
        options.Quality = "high";
        options.SetGraphics(GraphicsSetting.Find("shadowed_lights"), 24);
        Assert.Equal(RenderPreset.CustomName, options.Quality);
        Assert.Equal(24, options.Graphics.ShadowedLights);
        Assert.Equal(RenderPreset.High.LightDistance, options.Graphics.LightDistance); // the rest is the preset it was changed from
        var errors = new List<string>();
        PlayOptions back = PlayOptions.Parse(options.ToText(), errors);
        Assert.Empty(errors);
        Assert.Equal(options.Graphics, back.Graphics);
        Assert.Equal(RenderPreset.Max, PlayOptions.Parse("quality=max\n", null).Graphics);
    }

    [Fact]
    public void TheOldShadowedLightsLineBecomesTheSettingAndBadValuesAreRefused()
    {
        var errors = new List<string>();
        PlayOptions ten = PlayOptions.Parse("quality=high\nshadowed_lights=10\n", errors);
        Assert.Empty(errors);
        Assert.Equal(10, ten.Graphics.ShadowedLights);
        Assert.Equal(RenderPreset.High.ViewDistance, ten.Graphics.ViewDistance);
        Assert.Equal(RenderPreset.Medium, PlayOptions.Parse("shadowed_lights=preset\n", null).Graphics);
        var bad = new List<string>();
        PlayOptions.Parse("shadowed_lights=17\ngfx.msaa=3\ngfx.nothing=1\nquality=ultra\n", bad);
        Assert.Equal(4, bad.Count);
        Assert.False(new PlayOptions().TrySet("gfx.shadowed_lights", "40", out string problem));
        Assert.Contains("32", problem);
    }

    [Fact]
    public void TheBenchTakesASettingASpotAndTheCustomSet()
    {
        ClientArgs args = ClientArgs.Parse(new[] { "--fake-server", "--bench=10", "--bench-at=110,134", "--option=gfx.shadowed_lights=10", "--bench-presets=max,custom" });
        Assert.Empty(args.Errors);
        Assert.Equal((110, 134), args.BenchAt);
        Assert.Contains(("gfx.shadowed_lights", "10"), args.Options);
        Assert.Equal(new[] { "max", "custom" }, args.BenchPresets);
        Assert.NotEmpty(ClientArgs.Parse(new[] { "--bench-at=110" }).Errors);
        Assert.NotEmpty(ClientArgs.Parse(new[] { "--option=gfx.shadowed_lights=40" }).Errors);
    }
}
