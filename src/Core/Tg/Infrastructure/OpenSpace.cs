using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>
/// What tg's code has to do with open space (docs/ai/specs/endless-space.md): adding levels of it to a running world, and what the grid
/// that keeps its tiles (Builtin/MapGrid.Open.cs) has to know about a tile, that one is ready, built on or not needed any more.
/// </summary>
public static class OpenSpace
{
    /// <summary>What open space is made of: tg's <c>world.turf</c>, whatever a test world fills its levels with.</summary>
    internal static readonly Type Plain = typeof(turf_open_space_basic);

    /// <summary>
    /// Adds a grid of <paramref name="levels"/> levels of open space over every level there is, each linked with the one above and below.
    /// It goes from (<paramref name="minX"/>, <paramref name="minY"/>) to (<paramref name="maxX"/>, <paramref name="maxY"/>); no tile is made.
    /// </summary>
    public static TileGrid Add(string name, int levels, int minX, int minY, int maxX, int maxY, int rim = 8, DmList traits = null)
        => Add(name, new TileGrid(MapGrid.Current.maxz + 1, MapGrid.Current.maxz + levels, 1, 0, minX, minY, maxX, maxY, rim), traits);

    /// <summary>How many levels of open space there are under and over a station, and how many tiles past each of its sides: 4 km each way.</summary>
    public const int Round = 2000;

    /// <summary>
    /// Adds the levels of a station of <paramref name="width"/> by <paramref name="height"/> tiles, one for each of <paramref name="decks"/> (its traits), with
    /// <see cref="Round"/> levels and tiles of open space on every side of them. Returns the lowest of its own.
    /// </summary>
    internal static float AddRound(string name, DmList decks, int width, int height)
    {
        int low = MapGrid.Current.maxz + 1, first = low + Round, last = first + decks.Count - 1;
        foreach (DmList deck in Dm.each<DmList>(decks))
            deck.Remove(ZTRAIT_LINKAGE); // (space goes on past their sides: they lead to no other level)
        // DEVIATION(DV2058): tg's station levels and its levels of space ruins are parts of one space: what is near the station's own levels counts as the station's, the rest as space ruins
        DmList near = Dm.list(Dm.kv(ZTRAIT_STATION, TRUE)), far = Dm.list(Dm.kv(ZTRAIT_SPACE_RUINS, TRUE));
        Add(name, new TileGrid(low, last + Round, first, last, 1 - Round, 1 - Round, width + Round, height + Round),
            z => z >= first - SurroundingLevels && z <= last + SurroundingLevels ? near : far, decks);
        return first;
    }

    /// <summary><see cref="Add(string, TileGrid, Func{int, DmList}, DmList)"/> with the same traits on each level.</summary>
    public static TileGrid Add(string name, TileGrid grid, DmList traits = null) => Add(name, grid, _ => traits, null);

