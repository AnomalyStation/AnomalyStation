using System.Linq;
using System.Numerics;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;

namespace Anomaly.Shapes;

/// <summary>
/// Where the parts of a thing's model stand when nothing moves: which parts it draws, its origin on the level, and each part's turn, hinge and tilt. The client
/// draws a model from <see cref="Origin"/> and adds what is on its way (a swinging door, a turning panel); the hit shape is the pose at rest.
/// </summary>
public static class ModelPose
{
    /// <summary>What a pose asks about the levels around the thing.</summary>
    public sealed class Surroundings
    {
        /// <summary>A level stands on this one: without it a flight of stairs is tg's flat picture.</summary>
        public Func<int, bool> LevelAbove { get; init; } = _ => false;

        /// <summary>The cell is open to the one over it (the gateway grows up to three levels high).</summary>
        public Func<int, int, int, bool> OpenAbove { get; init; } = (_, _, _) => false;

        /// <summary>Another thing of the model stands on the same tile so many levels up (the multi-deck pipe hubs).</summary>
        public Func<PlanEntity, ModelEntry, int, bool> DeckLinked { get; init; } = (_, _, _) => false;

        /// <summary>The tilt in degrees of a solar panel's (true) or a tracker's head at an azimuth, by the thing's id.</summary>
        public Func<long, float, bool, float> SunTilt { get; init; } = (_, _, _) => 90f - ModelRules.SunElevationDegrees;
    }

    /// <summary>A wall model on a table lies on its back there.</summary>
    public static bool OnDesk(ModelEntry model, in Placed placed)
        => model.Rule == ModelRule.Wall && placed.Kind == PlacedKind.Resting && placed.Height > 0f && !model.Parts.Values.Any(p => p.Pivot);

    /// <summary>Whether the thing is drawn by its model where the plan placed it, or keeps tg's picture.</summary>
    public static bool Drawn(ModelEntry model, in Placed placed, bool levelAbove)
    {
        // Stairs with no level above them lead nowhere: tg's flat picture on the floor, not a flight.
        if (model.RestOnRamp && !levelAbove)
            return false;
        // A wall decal is drawn by a wall model only.
        if (placed.Kind == PlacedKind.WallDecal && model.Rule != ModelRule.Wall)
            return false;
        // A wall model's offset reaches for a wall: off any wall it would hang in the air.
        return model.Rule != ModelRule.Wall || placed.Kind is not (PlacedKind.Billboard or PlacedKind.Resting or PlacedKind.FloorDecal) || OnDesk(model, placed);
    }

    /// <summary>The face a model is turned by. A wall model in the wall's own cell stands on the open tile before its face, so the wall is the other way.</summary>
    public static byte FaceOf(ModelEntry model, in Placed placed, byte dir)
        => model.Rule is ModelRule.Closet or ModelRule.Crate ? WallMounts.IsCardinal(dir) ? dir : ByondDirConst.South
            : placed.InWall ? WallMounts.Opposite(placed.Face) : placed.Face;

    /// <summary>
    /// The origin of a model turned by <paramref name="yaw"/>: the place its thing was put (metres east, up from the level's floor, south), moved to its mount on
    /// the wall, by the catalog's offset in the model's own frame, and to the middle of the tiles a bigger thing covers.
    /// </summary>
    public static Vector3 Origin(ModelEntry model, in Placed placed, Vector3 at, float yaw, float scale = 1f)
    {
        if (model.Rule == ModelRule.Wall && placed.Kind is PlacedKind.Piece or PlacedKind.WallDecal)
            at += new Vector3(0f, placed.Height, 0f)
                  + (placed.Face is ByondDirConst.North or ByondDirConst.South ? new Vector3(placed.OffsetX, 0f, 0f) : new Vector3(0f, 0f, -placed.OffsetX));
        if (!OnDesk(model, placed))
            at += Vector3.Transform(model.OffsetOn(placed.Kind == PlacedKind.Resting && placed.Height > 0f), Matrix4x4.CreateRotationY(yaw)) * scale;
        return at + new Vector3((model.SpanWidth - 1) * TileSpace.TileSize / 2f, 0f, -(model.SpanHeight - 1) * TileSpace.TileSize / 2f);
    }

