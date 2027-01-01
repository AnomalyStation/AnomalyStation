namespace Anomaly.Client.Shared.World;

/// <summary>
/// The client's static-versus-moving rule (docs/ai/specs/m3-ownership.md; apps.md 2.10): an entity is a static prop, drawn in its chunk's
/// batched MultiMesh, when it is not a mob, has no <c>Pos</c> (no capsule) and has received no X, Y or Z change since it spawned; the
/// first position change takes it out of the batch for good, as a node of the entity layer. Mobs are always nodes, and so are tg's
/// hotspots (M4b slice 3: a burning tile is drawn as flames, D18, never as its flat sprite).
/// </summary>
public static class StaticPropRule
{
    /// <summary>tg's hotspot type (LINDA_fire.dm): the entity layer draws its flames.</summary>
    public const string HotspotType = "/obj/effect/hotspot";

    /// <summary>tg's explosion: the entity layer draws it as a burst of puffs (D303), never baked as a flat sprite.</summary>
    public const string BlastType = "/obj/effect/explosion";

    /// <summary>tg's particle effects (the ion trail, the water puffs, smoke): short-lived, flicked, see-through, faded near the eye.</summary>
    public const string ParticlePrefix = "/obj/effect/particle_effect";

    /// <summary>tg's point arrow and its hologram (point.dm): the entity layer stands it on the pointed point (DV232), never in the batch.</summary>
    public const string PointArrowPrefix = "/obj/effect/temp_visual/point";

    /// <summary>A mining scanner's ping (mineral_scanner.dm): stands inside the rock, so the entity layer draws it through the rock (DV250), never in the batch.</summary>
    public const string MiningPingType = "/obj/effect/temp_visual/mining_overlay";

    /// <summary>tg's foamed metal (effects_foam.dm): the entity layer draws it as a block of its own picture (DV247), never in the batch.</summary>
    public const string FoamedMetalPrefix = "/obj/structure/foamedmetal";

    /// <summary>tg's wooden barricades (deployable.dm): a block of their picture like the foamed metal (DV247).</summary>
    public const string WoodenBarricadePrefix = "/obj/structure/barricade/wooden";

    /// <summary>A holopad's hologram (hologram.dm): moves with its projector's eye from the moment it appears (DV429), never in the batch.</summary>
    public const string HologramType = "/obj/effect/overlay/holo_pad_hologram";

    /// <summary>tg's crate mimic (mimic.dm): a mob wearing a crate's icon and states, batched as the crate's model so it looks like the crates around it.</summary>
    public const string MimicCratePrefix = "/mob/living/basic/mimic/crate";

    /// <summary>The station AI and the Cybersun ruin's core (ai_defines.dm, cybersun_aicore.dm): mobs that are a cabinet standing in its place, batched as the AI core's model.</summary>
    public const string AiPrefix = "/mob/living/silicon/ai", CybersunCorePrefix = "/mob/living/basic/cybersun_ai_core";

    // A played one has a capsule as any player's mob, yet stands on its tile all the same.
    private static bool IsCore(string typePath) => typePath != null && (PropKinds.Is(typePath, AiPrefix) || PropKinds.Is(typePath, CybersunCorePrefix));

    /// <summary>
    /// tg's Nar'Sie (narsie.dm): the entity layer centres her 16-tile picture on her tile as tg does (DV49's big icons); the batch has no
    /// such rule and read her pixel_y as a ground offset, so until her first step she stood 0.9 m south of her tile, untouched by those rules.
    /// </summary>
    public const string NarsieType = "/obj/narsie";