    /// <summary>
    /// Adds a grid of open space whose levels follow those there are. The levels it has a field on (<see cref="TileGrid.FieldLow"/>) are made whole inside the map's own width
    /// and height, of plain space until something is loaded there, and go on past it as the others do; <paramref name="decks"/> has the traits of each of them,
    /// <paramref name="traits"/> gives those of any other level.
    /// </summary>
    internal static TileGrid Add(string name, TileGrid grid, Func<int, DmList> traits, DmList decks)
    {
        if (SSmapping is { z_list: null })
            throw new InvalidOperationException("open space needs SSmapping's list of the levels that are there (z_list)");
        MapGrid.Current.Open(grid);
        Dm.world.maxz = grid.High;
        SSmobs?.MaxZChanged(); // (tg's incrementMaxZ, for all of them at once)
        SSai_controllers?.on_max_z_changed();
        if (SSmapping == null)
            return grid; // a world without tg's subsystems
        var shared = new Dictionary<(DmList, bool, bool), DmList>(); // the levels of open space share their traits: one list for all that have the same
        for (int z = grid.Low; z <= grid.High; z++)
        {
            bool up = z < grid.High, down = z > grid.Low;
            datum_space_level level;
            if (decks != null && grid.HasField(z))
            {
                int deck = z - grid.FieldLow;
                var of = (DmList)decks[(float)(deck + 1)];
                of[ZTRAIT_UP] = Dm.num(up);
                of[ZTRAIT_DOWN] = Dm.num(down);
                level = Dm.@new<datum_space_level>((float)z, deck == 0 ? name : Dm.text("[] []", name, (float)(deck + 1)), of);
            }
            else
            {
                // (made without traits, so that they are not among tg's levels_by_trait: who picks a level of the station means one of its own)
                level = Dm.@new<datum_space_level>((float)z, name, Dm.list());
                DmList own = traits(z);
                if (!shared.TryGetValue((own, up, down), out DmList of))
                    shared[(own, up, down)] = of = Traits(own, up, down);
                level.traits = of;
            }
            SSmapping.manage_z_level(level, filled_with_space: TRUE, contain_turfs: FALSE);
            SSmapping.generate_linkages_for_z_level((float)z);
            SSmapping.calculate_z_level_gravity((float)z);
            if (Dm.truthy(SSdcs._listen_lookup?[COMSIG_GLOB_NEW_Z]))
                SSdcs._SendSignal(COMSIG_GLOB_NEW_Z, Dm.list(SSdcs, level));
        }
        return grid;
    }

    private static DmList Traits(DmList common, bool up, bool down)
    {
        DmList of = common == null ? Dm.list() : common.Copy();
        of[ZTRAIT_UP] = Dm.num(up);
        of[ZTRAIT_DOWN] = Dm.num(down);
        return of;
    }

    /// <summary>Whether two levels are of one space, so that one goes from any place of the one to any place of the other.</summary>
    internal static bool InOneSpace(float z, float other) => MapGrid.Current.Map.GridOf((int)z) is { } grid && grid.Holds((int)other);

    /// <summary>Whether level <paramref name="z"/> is one of a grid of open space.</summary>
    internal static bool Has(float z) => MapGrid.Current.Map.GridOf((int)z) != null;

    /// <summary>
    /// The level that stands for level <paramref name="z"/> where tg asks how far something reaches (radio, gravity, announcements): all the space under
    /// and over a station counts as the nearest of the station's own levels, any other level as itself (<see cref="MapCells.DeckOf"/>).
    /// </summary>
    public static float Deck(float z) => MapGrid.Current.Map.DeckOf((int)z);

    /// <summary><see cref="Deck(float)"/> of a value that is a level or null.</summary>
    internal static object DeckOf(object z) => z is float level ? Deck(level) : z;

    /// <summary><see cref="Deck(float)"/> for code outside the simulation's step.</summary>
    public static int Deck(World world, int z) => MapGrid.Of(world).Map.DeckOf(z);

    /// <summary>The station's lowest level; 1 on a map without open space round a station.</summary>
    public static int GroundLevel(World world) => MapGrid.Of(world).Map.GroundLevel;

    /// <summary>The number of a tile's level as people read it (<see cref="MapCells.ShownLevel"/>).</summary>
    internal static float Shown(float z) => MapGrid.Current.Map.ShownLevel((int)z);

    /// <summary>Whether level <paramref name="z"/> is nothing but the space under or over a station.</summary>
    internal static bool IsPastDecks(float z) => Deck(z) != z;

    /// <summary>The number level <paramref name="z"/> would have without the open space under and over a station, for the few places where tg counts levels.</summary>
    internal static float Number(float z)
    {
        float number = Deck(z);
        foreach (TileGrid grid in MapGrid.Current.Map.Grids)
        {
            if (grid.FieldLow > grid.FieldHigh || grid.Low > z)
                continue;
            number -= grid.FieldLow - grid.Low;
            if (grid.High < z)
                number -= grid.High - grid.FieldHigh;
        }
        return number;
    }

    // How far under and over a station's own levels its surroundings go: about as far as tg's level goes on past the hull sideways
    private const int SurroundingLevels = 40;

    // The grid of open space the station stands in; null on a map whose station has none round it.
    private static TileGrid? RoundStation => MapGrid.Current.Map is var map ? map.GridOf(map.GroundLevel) : null;