    /// <summary>
    /// The solid parts of the model that draws a thing, at rest, in the level's frame. <paramref name="at"/> is the point its thing was put at (<see cref="BaseOf"/>).
    /// Nothing for a model another thing's model draws.
    /// </summary>
    public static void Parts(ModelEntry model, in PlanEntity e, in Placed placed, ThingLook look, Vector3 at, Surroundings around, ShapeTable table, List<ShapePart> into)
    {
        if (model.Hidden)
            return;
        float azimuth = model.Rule == ModelRule.Sun ? SunAzimuth(model, look) : 0f;
        ModelPlacement[] placements = ModelRules.Choose(model, look.State, e.Dir, FaceOf(model, placed, e.Dir), azimuth);
        float yaw = placements[0].Yaw;
        if (model.Rule == ModelRule.Closet) // a cabinet has more leaves than the rule names
            placements = model.Parts.Keys.Select(p => new ModelPlacement(p, yaw)).ToArray();
        float scale = 1f;
        if (model.Id == "gateway")
        {
            at += new Vector3(ModelMesh.GatewayShift(look.PixelX), 0f, -ModelMesh.GatewayShift(look.PixelY));
            scale = ModelMesh.GatewayScale(at.X, -at.Z, e.Z, placed.Height, yaw, WorldScale.WallHeight, around.OpenAbove);
        }
        Vector3 origin = Origin(model, placed, at, yaw, scale);
        float open = IsOpen(model, look) ? 1f : 0f;
        float lying = QuarterTurn(look.Transform);
        if (open == 0f && lying == 0f && IsContainer(model) && table.Whole(model.Id) is { } whole)
        {
            into.Add(new ShapePart(whole, Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(origin)));
            return;
        }
        PartBoxes body = null;
        foreach (ModelPlacement placement in placements)
        {
            if (!model.Parts.TryGetValue(placement.Part, out ModelPart spec) || !Shown(model, spec, placement.Part, e, look, around)
                || table.Find(model.Id, placement.Part) is not { } boxes)
                continue;
            body ??= boxes;
            Matrix4x4 turned = Matrix4x4.CreateRotationY(placement.Yaw), place;
            if (OnDesk(model, placed))
                place = Resting(Matrix4x4.CreateRotationX(-MathF.PI / 2f) * turned, body, origin, 0.002f - body.Min.Z);
            else if (lying != 0f)
                place = Lying(turned, body, origin, lying);
            else if (model.Rule == ModelRule.Sun && spec.Pivot)
                place = Matrix4x4.CreateRotationX(around.SunTilt(e.Id, azimuth, IsPanel(model)) * MathF.PI / 180f)
                        * Matrix4x4.CreateTranslation(boxes.Pivot + (IsPanel(model) ? new Vector3(0f, SolarPanelLift, 0f) : Vector3.Zero))
                        * turned * Matrix4x4.CreateTranslation(origin);
            else if (spec.Pivot)
                place = Hinge(model, spec, boxes.Pivot, open) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(origin);
            else
                place = Matrix4x4.CreateScale(scale) * turned * Matrix4x4.CreateTranslation(origin);
            into.Add(new ShapePart(boxes, place));
        }
    }

    /// <summary>How much higher a solar panel's head stands than its model has it, so that its pedestal does not show under it when it is tilted down (metres).</summary>
    public const float SolarPanelLift = 0.12f;

    /// <summary>Where a thing's model is put before its own offsets: its tile's middle, or for a picture that stands there the spot it stands on.</summary>
    public static Vector3 BaseOf(in Placed placed)
    {
        (int x, int y) = (placed.X, placed.Y);
        if (placed.Kind == PlacedKind.WallDecal && placed.InWall)
        {
            (int dx, int dy) = WallMounts.Step(placed.Face);
            (x, y) = (x + dx, y + dy);
        }
        var middle = new Vector3((x - 0.5f) * TileSpace.TileSize, 0f, -(y - 0.5f) * TileSpace.TileSize);
        return placed.Kind is PlacedKind.Billboard or PlacedKind.Resting or PlacedKind.FloorDecal ? middle + new Vector3(placed.OffsetX, placed.Height, -placed.OffsetY) : middle;
    }

