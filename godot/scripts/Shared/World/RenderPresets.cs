using System.Linq;
using Tx = Anomaly.Client.Texts.client_Shared_World_RenderPresets;
namespace Anomaly.Client.Shared.World;

// Owner: M3 P6. Engine-free. The graphics presets (scope 2i, D114, D168, D288): the numbers the renderer applies, and the settings the
// options' Graphics tab offers one by one (GraphicsSetting); a changed setting makes the player's own set, "custom".

/// <summary>One set of graphics settings: a named preset (<see cref="All"/>) or the player's own (<see cref="CustomName"/>).</summary>
public sealed record RenderPreset
{
    public string Name { get; init; } = CustomName;

    /// <summary>How far from the camera lamps are drawn, in tiles: their Godot lights fade out beyond (D288).</summary>
    public int LightDistance { get; init; } = 24;

    /// <summary>How many lamps cast shadows, the nearest first; a lamp beyond the budget is drawn without one only while the camera sees it (D288).
    /// A shadow that is kept costs next to nothing, so the count is bounded by the atlas's slots (<see cref="ShadowAtlasPlan"/>), not by the frame.</summary>
    public int ShadowedLights { get; init; } = 24;

    /// <summary>The positional shadow atlas's side in pixels (<see cref="ShadowAtlasPlan"/>).</summary>
    public int ShadowAtlas { get; init; } = 4096;

    /// <summary>Godot's soft shadow filter: 0 hard, 1 very low, 2 low, 3 medium, 4 high, 5 ultra (<c>RenderingServer.ShadowQuality</c>).</summary>
    public int ShadowFilter { get; init; } = 2;

    /// <summary>A lamp's shadow is a cube map (six passes); false: a dual paraboloid (two passes, seams).</summary>
    public bool CubeShadows { get; init; } = true;

    /// <summary>The sun's shadow, 0 off to 4 ultra (<see cref="SunShadowPlan"/>).</summary>
    public int SunShadow { get; init; } = 2;

    /// <summary>Which shadows hold the machines and the furniture (D288): 0 none (the walls alone), 1 every shadowed lamp's, 2 those and the sun's.
    /// Every shadow pass draws whole chunks of them, so they are the dearest shadows to draw; a lamp's is kept once drawn.</summary>
    public int ObjectShadows { get; init; } = 1;

    /// <summary>How many of the shadowed lamps nearest the camera hold the characters in their shadows: a character that moves has each of
    /// them draw its shadow again. The things stand still and are in every shadowed lamp's shadow (<see cref="ObjectShadows"/>).</summary>
    public int ObjectShadowLamps { get; init; } = 4;

    /// <summary>The characters' pictures cast shadows too (each moving one makes the lamps near it redraw their shadows every frame).</summary>
    public bool CharacterShadows { get; init; } = true;

    /// <summary>Screen-space ambient occlusion (the client's AmbientOcclusionPass, over the grid-lit view): 0 off, 1 low, 2 medium, 3 high.</summary>
    public int Ssao { get; init; }

    /// <summary>Screen-space indirect light (the lamps' light bounced off what they light).</summary>
    public bool Ssil { get; init; }

    /// <summary>Screen-space reflections on the wet and the polished floors (TurfStyle.Polished).</summary>
    public bool Reflections { get; init; }

    /// <summary>The bloom around bright lamps and screens.</summary>
    public bool Glow { get; init; } = true;

    /// <summary>Multisample anti-aliasing: 0 off, 2, 4, 8.</summary>
    public int Msaa { get; init; } = 2;

    /// <summary>The 3D render scale in per cent; below 100 FSR upscales it.</summary>
    public int RenderScalePercent { get; init; } = 100;

    /// <summary>The upscaler: 0 FSR 1.0 (spatial, only below 100 per cent), 1 FSR 2.2 (temporal, also anti-aliases at 100 per cent, MSAA off).
    /// Opt-in: no preset turns FSR 2.2 on, its smearing of the thin sprites is not checked yet.</summary>
    public int Upscaler { get; init; }

    /// <summary>The camera's far plane in metres (the draw distance: past it nothing is drawn, walls and floors neither), a whole number of 8-tile chunks.</summary>
    public float ViewDistance { get; init; } = 96f;

    /// <summary>The object distance in chunks of 8 tiles: how far the server sends the rooms the view sees, the lights and the doors (protocol version 117).</summary>
    public int ObjectChunks { get; init; } = 6;

    /// <summary>The volumetric fog that shows the beams of light (DV62): 0 off, 1 a coarse froxel grid, 2 a fine one. Off in every preset (the owner, 2026-10-24).</summary>
    public int Fog { get; init; }

    public float RenderScale => RenderScalePercent / 100f;

    public bool Fsr => RenderScalePercent < 100;

    public bool Fsr2 => Upscaler == 1;

    public const string CustomName = "custom";

    /// <summary>
    /// The name the options show: "max" is shown as "extreme" (its saved name stays). It is every setting at its top, more than today's
    /// machines draw smoothly, and the name says so; high is the top preset meant to be played on.
    /// </summary>
    public string Label => Name == Max.Name ? "extreme" : Name;