    /// <summary>Whether open space goes on round the station (<see cref="AddRound"/>), so that there are no levels of space of their own.</summary>
    internal static bool HasStation => RoundStation != null;

    /// <summary>
    /// A place in the space round the station, between <paramref name="nearest"/> and <paramref name="farthest"/> tiles (2 m each) from the box of its own levels, in any direction; null
    /// if there is none that <paramref name="isFree"/>. Near and far are picked alike, not by how much space there is, so that not nearly all are far away.
    /// </summary>
    private static (int X, int Y, int Z)? PickPlace(int nearest, int farthest, Func<int, int, int, bool> isFree = null)
    {
        if (RoundStation is not { } grid)
            return null;
        int width = (int)Dm.world.maxx, height = (int)Dm.world.maxy;
        int most = farthest + (int)MathF.Sqrt(width * width + height * height) / 2;
        for (int tries = 0; tries < 500; tries++)
        {
            float up = rand(-1000, 1000) / 1000f, turn = rand(0, 3599) / 10f, away = rand(nearest, most), flat = away * MathF.Sqrt(1 - up * up);
            int x = (int)MathF.Round((1 + width) / 2f + flat * Dm.cos(turn)), y = (int)MathF.Round((1 + height) / 2f + flat * Dm.sin(turn));
            int z = (int)MathF.Round((grid.FieldLow + grid.FieldHigh) / 2f + away * up);
            if (FromBox(x, y, z, (1, 1, grid.FieldLow, width, height, grid.FieldHigh)) is var from && (from < nearest || from > farthest) || isFree?.Invoke(x, y, z) == false)
                continue;
            return (x, y, z);
        }
        return null;
    }

    private static float FromBox(int x, int y, int z, (int West, int South, int Low, int East, int North, int High) box)
    {
        int over = Past(x, box.West, box.East), up = Past(y, box.South, box.North), levels = Past(z, box.Low, box.High);
        return MathF.Sqrt(over * over + up * up + levels * levels);

        static int Past(int at, int low, int high) => at < low ? low - at : at > high ? at - high : 0;
    }

    /// <summary>A tile somewhere in the space round the station, 100 to 500 m away from it: where tg puts things on a random tile of a random level of space. Null without such space.</summary>
    internal static turf RandomTurf() => PickPlace(50, 250) is { } at ? MapGrid.Current.Make(at.X, at.Y, at.Z) : null;

    // The ruins hang 300 m to 2 km away from the station, 100 m or more from each other.
    private const int NearestRuin = 150, FarthestRuin = 1000, BetweenRuins = 50;

    /// <summary>
    /// The middle of a place for a ruin of <paramref name="width"/> by <paramref name="height"/> tiles; null if there is none. Not on a level that counts as the station's, and on one of its
    /// own: tg's rules for a level (a ruin's gravity generator, its creatures) then hold for each ruin alone.
    /// </summary>
    internal static turf RuinPlace(float width, float height)
    {
        if (RoundStation is not { } grid)
            return null;
        var others = new List<(int West, int South, int Low, int East, int North, int High)>();
        foreach (object key in Dm.each(SSmapping.active_ruins))
            if (key is turf corner && SSmapping.active_ruins[key] is datum_map_template_ruin ruin && grid.Holds(corner.dm_grid_z))
                others.Add((corner.dm_grid_x, corner.dm_grid_y, corner.dm_grid_z, corner.dm_grid_x + (int)ruin.width - 1, corner.dm_grid_y + (int)ruin.height - 1, corner.dm_grid_z));
        int reach = (int)MathF.Ceiling(MathF.Max(width, height) / 2f);
        return PickPlace(NearestRuin + reach, FarthestRuin, IsFree) is { } at ? MapGrid.Current.Make(at.X, at.Y, at.Z) : null;

        bool IsFree(int x, int y, int z)
        {
            if (z >= grid.FieldLow - SurroundingLevels && z <= grid.FieldHigh + SurroundingLevels)
                return false;
            foreach (var other in others)
                if (z == other.Low || FromBox(x, y, z, other) < BetweenRuins + reach)
                    return false;
            return true;
        }
    }