    // Whether the part is drawn for this look: its overlays, states and facings, its decks, and a console's screen and keyboard, which are tg's overlays.
    private static bool Shown(ModelEntry model, ModelPart spec, string name, in PlanEntity e, ThingLook look, Surroundings around)
    {
        if (model.Rule is ModelRule.Closet or ModelRule.Crate)
            return true;
        if (model.Rule == ModelRule.Console && model.Texture != ModelTexture.Model)
        {
            bool Has(bool keyboard) => look.Overlays.Any(o => o.Icon == look.Icon && !string.IsNullOrEmpty(o.State) && o.State.Contains("_key", StringComparison.Ordinal) == keyboard);
            return name switch { ModelRules.Screen => Has(false), ModelRules.Keyboard => Has(true), _ => true };
        }
        PlanEntity thing = e;
        return spec.DrawnWith(look.OverlayStates) && spec.ShownIn(look.State) && spec.ShownFacing(e.Dir) && spec.Flick?.Shown != true && spec.AnimFrame <= 0 // (the first of its frames)
            && (spec.Deck == null || spec.ShownOnDeck(around.DeckLinked(thing, model, 1), around.DeckLinked(thing, model, -1)))
            && (spec.OverlayPixelW is not { } slot || look.Overlays.Any(o => o.PixelW == slot && spec.Overlays.Contains(o.State)));
    }

    /// <summary>A locker or a crate: shut, it is one box to a shot (<see cref="ShapeTable.Whole"/>); open, one sees and shoots into it.</summary>
    public static bool IsContainer(ModelEntry model) => model.Rule is ModelRule.Closet or ModelRule.Crate;

    /// <summary>Whether a closet, a crate or a thing with a hinged part stands open.</summary>
    public static bool IsOpen(ModelEntry model, ThingLook look) => model.Rule == ModelRule.Closet
        ? ClosetLook.Open(look.OverlayStates, out _) == true
        : CrateLook.Open(model, look.State, look.OverlayStates);

    // A door or a lid about its hinge, open (1) or shut (0).
    private static Matrix4x4 Hinge(ModelEntry model, ModelPart spec, Vector3 pivot, float open)
    {
        bool own = spec.Degrees != 0f || model.Rule != ModelRule.Closet; // a closet's door with no hinge of its own swings by the entry's
        (Vector3 axis, float degrees) = own ? (spec.Axis, spec.Degrees) : (Vector3.UnitY, model.OpenDegrees);
        (float sx, float sy) = ModelMesh.Scale(model, TileSpace.TileSize, WorldScale.WallHeight, WorldScale.TableTop);
        return Matrix4x4.CreateScale(Vector3.Lerp(Vector3.One, spec.OpenScale, open))
               * Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(axis), degrees * open * MathF.PI / 180f)
               * Matrix4x4.CreateTranslation(pivot + spec.Move * new Vector3(sx, sy, sx) * open);
    }

    private static bool IsPanel(ModelEntry model) => model.Azimuth == "solar_panel_";

    /// <summary>The azimuth a panel or a tracker is turned to: tg turns the glass and the dish, overlays of the thing, by a transform.</summary>
    private static float SunAzimuth(ModelEntry model, ThingLook look)
    {
        foreach (OverlayLook overlay in look.Overlays)
            if (overlay.Transform is { Length: 6 } t && (overlay.State ?? string.Empty).StartsWith(model.Azimuth ?? string.Empty, StringComparison.Ordinal))
                return ModelRules.AzimuthOf(t[0], t[1]);
        return 0f;
    }

    /// <summary>The way a thing tg turned by a quarter lies (a vending machine tipped over): 1 with its top to the east, -1 to the west, 0 upright.</summary>
    public static float QuarterTurn(float[] transform)
        => transform is { Length: 6 } t && MathF.Abs(t[0]) < 0.01f && MathF.Abs(MathF.Abs(t[1]) - 1f) < 0.01f ? MathF.Sign(t[1]) : 0f;

    // The model fallen about the north-south axis, its middle over the tile's and its new underside on the floor.
    private static Matrix4x4 Lying(Matrix4x4 upright, PartBoxes body, Vector3 origin, float turn)
    {
        Vector3 size = body.Max - body.Min, middle = Vector3.Transform((body.Min + body.Max) / 2f, upright);
        float halfWide = (MathF.Abs(upright.M11) * size.X + MathF.Abs(upright.M31) * size.Z) / 2f;
        Matrix4x4 fallen = upright * Matrix4x4.CreateRotationZ(-turn * MathF.PI / 2f);
        return fallen * Matrix4x4.CreateTranslation(origin + new Vector3(middle.X, halfWide, middle.Z) - Vector3.Transform((body.Min + body.Max) / 2f, fallen));
    }

    // The model on its back at a height, its middle over the spot.
    private static Matrix4x4 Resting(Matrix4x4 turned, PartBoxes body, Vector3 origin, float height)
    {
        Vector3 middle = Vector3.Transform((body.Min + body.Max) / 2f, turned);
        return turned * Matrix4x4.CreateTranslation(origin + new Vector3(-middle.X, height, -middle.Z));
    }
}
