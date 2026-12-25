namespace Anomaly.Client.Shared;

/// <summary>
/// DEVIATION(DV1743): how high over the floor the small creatures that fly in tg (<c>/datum/element/simple_flying</c>) are drawn. tg's top-down map has
/// no height, so a bee is drawn on its tile; in 3D it crawled along the floor. Only the picture (with its shadow, its name and where it is clicked)
/// is raised: the creature is on its tile as in tg. A dead or resting one lies on the floor, a perched parrot sits.
/// Engine-free: compiled into the tests too.
/// </summary>
public static class FlyerHeights
{
    /// <summary>The space kept between a flyer's top and a room's ceiling, metres.</summary>
    public const float UnderCeiling = 0.1f;

    /// <summary>How fast a flyer rises and comes down (taking off, a parrot perching), metres a second.</summary>
    public const float ClimbSpeed = 2f;

    // the flyers no larger than a tile; the large ones (the megafauna, the space dragon, the constructs) stand as they are drawn
    private static readonly (string Path, float Metres)[] Flyers =
    [
        ("/mob/living/basic/bee", 1.1f),
        ("/mob/living/basic/butterfly", 1.1f),
        ("/mob/living/basic/parrot", 1.2f),
        ("/mob/living/basic/bat", 1.2f),
        ("/mob/living/basic/viscerator", 1.1f),
        ("/mob/living/basic/lightgeist", 1f),
        ("/mob/living/basic/blob_minion/spore", 0.7f),
        ("/mob/living/basic/hivelord_brood", 0.7f),
        ("/mob/living/basic/mining/legion_brood", 0.7f),
        ("/mob/living/basic/eyeball", 0.6f),
        ("/mob/living/basic/carp", 0.5f),
        ("/mob/living/basic/heretic_summon/fire_shark", 0.5f),
        ("/mob/living/basic/mining/watcher", 0.4f),
        ("/mob/living/basic/mining/ice_demon", 0.3f),
        ("/mob/living/basic/ghost", 0.3f),
        ("/mob/living/basic/shade", 0.3f),
    ];

    /// <summary>
    /// The height of the lowest drawn pixel over the floor, metres, of a creature of <paramref name="typePath"/> drawn as <paramref name="iconState"/>
    /// whose picture is <paramref name="pictureMetres"/> tall; 0 for one that does not fly now.
    /// </summary>
    public static float Of(string typePath, string iconState, float pictureMetres)
    {
        if (typePath == null || iconState == "parrot_sit")
            return 0f;
        foreach ((string path, float metres) in Flyers)
            if (typePath.StartsWith(path, StringComparison.Ordinal) && (typePath.Length == path.Length || typePath[path.Length] == '/'))
                return Math.Clamp(WorldScale.WallHeight - UnderCeiling - pictureMetres, 0f, metres);
        return 0f;
    }
}