    /// <summary>Whether the options warn about this preset's frame rate (the top one alone).</summary>
    public bool WarnsOfFrameRate => Name == Max.Name;

    public static readonly RenderPreset Low = new()
    {
        Name = "low", LightDistance = 12, ShadowedLights = 4, ShadowAtlas = 2048, ShadowFilter = 0, CubeShadows = false, SunShadow = 1, ObjectShadows = 0,
        CharacterShadows = false, Msaa = 0, RenderScalePercent = 75, ViewDistance = 64f, ObjectChunks = 4,
    };

    public static readonly RenderPreset Medium = new() { Name = "medium", Ssao = 1 };

    public static readonly RenderPreset High = new()
    {
        Name = "high", LightDistance = 32, ShadowedLights = 64, ShadowAtlas = 8192, ShadowFilter = 3, SunShadow = 3, ObjectShadowLamps = 8, Ssao = 2, Reflections = true, Msaa = 4, ViewDistance = 160f, ObjectChunks = 8,
    };

    public static readonly RenderPreset Max = new()
    {
        Name = "max", LightDistance = 48, ShadowedLights = 96, ShadowAtlas = 8192, ShadowFilter = 4, SunShadow = 4, ObjectShadows = 2, ObjectShadowLamps = 16, Ssao = 3, Ssil = true, Reflections = true, Msaa = 4,
        ViewDistance = 256f, ObjectChunks = 8,
    };

    public static readonly RenderPreset[] All = { Low, Medium, High, Max };

    /// <summary>The named preset (case does not matter); false for an unknown name and for <see cref="CustomName"/>.</summary>
    public static bool TryParse(string name, out RenderPreset preset)
    {
        preset = All.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        return preset != null;
    }

    /// <summary>The named preset whose settings these are, else <see cref="CustomName"/>.</summary>
    public string Matching => All.FirstOrDefault(p => p with { Name = Name } == this)?.Name ?? CustomName;
}

/// <summary>One setting of the Graphics tab: its file id (<c>gfx.ID</c>), its title, the values it offers and how it reads and sets a <see cref="RenderPreset"/>.</summary>
public sealed record GraphicsSetting(string Id, string Title, (string Label, int Value)[] Choices, Func<RenderPreset, int> Get, Func<RenderPreset, int, RenderPreset> Set)
{
    private static readonly (string, int)[] OffOn = { ("off", 0), ("on", 1) };
    private const int ChunkMetres = 16; // a chunk of 8 tiles of 2 m
    private static readonly (string, int)[] Levels = { ("off", 0), ("low", 1), ("medium", 2), ("high", 3) };

    public static readonly GraphicsSetting[] All =
    {
        new("light_distance", Tx.light_distance.Text, new[] { (Tx.n12_tiles.Text, 12), (Tx.n18_tiles.Text, 18), (Tx.n24_tiles.Text, 24), (Tx.n32_tiles.Text, 32), (Tx.n48_tiles.Text, 48) },
            p => p.LightDistance, (p, v) => p with { LightDistance = v }),
        new("shadowed_lights", Tx.lamps_with_shadows.Text, new[] { 0, 2, 4, 6, 8, 10, 12, 16, 24, 32, 48, 64, 96, 128 }.Select(n => (n.ToString(System.Globalization.CultureInfo.InvariantCulture), n)).ToArray(),
            p => p.ShadowedLights, (p, v) => p with { ShadowedLights = v }),
        new("shadow_atlas", Tx.shadow_resolution.Text, new[] { ("low", 1024), ("medium", 2048), ("high", 4096), ("ultra", 8192) },
            p => p.ShadowAtlas, (p, v) => p with { ShadowAtlas = v }),
        new("shadow_filter", Tx.shadow_softness.Text, new[] { ("hard", 0), (Tx.very_low.Text, 1), ("low", 2), ("medium", 3), ("high", 4), ("ultra", 5) },
            p => p.ShadowFilter, (p, v) => p with { ShadowFilter = v }),
        new("cube_shadows", Tx.lamp_shadows.Text, new[] { (Tx.fast_dual_paraboloid.Text, 0), (Tx.accurate_cube.Text, 1) },
            p => p.CubeShadows ? 1 : 0, (p, v) => p with { CubeShadows = v != 0 }),
        new("object_shadows", Tx.object_shadows.Text, new[] { ("off", 0), ("lamps", 1), (Tx.lamps_and_sun.Text, 2) },
            p => p.ObjectShadows, (p, v) => p with { ObjectShadows = v }),
        new("object_shadow_lamps", Tx.lamps_with_character_shadows.Text, new[] { 2, 4, 8, 16, 32 }.Select(n => (n.ToString(System.Globalization.CultureInfo.InvariantCulture), n)).ToArray(),
            p => p.ObjectShadowLamps, (p, v) => p with { ObjectShadowLamps = v }),
        new("character_shadows", Tx.character_shadows.Text, OffOn, p => p.CharacterShadows ? 1 : 0, (p, v) => p with { CharacterShadows = v != 0 }),
        new("sun_shadow", Tx.sun_shadows.Text, new[] { ("off", 0), ("low", 1), ("medium", 2), ("high", 3), ("ultra", 4) },
            p => p.SunShadow, (p, v) => p with { SunShadow = v }),
        new("ssao", Tx.ambient_occlusion.Text, Levels, p => p.Ssao, (p, v) => p with { Ssao = v }),
        new("ssil", Tx.indirect_light.Text, OffOn, p => p.Ssil ? 1 : 0, (p, v) => p with { Ssil = v != 0 }),
        new("reflections", Tx.floor_reflections.Text, OffOn, p => p.Reflections ? 1 : 0, (p, v) => p with { Reflections = v != 0 }),
        new("glow", Tx.bloom.Text, OffOn, p => p.Glow ? 1 : 0, (p, v) => p with { Glow = v != 0 }),
        new("msaa", Tx.anti_aliasing.Text, new[] { ("off", 0), (Tx.msaa_2x.Text, 2), (Tx.msaa_4x.Text, 4), (Tx.msaa_8x.Text, 8) }, p => p.Msaa, (p, v) => p with { Msaa = v }),
        new("render_scale", Tx.render_scale.Text, new[] { (Tx.n50_fastest.Text, 50), ("67%", 67), ("75%", 75), (Tx.n100_native_no_upscaling.Text, 100) },
            p => p.RenderScalePercent, (p, v) => p with { RenderScalePercent = v }),
        new("upscaler", Tx.upscaler.Text, new[] { (Tx.fsr_1_0_basic.Text, 0), (Tx.fsr_2_2_sharper.Text, 1) }, p => p.Upscaler, (p, v) => p with { Upscaler = v }),
        new("view_distance", Tx.draw_distance.Text, new[] { 4, 6, 8, 10, 12, 16 }.Select(n => ($"{n} chunks ({n * ChunkMetres} m)", n * ChunkMetres)).ToArray(),
            p => (int)p.ViewDistance, (p, v) => p with { ViewDistance = v }),
        new("object_distance", Tx.object_distance.Text, new[] { 2, 3, 4, 6, 8 }.Select(n => ($"{n} chunks ({n * 8} tiles)", n)).ToArray(),
            p => p.ObjectChunks, (p, v) => p with { ObjectChunks = v }),
    };

