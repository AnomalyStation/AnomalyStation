using Anomaly.Core.Motion;

namespace Anomaly.Client.Shared.Light;

// Owner: M3 P7. Engine-free.

/// <summary>What a tile has of the sky: a roof or something opaque hides it, it falls through a glass roof, or there is nothing between.</summary>
public enum Sky : byte
{
    None,
    Glass,
    Open,
}

/// <summary>
/// What the light reads of the map: which tiles there are, what blocks light, the area's base light and whether a tile is a space
/// turf. <see cref="ReplicaLightCells"/> implements it over the replica; tests implement it over arrays.
/// <see cref="LightPages.Update"/> calls it from several threads at once: it must only read.
/// </summary>
public interface ILightCells
{
    /// <summary>Whether the map has the tile. One outside it has no light and stops none.</summary>
    bool Holds(int x, int y, int z);

    /// <summary>
    /// The blocks in which something may stand, on levels <paramref name="low"/> to <paramref name="high"/> and in columns <paramref name="west"/> to <paramref name="east"/> and
    /// rows <paramref name="south"/> to <paramref name="north"/> of blocks; one may come twice. The default asks for every block of the box.
    /// </summary>
    IEnumerable<BlockAt> BlocksOn(int low, int high, int west, int south, int east, int north)
    {
        for (int z = low; z <= high; z++)
            for (int y = south; y <= north; y++)
                for (int x = west; x <= east; x++)
                {
                    var block = new BlockAt(x, y, z);
                    if (Holds(block.West, block.South, z) || Holds(block.East, block.North, z) || Holds(block.West, block.North, z) || Holds(block.East, block.South, z))
                        yield return block;
                }
    }

    /// <summary>Whether something stands in the block: one of nothing but open space needs no light, whatever shines there.</summary>
    bool Stands(BlockAt block) => true;

    /// <summary>The next level under a tile of level <paramref name="z"/> that may have something there; 0 when there is none. Off multi-z maps there is none.</summary>
    int NextUnder(int x, int y, int z) => 0;

    /// <summary>tg's <c>IS_OPAQUE_TURF</c> (replicated as <c>CellFlags.Opaque</c>).</summary>
    bool IsOpaque(int x, int y, int z);

    /// <summary>
    /// Whether the cell's turf is a closed one (a wall), whose own faces stop the light. An opaque cell that is not one is opaque by a thing in it (plastic
    /// flaps, a shut curtain, smoke), which <see cref="DoorCellLight"/> closes as it closes a door. The default takes every opaque cell for a wall.
    /// </summary>
    bool IsWallTurf(int x, int y, int z) => IsOpaque(x, y, z);

    /// <summary>The cell's area base light (<c>base_lighting_color</c> as 0xRRGGBB in the high bytes and <c>base_lighting_alpha</c> in the low byte, <see cref="Anomaly.Protocol.BaseLight"/>), 0 for none.</summary>
    uint BaseLight(int x, int y, int z);

    /// <summary>Whether the cell's turf is a <c>/turf/open/space</c> type: the base light is not applied there (DV22).</summary>
    bool IsSpaceTurf(int x, int y, int z);

    /// <summary>Whether the tile shines with the light of the stars (<see cref="LightPages.Star"/>), as tg's space turfs beside the station do.</summary>
    bool IsStarlit(int x, int y, int z) => false;

    /// <summary>D288: what is between the tile and the sky: the light of space (<see cref="SkyLight"/>) reaches it through nothing or glass. Without ceilings, a space turf has the sky.</summary>
    Sky SkyOver(int x, int y, int z) => !IsOpaque(x, y, z) && IsSpaceTurf(x, y, z) ? Sky.Open : Sky.None;

    /// <summary>D325: whether the cell is open space over the level below with nothing between (a room two levels high): its air is that room's.</summary>
    bool OpensBelow(int x, int y, int z) => false;

    /// <summary>Whether one sees through the floor of the cell to the level below: it opens there, or there is only glass between.</summary>
    bool ShowsBelow(int x, int y, int z) => OpensBelow(x, y, z);
}
