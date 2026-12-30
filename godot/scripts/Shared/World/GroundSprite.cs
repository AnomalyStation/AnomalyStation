using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared.World;

internal enum GroundMotion { None, Slide, Flight }

// DEVIATION(DV1103): these pictures lie on their support with a shallow edge, even before the first move.
// Bulky: too thick for a pile of loose things (GroundSettling), it lies on its support by itself.
internal readonly record struct GroundSprite(float Depth, bool OnFloor = false, bool Bulky = false)
{
    /// <summary>What slides into a closing morgue or crematorium (morgue.dm animate_slide_in): the tray is its model, a body or a bag lies on it.</summary>
    public const string MorgueContentType = ChunkPlanner.MorgueContentType;

    // Metres. The card's screen and the vine's growth stages change the picture, not the type.
    // The triage stacks and natural paper bundle also descend from paper_bin but use different art.
    public static GroundSprite For(string typePath) => typePath switch
    {
        "/obj/structure/spacevine" => new(0.056f, OnFloor: true),
        MorgueContentType => new(0.25f, Bulky: true),
        "/obj/item/pai_card" => new(0.018f),
        "/obj/item/paper_bin" or "/obj/item/paper_bin/construction" or "/obj/item/paper_bin/carbon" => new(0.065f),
        "/obj/item/clipboard" => new(0.013f),
        "/obj/item/newspaper" => new(0.005f),
        string p when PropKinds.Is(p, "/obj/item/folder") && !PropKinds.Is(p, "/obj/item/folder/biscuit") => new(0.006f),
        string p when PropKinds.Is(p, "/obj/item/paper") && IsSheet(p) => new(0.003f),
        string p when PropKinds.Is(p, "/obj/structure/closet/body_bag") => new(0.25f, Bulky: true),
        string p when PropKinds.Is(p, "/obj/item/disk") => new(0.012f),
        string p when PropKinds.Is(p, "/obj/item/circuitboard") => new(0.016f),
        string p when PropKinds.Is(p, "/obj/item/card/id") => new(0.004f),
        _ => default,
    };

    // Some paper descendants show scrolls, paintings, crumpled scraps, a photograph or a playing card.
    private static bool IsSheet(string path)
        => !PropKinds.Is(path, "/obj/item/paper/crumpled")
            && !PropKinds.Is(path, "/obj/item/paper/pamphlet/ruin/originalcontent")
            && path is not ("/obj/item/paper/holy_writ" or "/obj/item/paper/fluff/ruins/tram_syndicate/blueprints"
                or "/obj/item/paper/ruins/derelict_sulaco/birthday" or "/obj/item/paper/valentine");

    // FlightSeam also sends a horizontal slide as an arc. Only slides change their speed evenly. A level throw in
    // zero gravity still counts as airborne, even after the latest snapshot has cleared the thrown flag.
    private static bool Airborne(in FlightArc arc)
        => arc.IsMoving && (arc.RampTicks <= 0f || arc.VLift != 0f || arc.Gravity != 0f);

    // The latest segment can be a rest point while PoseSource still draws the arc that preceded it.
    public GroundMotion Motion(ReplicaEntity entity, double renderTick)
    {
        if (Depth == 0f)
            return GroundMotion.None;
        FlightArc latest = entity.State.Flight, drawn = entity.FlightAt(renderTick);
        if (entity.IsThrown || Airborne(latest) || Airborne(drawn))
            return GroundMotion.Flight;
        return latest.IsMoving || drawn.IsMoving ? GroundMotion.Slide : GroundMotion.None;
    }

    private const float Slack = 1f; // tile pixels

    /// <summary>Whether something is as high over the floor (tile pixels) as a table's top.</summary>
    public static bool IsTableHigh(float lift) => MathF.Abs(lift - WorldGeometry.TableTop * FlightArc.PixelsPerTile / TileSpace.LevelHeight) <= Slack;

    // DV1103: loose pictures follow the table under their drawn position through a pull, glide or release.
    // Only an ordinary rest point may replace that position with the fixed location of a shelf slot.
    public bool CanUseSupport(in EntityState state, bool atCentre, GroundMotion motion, out bool allowSlot)
    {
        // without gravity a thing floats at any height, also under a table's top: then it lies on nothing
        if (state.Flight.Lift0 > Slack && !IsTableHigh(state.Flight.Lift0))
            return allowSlot = false;
        allowSlot = motion == GroundMotion.None && (atCentre || !state.Flight.IsNone && !state.Flight.IsMoving);
        return allowSlot || motion != GroundMotion.Flight && Depth > 0f && !OnFloor && RiderPose.MountId(state) == 0;
    }

    // Protocol 116 also puts the puller in Mount. Only a buckled rider is attached to that host.
    public float RestingDepth(WorldLookMode mode, bool visual, bool onSlot, bool inFlight, in EntityState state = default)
        => visual || onSlot || inFlight || mode == WorldLookMode.Billboard || RiderPose.MountId(state) != 0 ? 0f : Depth;
}
