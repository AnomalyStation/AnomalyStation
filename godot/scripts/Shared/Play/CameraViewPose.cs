using System.Globalization;
using System.Linq;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// DV1109: feeds share turf plans, not the player's visibility. Each displayed feed renews
// its exact chunks until the next budgeted map update, including on a paused replica tick.
public sealed class FeedTurfDemand
{
    private readonly HashSet<(int, int, int)> _active = new();

    public void Request(HashSet<(int, int, int)> chunks, HashSet<(int, int, int)> deferred, HashSet<(int, int, int)> dirty)
    {
        foreach (var key in chunks)
            if (_active.Add(key) && deferred.Remove(key))
                dirty.Add(key);
    }

    public bool Includes((int, int, int) key) => _active.Contains(key);
    public void EndFrame() => _active.Clear();
}

/// <summary>
/// M10 slice D (D268): where the camera console's second 3D view looks from. tg's security camera hangs on the wall its <c>dir</c> points
/// to (camera.dm:141 <c>get_turfs_to_mount_on</c>: the turf one step in its dir), so the view sits near that wall under the ceiling,
/// looks the other way into the tile and the room, and tilts down. Engine-free (compiled into the tests too).
/// </summary>
public static class CameraViewPose
{
    // DV1109: parse only the screen's turfs, on the camera's level and those linked to it. A stale position, a malformed
    // or missing list, and a camera that has just moved off the old list must all show static.
    public static HashSet<(int X, int Y, int Z)> FeedCells(string encoded, int x, int y, int z, MapGrid map)
    {
        if (map == null)
            return new();
        var cells = Anomaly.Core.Motion.FeedCells.Decode(encoded, map.Cells);
        if (!cells.Contains((x, y, z)))
            return new();
        var (low, high) = StackOf(z, map);
        cells.RemoveWhere(cell => cell.Z < low || cell.Z > high);
        return cells;
    }

    /// <summary>The lowest and the highest level joined to level <paramref name="z"/>.</summary>
    public static (int Low, int High) StackOf(int z, MapGrid map)
    {
        if (map.Cells.GridOf(z) is { } grid)
            return (grid.Low, grid.High);
        int low = z, high = z;
        while (map.LinkedBelowLevels.Contains(low))
            low--;
        while (map.LinkedBelowLevels.Contains(high + 1))
            high++;
        return (low, high);
    }

    /// <summary>How far, in tiles, an AI's camera window sees, and how far any camera's picture goes on past what it sees, into the dark.</summary>
    public const int EyeReach = 15, DrawnReach = 24;

    /// <summary>DEVIATION(DV1736): the tiles an AI's camera window looks into about <paramref name="eye"/>: those the camera net covers, on every joined level.</summary>
    public static HashSet<(int X, int Y, int Z)> EyeCells((int X, int Y, int Z) eye, MapGrid map,
        IReadOnlyDictionary<(int X, int Y, int Z), ulong> chunks, Func<int, int, int, bool> obscured)
    {
        var cells = new HashSet<(int, int, int)>();
        if (map == null || eye.Z < 1 || eye.Z > map.Levels)
            return cells;
        var (low, high) = StackOf(eye.Z, map);
        foreach (int z in chunks.Keys.Select(chunk => chunk.Z).Distinct()) // (of the thousands of levels of open space, those the net covers)
        {
            if (z < low || z > high)
                continue;
            (int west, int south, int east, int north) = map.Cells.BoundsOf(z);
            for (int y = Math.Max(south, eye.Y - EyeReach); y <= Math.Min(north, eye.Y + EyeReach); y++)
                for (int x = Math.Max(west, eye.X - EyeReach); x <= Math.Min(east, eye.X + EyeReach); x++)
                    if (chunks.ContainsKey((ReplicaWorld.ChunkCoord(x), ReplicaWorld.ChunkCoord(y), z)) && !obscured(x, y, z))
                        cells.Add((x, y, z));
        }
        return cells;
    }

    // A move into or out of this view can leave the interpolated picture across its boundary for a tick.
    public static bool ContainsActor(HashSet<(int X, int Y, int Z)> cells, EntityPose drawn, EntityState current)
        => cells.Contains((FovMask.Cell(drawn.X), FovMask.Cell(drawn.Y), drawn.Z))
            && cells.Contains((current.X, current.Y, current.Z));