    /// <summary>
    /// A level of the space round the station on which nothing stands, 1 to 2 km over or under it: for the ships that tg puts on its empty level of space. Null without such space.
    /// </summary>
    public static float? EmptyLevel()
    {
        if (RoundStation is not { } grid)
            return null;
        var taken = new HashSet<int>();
        foreach (BlockAt block in MapGrid.Current.Map.Blocks)
            taken.Add(block.Z);
        for (int tries = 0; tries < 500; tries++)
        {
            int away = (int)rand(500, 1000), z = rand(0, 1) == 0 ? grid.FieldLow - away : grid.FieldHigh + away;
            if (!taken.Contains(z))
                return z;
        }
        return null;
    }

    /// <summary>
    /// tg's gravity of the level a tile is on. In open space that of the station's nearest level holds too, but not in a ruin, which has only what stands on its own level.
    /// </summary>
    internal static object LevelGravity(turf t, area at)
    {
        object own = SSmapping.gravity_by_z_level[t.z];
        return at is area_ruin || !IsPastDecks(t.z) ? own : max(own, SSmapping.gravity_by_z_level[Deck(t.z)]);
    }

    /// <summary>Whether a tile of a station level lies in the station's surroundings, which what may not leave the station can be carried to: tg's level, and as far up and down.</summary>
    internal static bool IsRoundStation(turf t)
        => t.x >= 1 && t.y >= 1 && t.x <= Dm.world.maxx && t.y <= Dm.world.maxy && Math.Abs(t.z - Deck(t.z)) <= SurroundingLevels;

    /// <summary>
    /// tg's stack of the levels that are linked with <paramref name="z"/>, the highest first, if it is one of a grid of open space (null for others): those
    /// the grid keeps whole, a station's own, and <paramref name="z"/> itself. What stands on one of the others is found by its <see cref="Deck"/>.
    /// </summary>
    internal static DmList Stack(float z)
    {
        if (MapGrid.Current.Map.GridOf((int)z) is not { } grid)
            return null;
        (int low, int high) = grid.FieldLow <= grid.FieldHigh ? (grid.FieldLow, grid.FieldHigh) : (grid.Low, grid.High);
        DmList stack = Dm.list();
        for (int level = high; level >= low; level--)
            stack.Add((float)level);
        if (z < low || z > high)
            stack.Add(z);
        return stack;
    }

    /// <summary>Whether open space goes on under a tile where nobody needed one yet.</summary>
    internal static bool IsUnder(turf t) => IsNext(t, -1);

    /// <summary>Whether open space goes on over a tile where nobody needed one yet.</summary>
    internal static bool IsOver(turf t) => IsNext(t, 1);

    private static bool IsNext(turf t, int up)
    {
        MapGrid grid = MapGrid.Of(World.Current);
        return t is { dm_on_grid: true } && grid.InOneGrid(t.dm_grid_z, t.dm_grid_z + up) && grid.IsUnmade(t.dm_grid_x, t.dm_grid_y, t.dm_grid_z + up);
    }

    /// <summary>
    /// Whether there is a level right over (<paramref name="up"/> 1) or under (-1) a place, whatever stands on either: tg's <c>GET_TURF_ABOVE</c> and
    /// <c>GET_TURF_BELOW</c> as a question, which open space answers without making a tile.
    /// </summary>
    internal static bool GoesOn(World world, int x, int y, int z, int up)
    {
        MapGrid grid = MapGrid.Of(world);
        if (grid.TurfAt(x, y, z) is { } here)
            return (up > 0 ? GET_TURF_ABOVE(here) : GET_TURF_BELOW(here)) is turf || IsNext(here, up);
        return grid.IsUnmade(x, y, z) && grid.InOneGrid(z, z + up);
    }

    /// <summary>tg's <c>GET_TURF_BELOW</c> for whoever goes there: in open space the tile is made if nobody needed it yet.</summary>
    internal static turf Below(turf t)
        => t == null ? null : GET_TURF_BELOW(t) as turf ?? (IsUnder(t) ? MapGrid.Current.Make(t.dm_grid_x, t.dm_grid_y, t.dm_grid_z - 1) : null);

