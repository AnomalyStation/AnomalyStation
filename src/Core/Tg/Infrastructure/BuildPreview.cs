using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// D320 (DV352): the build preview. tg shows no ghost of what a construction tool will build: its 2D player sees the tile and the tool's
// window. The 3D client draws the next build as a translucent, pulsing picture on the aimed tile, so the player sees what goes where and
// which way it faces. The item decides the tile from what its user hovers (tg's MouseEntered, client.dm_mouse_over): none where a click
// would not build. An item in the active hand that builds says what it would build; the server sends it to its holder's client
// (protocol version 70) when it changes. The RPD is the first; the other construction and crafting tools override build_preview later.

/// <summary>
/// What a held tool would build on a click at what its user aims at: tg's picture (<paramref name="Icon"/> file, <paramref name="State"/>,
/// BYOND <paramref name="Dir"/>), its <paramref name="Color"/> (tg's <c>"#rrggbb"</c>, null for none) and pixel shift, on <paramref name="Place"/>.
/// </summary>
public readonly record struct BuildPreview(string Icon, string State, int Dir, string Color, int PixelX, int PixelY, turf Place);

public partial class obj_item
{
    /// <summary>DEVIATION(DV352): what this item in <paramref name="user"/>'s active hand would build on a click at what the user's client hovers now, null for nothing.</summary>
    public virtual BuildPreview? build_preview(mob user) => null;

    /// <summary>
    /// Whether this item in <paramref name="user"/>'s active hand builds on empty tiles. A look into open space meets nothing that one could click, so the client picks
    /// the tile and outlines it (docs/ai/specs/endless-space.md 3.4).
    /// </summary>
    public virtual bool builds_on_empty(mob user) => false;

    /// <summary>The empty tile in reach at which <paramref name="user"/>'s client aims now and on which something may be built; null when it aims at anything else.</summary>
    protected static turf_open EmptyTileAimedAt(mob user)
    {
        if (user is not mob_living || user.client?.dm_mouse_over is not atom { gc_destroyed: null } aimed || get_turf(aimed) is not turf_open place)
            return null;
        return place is turf_open_space or turf_open_openspace && Dm.truthy(place.CanBuildHere()) && Dm.truthy(Waiting.NoSleep(aimed.Adjacent(user))) ? place : null;
    }

    protected static BuildPreview Lattice(turf place) => new("icons/obj/smooth_structures/lattice.dmi", "lattice-0", 0, null, 0, 0, place);

    protected static BuildPreview Catwalk(turf place) => new("icons/obj/smooth_structures/catwalk.dmi", "catwalk-0", 0, null, 0, 0, place);

    protected static BuildPreview Plating(turf place) => new("icons/turf/floors.dmi", "plating", 0, null, 0, 0, place);
}

public partial class obj_item_stack_rods
{
    public override bool builds_on_empty(mob user) => true;

    // (_open.cs build_with_rods: a lattice, a catwalk on that)
    public override BuildPreview? build_preview(mob user)
        => EmptyTileAimedAt(user) is not { } place || Dm.locate<obj_structure_lattice_catwalk>(place) != null ? null
            : Dm.locate<obj_structure_lattice>(place) != null ? Catwalk(place) : Lattice(place);
}

public partial class obj_item_stack_tile_iron
{
    public override bool builds_on_empty(mob user) => true;

    // (_open.cs build_with_floor_tiles: beside a floor, or on a lattice)
    public override BuildPreview? build_preview(mob user)
        => EmptyTileAimedAt(user) is { } place && (Dm.truthy(place.has_valid_support()) || Dm.locate<obj_structure_lattice>(place) != null) ? Plating(place) : null;
}

public partial class obj_item_construction_rcd
{
    public override bool builds_on_empty(mob user) => Dm.eq(construction_mode, RCD_TURF);

    public override BuildPreview? build_preview(mob user)
        => !builds_on_empty(user) || EmptyTileAimedAt(user) is not { } place ? null
            : rcd_design_path == typeof(turf_open_floor_plating_rcd) ? Plating(place)
            : rcd_design_path == typeof(obj_structure_lattice_catwalk) && Dm.locate<obj_structure_lattice_catwalk>(place) == null ? Catwalk(place) : null;
}

public partial class obj_item_pipe_dispenser
{
    public override bool builds_on_empty(mob user) => recipe != null && Dm.truthy(Dm.bitand(Dm.num(mode), BUILD_MODE));
}