    // DV387: a popup or AI PiP carries an area instead of a camera REF. The camera net's static
    // must cut holes in that area even though its main-world overlay is not in the viewport.
    public static HashSet<(int X, int Y, int Z)> AreaCells(ViewArea area, MapGrid map,
        IReadOnlyDictionary<(int X, int Y, int Z), ulong> chunks, Func<int, int, int, bool> obscured)
    {
        var cells = new HashSet<(int, int, int)>();
        if (map == null || !map.Cells.Holds(area.X1, area.Y1, area.Z) || !map.Cells.Holds(area.X2, area.Y2, area.Z))
            return cells;
        // picture_in_picture.cs names its popped-out map camera-[ref]_map. Ordinary map
        // popups (the detective's spyglasses) have no camera-network masks.
        bool camera = area.ScreenId != 0 || area.Map?.StartsWith("camera-", StringComparison.Ordinal) == true;
        for (int y = area.Y1; y <= area.Y2; y++)
            for (int x = area.X1; x <= area.X2; x++)
                if (!camera || chunks.ContainsKey((ReplicaWorld.ChunkCoord(x), ReplicaWorld.ChunkCoord(y), area.Z)) && !obscured(x, y, area.Z))
                    cells.Add((x, y, area.Z));
        return cells;
    }

    /// <summary>How far from the tile's centre toward its wall the lens is, in metres (the tile is 2 m: just off the wall).</summary>
    public const float WallOffset = 0.8f;

    /// <summary>The lens height as a share of the level's height (under the ceiling, where the camera sprite hangs).</summary>
    public const float HeightShare = 0.85f;

    /// <summary>How far the view tilts down, in radians (about 20 degrees).</summary>
    public const float Pitch = -0.35f;

    /// <summary>The tilt of a camera over an opening to the floor below, in radians (30 degrees).</summary>
    public const float PitchOverOpening = -MathF.PI / 6f;

    /// <summary>
    /// <see cref="Of"/> for a camera's monitor (DV1737): one whose own tile, or the tile before it (a gallery's edge), is open to the level
    /// below hangs over a tall room and looks further down.
    /// </summary>
    public static (float X, float Y, float Z, float Yaw, float Pitch) OnScreen(int x, int y, int z, byte dir, Func<int, int, int, bool> openBelow)
    {
        var pose = Of(x, y, z, dir);
        int dx = ((dir & 8) != 0 ? 1 : 0) - ((dir & 4) != 0 ? 1 : 0), dy = ((dir & 2) != 0 ? 1 : 0) - ((dir & 1) != 0 ? 1 : 0);
        return openBelow(x, y, z) || openBelow(x + dx, y + dy, z) ? pose with { Pitch = PitchOverOpening } : pose;
    }

    /// <summary>The Godot position, yaw and pitch of the view of a camera on BYOND tile (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>) facing <paramref name="dir"/>.</summary>
    public static (float X, float Y, float Z, float Yaw, float Pitch) Of(int x, int y, int z, byte dir)
    {
        int dx = ((dir & 4) != 0 ? 1 : 0) - ((dir & 8) != 0 ? 1 : 0);
        int dy = ((dir & 1) != 0 ? 1 : 0) - ((dir & 2) != 0 ? 1 : 0);
        float wx = TileSpace.WorldX(x) + dx * WallOffset;
        float wz = TileSpace.WorldZ(y) - dy * WallOffset; // north is -Z
        float wy = TileSpace.WorldY(z) + TileSpace.LevelHeight * HeightShare;
        return (wx, wy, wz, TileSpace.DirYaw(Opposite(dir)), dir == 0 ? 0f : Pitch);
    }

    // DEVIATION(DV1113): the AI looks from the front of the housing. Stay on the mount's own
    // covered turf even when panning. The console view and physical light still use Of.
    public static (float X, float Y, float Z, float Yaw, float Pitch) AiLens(int x, int y, int z, byte dir)
    {
        var mount = Of(x, y, z, dir);
        const float forward = 0.32f;
        return (mount.X - forward * MathF.Sin(mount.Yaw), mount.Y, mount.Z - forward * MathF.Cos(mount.Yaw), mount.Yaw, mount.Pitch);
    }