    /// <summary>tg's <c>GET_TURF_ABOVE</c> for whoever goes there: in open space the tile is made if nobody needed it yet.</summary>
    internal static turf Above(turf t)
        => t == null ? null : GET_TURF_ABOVE(t) as turf ?? (IsOver(t) ? MapGrid.Current.Make(t.dm_grid_x, t.dm_grid_y, t.dm_grid_z + 1) : null);

    /// <summary>tg's <c>get_step_multiz</c> for the air: null in open space over or under a tile where nobody needed a tile yet and no air would go.</summary>
    internal static turf AirStep(turf from, float direction)
    {
        // (a missing tile is plain space, which takes air from above and gives none: _open.dm zAirIn, zAirOut. Space over it has none to give)
        if (direction == UP && IsOver(from) || direction == DOWN && IsUnder(from) && (from is turf_open_space || !Dm.truthy(from.zAirOut(DOWN))))
            return null;
        return get_step_multiz(from, direction) as turf;
    }

    /// <summary>tg's <c>get_step_multiz</c> that makes nothing.</summary>
    internal static turf MadeStep(turf from, float direction)
    {
        float level = Dm.num(Dm.bitand(direction, Dm.bitor(UP, DOWN)));
        turf over = level == UP ? GET_TURF_ABOVE(from) as turf : level == DOWN ? GET_TURF_BELOW(from) as turf : from;
        return over == null ? null : Builtins.get_made_step(over, direction - level);
    }

    /// <summary>tg's <c>RANGE_TURFS</c> for who needs every tile there and not only those that something needed before: in open space the others are made.</summary>
    internal static DmList RangeTurfs(object radius, atom center)
    {
        if (get_turf(center) is { } middle)
        {
            (int x, int y, int around) = (middle.dm_grid_x, middle.dm_grid_y, (int)Dm.num(radius));
            MapGrid.Current.MakeBox(x - around, y - around, x + around, y + around, middle.dm_grid_z);
        }
        return RANGE_TURFS(radius, center);
    }

    /// <summary>tg's <c>RANGE_TURFS</c> without the tiles of open space that stand only for the moment.</summary>
    internal static DmList KeptTurfs(object radius, atom center)
    {
        DmList kept = Dm.list();
        foreach (turf t in Dm.each<turf>(RANGE_TURFS(radius, center)))
            if (!t.dm_alone)
                kept.Add(t);
        return kept;
    }

    /// <summary>tg's <c>block</c> of one level for who puts a part of itself on every tile of it, or goes to one of them: in open space the missing ones are made.</summary>
    internal static DmList Block(float west, float south, float z, float east, float north)
    {
        MapGrid.Current.MakeBox((int)MathF.Floor(west), (int)MathF.Floor(south), (int)MathF.Floor(east), (int)MathF.Floor(north), (int)MathF.Floor(z));
        return Builtins.block(west, south, z, east, north, z);
    }

    /// <summary>
    /// tg's <c>LISTASSERTLEN(lists, levels, list())</c> of a list with a list for each level. A level that is open space alone gets its own only when
    /// something first needs it (<see cref="ListOf"/>): there are thousands of them, with next to nothing on any.
    /// </summary>
    internal static void ListEachLevel(DmList lists, float levels)
    {
        float had = lists.len;
        if (had >= levels)
            return;
        lists.len = levels;
        MapCells map = MapGrid.Current.Map;
        for (float z = had + 1; z <= levels; z++)
            if (map.GridOf((int)z) == null || map.HasField((int)z))
                lists[z] = Dm.list();
    }

    /// <summary>The list of level <paramref name="z"/> in a list with a list for each level (<see cref="ListEachLevel"/>).</summary>
    internal static DmList ListOf(DmList lists, float z)
    {
        ListEachLevel(lists, z);
        if (lists[z] is not DmList of)
            lists[z] = of = Dm.list();
        return of;
    }

