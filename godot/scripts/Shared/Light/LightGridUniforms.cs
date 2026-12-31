namespace Anomaly.Client.Shared.Light;

// Owner: the M3 contracts step (complete, frozen: docs/ai/specs/m3-ownership.md, docs/ai/specs/light-grid.md section 7). The
// interface M3 P6's world materials and M3 P7's light grid share. Engine-free: compiled into the client and, linked, into
// tests/Anomaly.Server.Tests (Client/).

/// <summary>
/// The names of the light grid's global shader uniforms (declared in <c>godot/project.godot</c>'s <c>[shader_globals]</c>,
/// set by P7 through <c>RenderingServer.GlobalShaderParameterSet</c>) and of the shader include every world material uses.
/// </summary>
public static class LightGridUniforms
{
    /// <summary>The include every world material (P6's turf, wall, prop, billboard and door shaders) adds: it declares the globals below and <c>vec3 anomaly_grid_light(vec3 world_pos)</c>.</summary>
    public const string IncludePath = "res://shaders/light_grid.gdshaderinc";

    /// <summary>The function of the include: the light the grid gives a surface point (world position in metres); a material adds <c>ALBEDO * anomaly_grid_light(world_pos)</c> to <c>EMISSION</c>.</summary>
    public const string LightFunction = "anomaly_grid_light";

    /// <summary><c>sampler2DArray</c>: the light of the corners (<see cref="LightPages.LightOf"/>), a layer for each page.</summary>
    public const string Pages = "anomaly_light_pages";

    /// <summary><c>sampler2DArray</c>: what the pages have of their tiles (<see cref="LightPages.TilesOf"/>), as many layers.</summary>
    public const string Tiles = "anomaly_light_tiles";

    /// <summary><c>sampler2DArray</c>: which page is which block's (<see cref="LightPages.IndexOf"/>); level z is layer (z - ground level) modulo its layers.</summary>
    public const string Index = "anomaly_light_index";

    /// <summary><c>vec3</c>: the first block each way and the first level that the index is for (<see cref="LightPages.Window"/>), the level counted from the ground level.</summary>
    public const string Window = "anomaly_light_window";

    /// <summary><c>vec3</c>: the lowest and the highest level of the viewer's multi-z stack, counted from the ground level, and 1 while a map view draws another stack's level: that
    /// gets neither the grid's light nor the sky's then (its own lamps light it).</summary>
    public const string Stack = "anomaly_light_stack";

    /// <summary><c>vec3</c>: the world position (metres) of the south-west corner of tile (1, 1) on the ground level's floor (<c>TileSpace</c>: all 0).</summary>
    public const string GridOrigin = "anomaly_light_grid_origin";

    /// <summary><c>float</c>: metres per tile (<c>TileSpace.TileSize</c>, 2).</summary>
    public const string TileMetres = "anomaly_light_tile_metres";

    /// <summary><c>vec3</c>: the dim ambient every lit material gets (P7 tunes it).</summary>
    public const string Ambient = "anomaly_light_ambient";

    /// <summary><c>float</c>: the scale of the grid term (P7 tunes it; 0 turns the grid off).</summary>
    public const string Strength = "anomaly_light_strength";

    /// <summary><c>float</c>: the scale of the grid term farther from the eye than the lamps are drawn, where the grid is all the light there is.</summary>
    public const string FarStrength = "anomaly_light_far_strength";

    /// <summary><c>vec4</c>: the eye (metres) and how far from it (metres) the lamps are drawn.</summary>
    public const string LampReach = "anomaly_lamp_reach";

    /// <summary><c>float</c>: the most light a surface gets after the scale (1: never brighter than its sprite, as tg); 0 for no cap.</summary>
    public const string Cap = "anomaly_light_cap";

    /// <summary>
    /// <c>vec3</c>: protocol version 31 (DV81), the floor of the lighting plane per channel (0 to 1), tg's lighting cutoff plus the colour cutoff
    /// of the own mob's glasses and eyes (<c>VisionState.LightFloor</c>): the least light a surface gets, whatever the scale of the grid's. (0, 0, 0) for none.
    /// </summary>
    public const string Floor = "anomaly_light_floor";

    /// <summary><c>vec3</c>: D288, the light from space a surface open to the sky gets facing up (the stars), sideways and down (the lava planet): the ambient cube.</summary>
    public const string SkyUp = "anomaly_sky_up", SkySide = "anomaly_sky_side", SkyDown = "anomaly_sky_down";

    /// <summary><c>float</c>: D288, how far from the camera (metres) the sun's shadow alone decides where it lights; beyond, only where the sky is open. 0: everywhere only there.</summary>
    public const string SunReach = "anomaly_sun_reach";

    /// <summary>D288: a level's height in metres (<c>TileSpace.LevelHeight</c>, the walls' height): the sun stays out of the band under a covered cell's ceiling.</summary>
    public const string LevelHeight = "anomaly_level_height";

    /// <summary><c>float</c>: how much of the light from space (<see cref="SkyUp"/> and the rest) what stands outside in open space gets, the station's hull above all; 1 for as much as the rest.</summary>
    public const string HullLight = "anomaly_hull_light";

    /// <summary>Every global uniform name, in the order above (a test checks that <c>project.godot</c> declares each).</summary>
    public static readonly string[] All =
    {
        Pages, Tiles, Index, Window, Stack, GridOrigin, TileMetres, Ambient, Strength, FarStrength, LampReach, Cap, Floor, SkyUp, SkySide, SkyDown, SunReach, LevelHeight, HullLight,
    };
}