    /// <summary>
    /// Whether an entity of this type and kind of position may be a static prop at all. A particle effect never is: it lives a second or two,
    /// flicks, blanks itself or glides away, and is drawn see-through and faded near the eye, all of which the entity layer does
    /// (the space play test, 2026-10-15: a trail particle blanked after its flick fell from the batch to a placeholder box). Nor is a shot or a
    /// shot's effect (D176, <see cref="ShotLook"/>: the entity layer draws them in 3D; a projectile spawned in the batch drew tg's sprite there
    /// for its first tile, a tracer, a muzzle flash or an impact never left it), nor any other projectile, projectile effect or beam segment (DV77, DV78),
    /// nor tg's point arrow (DV232: in the batch it stood on the pointer's own tile, where tg spawns it), nor tg's foamed metal (DV247: a block of its picture).
    /// A crate mimic is a mob that is: drawn as a billboard it gave itself away among the crates' models; so is an AI, whose body is its core.
    /// </summary>
    public static bool IsCandidate(string typePath, bool hasPos)
        // DV1103: the entity layer owns the same solid picture and hit geometry before and after a move.
        // (a morgue's sliding tray is the batch's by its model; MapRenderer.OnSpawned hands over what lies on it)
        => IsCore(typePath) || !hasPos && (GroundSprite.For(typePath).Depth == 0f || typePath == GroundSprite.MorgueContentType)
            && !(typePath != null && (typePath.StartsWith("/mob", StringComparison.Ordinal) && !typePath.StartsWith(MimicCratePrefix, StringComparison.Ordinal) || typePath == HotspotType || typePath == BlastType
            || typePath.StartsWith(ParticlePrefix, StringComparison.Ordinal) || typePath.StartsWith(PointArrowPrefix, StringComparison.Ordinal) || typePath == MiningPingType || typePath == HologramType || typePath == NarsieType || ShotLook.KindOf(typePath) != ShotKind.None
            || typePath.StartsWith(FoamedMetalPrefix, StringComparison.Ordinal) || typePath.StartsWith(WoodenBarricadePrefix, StringComparison.Ordinal)
            || typePath.StartsWith("/obj/structure/barricade/security", StringComparison.Ordinal)
            || GolfCart.IsFront(typePath) || GolfCart.IsBed(typePath) // DV1747: a body over both their tiles
            || typePath.StartsWith("/obj/projectile", StringComparison.Ordinal) || typePath.StartsWith("/obj/effect/projectile", StringComparison.Ordinal)
            || typePath.StartsWith("/obj/effect/ebeam", StringComparison.Ordinal)));

    /// <summary>
    /// Whether a thing whose look changed may keep the old one on screen until the new look's icon sheet is loaded: a <paramref name="drawn"/> one that
    /// needs the picture. One drawn <paramref name="byModel"/> takes its new model at once, but a shaped <paramref name="piece"/> reads the picture
    /// before its model is chosen: a table flipped for the first time drew nothing.
    /// </summary>
    public static bool KeepsOldLook(bool drawn, bool byModel, bool piece) => drawn && (!byModel || piece);

    /// <summary>
    /// Whether a thing built with its new look gets the one it had back: something was <paramref name="drawn"/> before, and a picture of the new look
    /// found <paramref name="noRoom"/> in the pictures' atlas, or nothing of it could be built yet as it <paramref name="waits"/> for its model's
    /// textures (it is built again when they are in). A thing that showed nothing keeps what could be built.
    /// </summary>
    public static bool TakesOldLookBack(bool drawn, bool noRoom, bool waits) => drawn && (noRoom || waits);

    /// <summary>Whether the entity left the cell it spawned in (so it is no longer static, for good).</summary>
    public static bool HasMoved((int X, int Y, int Z) spawnCell, int x, int y, int z) => spawnCell != (x, y, z);

    /// <summary>
    /// Whether a moved thing is planned anew where it now stands instead of leaving the batch: a shaped piece always (it has no
    /// node form), anything that jumped to another level or further than one tile (a shuttle's cargo, which stands still again).
    /// </summary>
    public static bool Replans(bool piece, (int X, int Y, int Z) from, int x, int y, int z)
        => piece || from.Z != z || Math.Abs(from.X - x) > 1 || Math.Abs(from.Y - y) > 1;
}