    /// <summary>
    /// Initialises a tile that was just made as SSatoms does with those of a level it loads: it has always been there. Beside a floor or a wall it gives starlight, as the
    /// space round those does that was there before them (<c>ChangeTurf</c>, the lighting objects). While the world is set up (the ruins are loaded then) it waits for SSatoms and
    /// SSlighting, which ready it with everything else; while a map is loaded later (a ship's) nobody else would.
    /// </summary>
    internal static void Initialise(turf made)
    {
        if (made == null || SSatoms == null)
            return;
        if (SSatoms.initialized != INITIALIZATION_INSSATOMS || SSatoms.init_start_time != null)
        {
            if (!Dm.truthy(Dm.bitand(made.flags_1, INITIALIZED_1)))
                SSatoms.InitAtom(made, FALSE, Dm.list(TRUE));
            if (made is turf_open_space space && IsBesideOther(MapGrid.Current, space))
                Waiting.NoSleep(space.enable_starlight());
        }
        if (made is turf_open end && MapGrid.Current.Map.GridOf(made.dm_grid_z) is { } grid)
            LeadAcross(end, grid);
        ShareCorners(MapGrid.Current, made);
    }

    // The corners that light is reckoned at are shared by the four tiles round each: those the tiles beside a new one have already are its own as well
    // (datum_lighting_corner.New, which finds only the tiles that are there).
    private static void ShareCorners(MapGrid grid, turf made)
    {
        (int x, int y, int z) = (made.dm_grid_x, made.dm_grid_y, made.dm_grid_z);
        turf north = grid.TurfAt(x, y + 1, z), south = grid.TurfAt(x, y - 1, z), east = grid.TurfAt(x + 1, y, z), west = grid.TurfAt(x - 1, y, z);
        if ((north?.lighting_corner_SE ?? east?.lighting_corner_NW ?? grid.TurfAt(x + 1, y + 1, z)?.lighting_corner_SW) is { } northeast)
            (made.lighting_corner_NE = northeast).master_SW = made;
        if ((south?.lighting_corner_NE ?? east?.lighting_corner_SW ?? grid.TurfAt(x + 1, y - 1, z)?.lighting_corner_NW) is { } southeast)
            (made.lighting_corner_SE = southeast).master_NW = made;
        if ((south?.lighting_corner_NW ?? west?.lighting_corner_SE ?? grid.TurfAt(x - 1, y - 1, z)?.lighting_corner_NE) is { } southwest)
            (made.lighting_corner_SW = southwest).master_NE = made;
        if ((north?.lighting_corner_SW ?? west?.lighting_corner_NE ?? grid.TurfAt(x - 1, y + 1, z)?.lighting_corner_SE) is { } northwest)
            (made.lighting_corner_NW = northwest).master_SE = made;
    }

    // The far ends of space: who comes to the last tiles goes on from the opposite side, as at the edges of tg's levels (_open.dm transfer_occupant).
    private static void LeadAcross(turf_open end, TileGrid grid)
    {
        int x = Across(end.dm_grid_x, grid.MinX, grid.MaxX), y = Across(end.dm_grid_y, grid.MinY, grid.MaxY), z = Across(end.dm_grid_z, grid.Low, grid.High);
        if ((x, y, z) != (end.dm_grid_x, end.dm_grid_y, end.dm_grid_z))
            (end.destination_x, end.destination_y, end.destination_z) = ((float)x, (float)y, (float)z);
    }

    private static int Across(int at, int low, int high) => high - low < 4 ? at : at == low ? high - 1 : at == high ? low + 1 : at;

    // Nothing is built this near to the far ends of space, in tiles and in levels: it would be cut in two.
    private const int EndTiles = 50, EndLevels = 25;

    /// <summary>Whether a tile lies at a far end of space, where one comes in again from the opposite side and nothing can be built.</summary>
    internal static bool IsFarEnd(turf t)
        => MapGrid.Current.Map.GridOf(t.dm_grid_z) is { } grid && (IsNearEnd(t.dm_grid_z, grid.Low, grid.High, EndLevels)
            || IsNearEnd(t.dm_grid_x, grid.MinX, grid.MaxX, EndTiles) || IsNearEnd(t.dm_grid_y, grid.MinY, grid.MaxY, EndTiles));