    /// <summary>BYOND's opposite direction (north and south, east and west swapped).</summary>
    public static byte Opposite(byte dir)
        => (byte)(((dir & 1) << 1) | ((dir & 2) >> 1) | ((dir & 4) << 1) | ((dir & 8) >> 1));

    /// <summary>The entity id of a tg REF (<c>"[0x1f]"</c>), 0 for anything else.</summary>
    public static long IdOfRef(string reference)
    {
        if (reference == null || reference.Length < 5 || !reference.StartsWith("[0x", StringComparison.Ordinal) || reference[^1] != ']')
            return 0;
        return long.TryParse(reference.AsSpan(3, reference.Length - 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out long id) ? id : 0;
    }
}

// DEVIATION(DV1109): a secondary AI eye keeps its own aim. A physical lens is identified
// only by the active main lens at placement, never by searching nearby camera props.
public readonly record struct MulticamAim(float Yaw, float Pitch, long Mount = 0, int X = 0, int Y = 0, int Z = 0, byte Dir = 0)
{
    // Invert picture_in_picture.get_visible_turfs: lower-left = centre - floor(size / 2).
    internal static (int X, int Y, int Z) Centre(ViewArea area) =>
        (area.X1 + (area.X2 - area.X1 + 1) / 2, area.Y1 + (area.Y2 - area.Y1 + 1) / 2, area.Z);

    public (float X, float Y, float Z, long Hidden) Origin(ViewArea area)
    {
        var centre = Centre(area);
        if (Mount > 0 && centre == (X, Y, Z))
        {
            var lens = CameraViewPose.AiLens(X, Y, Z, Dir);
            return (lens.X, lens.Y, lens.Z, Mount);
        }
        float height = Math.Clamp(WorldScale.EyeHeight, .1f, TileSpace.LevelHeight - .1f);
        return (TileSpace.WorldX(centre.X), TileSpace.WorldY(area.Z) + height, TileSpace.WorldZ(centre.Y), 0);
    }
}

// New Camera can be clicked while the windows are hidden. The screen ids appear in creation
// order when multicam is shown. A pop-out's REF is that same id in hexadecimal.
public sealed class MulticamViews
{
    private const int MaxEyes = 6; // tg ai_defines.dm max_multicams
    private readonly List<(MulticamAim Aim, double Deadline)> _pending = new();
    private double _visibleSeconds;
    private readonly Dictionary<long, MulticamAim> _placed = new();
    private long _owner;

    public static long PopupId(string name)
        => name?.StartsWith("camera-", StringComparison.Ordinal) == true ? CameraViewPose.IdOfRef(name[7..]) : 0;

    public void SetOwner(long owner)
    {
        if (_owner == owner)
            return;
        _owner = owner;
        _pending.Clear();
        _placed.Clear();
    }

    public void Place(MulticamAim aim)
    {
        if (_pending.Count + _placed.Count < MaxEyes)
            _pending.Add((aim, _visibleSeconds + 3));
    }

    // Only a replicated PiP on the HUD proves that multicam is on. A pop-out alone
    // can persist while new placements are deliberately hidden by the server.
    public void AdvanceVisible(double delta)
    {
        _visibleSeconds += delta;
        while (_pending.Count > 0 && _pending[0].Deadline <= _visibleSeconds)
            _pending.RemoveAt(0);
    }

    public MulticamAim Resolve(long id, ViewArea area, Func<MulticamAim> current)
    {
        if (!_placed.TryGetValue(id, out var aim))
        {
            var centre = MulticamAim.Centre(area);
            int index = _pending.FindIndex(p => (p.Aim.X, p.Aim.Y, p.Aim.Z) == centre);
            if (index < 0)
                index = _pending.FindIndex(p => p.Aim.Z == 0);
            // Rejoining a round has no placement history. Don't identify a pre-existing
            // eye as a physical lens merely because the main view now uses one.
            aim = index >= 0 ? _pending[index].Aim : (current() with { Mount = 0 });
            if (index >= 0)
                _pending.RemoveAt(index);
            _placed[id] = aim;
        }
        return aim;
    }

    public void Closed(long id) => _placed.Remove(id);
}