    /// <summary>The setting with this id, or null.</summary>
    public static GraphicsSetting Find(string id) => All.FirstOrDefault(s => s.Id == id);

    /// <summary>Whether <paramref name="value"/> is one of the choices.</summary>
    public bool Offers(int value) => Choices.Any(c => c.Value == value);
}

/// <summary>
/// The positional shadow atlas for a count of shadowed lamps (D168, D288): <see cref="Size"/> pixels square, each of its four quadrants split
/// into 4, 16, 64 or 256 slots (<see cref="Quadrants"/>, Godot's <c>Viewport.PositionalShadowAtlasQuadrantSubdiv</c>). Godot puts an omni
/// light's shadow in two slots of one quadrant (its two halves) and a spot's in one; a light with no free slot has no shadow. So the atlas
/// holds two slots a lamp and one for the camera's own flashlight spot. Every quadrant is cut the same: with quadrants of different slot
/// sizes Godot wants each light in the size that fits it on screen, and a light left in another size (its own is full) has its shadow drawn
/// again every frame once anything has changed it (<c>LightStorage::shadow_atlas_update_light</c> does not store the new version on that
/// path), which cost more than every other part of the lamps' light.
/// </summary>
public sealed record ShadowAtlasPlan(int Size, int[] Quadrants)
{
    /// <summary>The slots of the whole atlas.</summary>
    public int Slots => Quadrants.Sum();

    /// <summary>The biggest slot's side in pixels.</summary>
    public int SlotPixels => Size / 2 / (int)Math.Sqrt(Quadrants.Min());

    /// <summary>The smallest slot's side in pixels.</summary>
    public int SmallestSlotPixels => Size / 2 / (int)Math.Sqrt(Quadrants.Max());

    /// <summary>The plan for <paramref name="shadowedLights"/> budgeted lamps in an atlas of <paramref name="size"/> pixels.</summary>
    public static ShadowAtlasPlan For(int shadowedLights, int size)
    {
        int need = 2 * Math.Max(0, shadowedLights) + 1;
        int each = 4; // a quadrant of one slot would hold no omni lamp
        while (4 * each < need && each < 256)
            each *= 4;
        return new ShadowAtlasPlan(size, new[] { each, each, each, each });
    }
}

/// <summary>The sun's shadow for a <see cref="RenderPreset.SunShadow"/> level: Godot's directional shadow atlas side, its splits (1, 2 or 4) and how far from the camera it reaches (metres); 0 splits: no shadow.</summary>
public readonly record struct SunShadowPlan(int Size, int Splits, float Distance)
{
    public static SunShadowPlan For(int level) => level switch
    {
        <= 0 => new SunShadowPlan(1024, 0, 0f),
        1 => new SunShadowPlan(2048, 2, 40f),
        2 => new SunShadowPlan(4096, 2, 60f),
        3 => new SunShadowPlan(4096, 4, 100f),
        _ => new SunShadowPlan(8192, 4, 150f),
    };
}