    /// <summary>The first tile of level <paramref name="z"/> from the west: tg's 1, but in open space, which goes on past the station's own field (<c>world.maxx</c>) both ways.</summary>
    internal static float West(float z) => MapGrid.Current.Bounds((int)z).West;

    /// <summary>The first tile of level <paramref name="z"/> from the south, as <see cref="West"/>.</summary>
    internal static float South(float z) => MapGrid.Current.Bounds((int)z).South;

    /// <summary>The last tile of level <paramref name="z"/> towards the east: tg's <c>world.maxx</c>, but in open space, as <see cref="West"/>.</summary>
    internal static float East(float z) => MapGrid.Current.Bounds((int)z).East;

    /// <summary>The last tile of level <paramref name="z"/> towards the north: tg's <c>world.maxy</c>, but in open space, as <see cref="West"/>.</summary>
    internal static float North(float z) => MapGrid.Current.Bounds((int)z).North;

    /// <summary>Whether a tile is one of the first or the last <paramref name="tiles"/> of its level, either way.</summary>
    internal static bool IsNearEdge(turf t, float tiles)
        => t.x < West(t.z) - 1 + tiles || t.x > East(t.z) - tiles || t.y < South(t.z) - 1 + tiles || t.y > North(t.z) - tiles;

    /// <summary>Whether <paramref name="z"/> is the lowest or the highest level of a grid of open space.</summary>
    internal static bool IsLastLevel(float z) => MapGrid.Current.Map.GridOf((int)z) is { } grid && (z == grid.Low || z == grid.High);

    private static bool IsNearEnd(int at, int low, int high, int within) => high - low > 4 * within && (at < low + within || at > high - within);

    // tg's test of update_starlight, of the tiles that are there.
    private static bool IsBesideOther(MapGrid grid, turf t)
    {
        for (int y = t.dm_grid_y - 1; y <= t.dm_grid_y + 1; y++)
            for (int x = t.dm_grid_x - 1; x <= t.dm_grid_x + 1; x++)
                if (grid.TurfAt(x, y, t.dm_grid_z) is not (null or turf_open_space or turf_cordon))
                    return true;
        return false;
    }

    /// <summary>The turf that stands for all tiles nobody made (<see cref="MapGrid.Ask"/>): no part of the world. The server's senders may be the first to ask for it, outside of the simulation.</summary>
    internal static turf StandIn(World world, area space)
    {
        var all = new turf_open_space_basic { air = TgState.Of(world).turf_open_space__space_gas };
        all.dm_set_loc_alone(space);
        return all;
    }

    /// <summary>
    /// Whether something is built on the tile, which then keeps a rim of real tiles round it: a floor, a wall or a ceiling, a structure or a machine
    /// that is fixed there.
    /// </summary>
    internal static bool IsBuilt(turf t)
    {
        if (t is not turf_open_space || HasCeiling(t))
            return true;
        foreach (atom thing in t.dm_held)
            if (thing is obj_structure { anchored: not 0 } or obj_machinery { anchored: not 0 })
                return true;
        return false;
    }

    /// <summary>Whether nothing would be lost if the tile were made anew: plain space with nothing on it, which nothing listens to, lights or breathes from.</summary>
    internal static bool IsIdle(turf t)
        => (t.GetType() == Plain || t.GetType() == typeof(turf_open_space)) && t.dm_held.Count == 0 && !t.dm_contents_handed_out && t.light_on == 0
            && t._listen_lookup == null && t._signal_procs == null && t._datum_components == null && t._status_traits == null
            && t is not turf_open { atmos_adjacent_turfs.len: > 0 } && !HasCeiling(t);

    private static bool HasCeiling(turf t) => CeilingSystem.Of(World.Current).At(t.dm_grid_x, t.dm_grid_y, t.dm_grid_z).Exists;

    /// <summary>Lets go of what else a flight through open space left behind: the cells of tg's spatial grid.</summary>
    internal static void Tidy() => SSspatial_grid?.drop_idle_cells();
}
