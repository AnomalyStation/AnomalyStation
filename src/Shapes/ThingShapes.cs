using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Numerics;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;

namespace Anomaly.Shapes;

/// <summary>How a thing is drawn, which says where its shape comes from.</summary>
public enum DrawnAs : byte
{
    /// <summary>tg's flat picture, or nothing at all.</summary>
    Picture,

    /// <summary>A shaped piece: a window, a door, a table.</summary>
    Piece,

    /// <summary>A 3D model.</summary>
    Model,
}

/// <summary>
/// The hit shape of a thing: the solid boxes the crosshair, shots, blows and hands meet (docs/ai/specs/real-3d.md, section 5.1). A shaped piece (a window, a door,
/// a table) has the boxes it is drawn as, a thing with a 3D model the boxes of its model. One drawn as a flat picture has none here.
/// </summary>
public static class ThingShapes
{
    private static readonly Lazy<ModelCatalog> Embedded = new(() => ModelCatalog.Parse(Read("Anomaly.Shapes.models.json")));

    /// <summary>The catalog built into the library, the one the shape table was made from.</summary>
    public static ModelCatalog Catalog => Embedded.Value;

    private static readonly ConcurrentDictionary<(Placed Piece, bool Open, bool Windowed, bool? SpansNorth), PartBoxes> Pieces = new();

    /// <summary>
    /// Adds the solid parts of a thing, in its level's frame, and says how it is drawn; one drawn as a flat picture has none. <paramref name="solid"/>: its tile lets
    /// nobody through, which tells whether a door is shut whose picture does not say so.
    /// </summary>
    public static DrawnAs Hit(in PlanEntity e, ThingLook look, bool solid, PlanProbe probe, ModelPose.Surroundings around, List<ShapePart> into)
    {
        if (!ChunkPlanner.TryPlace(e, probe, out Placed placed))
            return DrawnAs.Picture;
        ModelEntry model = ModelOf(look);
        if (placed.Kind == PlacedKind.Piece && !(model != null && ByModel(placed)))
        {
            bool windowed = probe.IsFullWindow?.Invoke(e.X, e.Y, e.Z) == true;
            PartBoxes boxes = Pieces.GetOrAdd((placed with { EntityId = 0, X = 0, Y = 0, Z = 0, Dir = PieceBoxes.IsCorner(placed) ? placed.Dir : (byte)0, Appearance = default, Light = default, IconState = null, Joints = 0 },
                IsOpen(placed.Shape, look.State, solid), windowed, model is { MultiTile: true } ? ModelRules.SpansNorth(e.Dir) : null), PieceOf);
            if (boxes.Boxes.Length > 0)
                into.Add(new ShapePart(boxes, Matrix4x4.CreateTranslation((e.X - 0.5f) * TileSpace.TileSize, 0f, -(e.Y - 0.5f) * TileSpace.TileSize)));
            return DrawnAs.Piece;
        }
        if (model == null || !ModelPose.Drawn(model, placed, around.LevelAbove(e.Z)))
            return DrawnAs.Picture;
        ModelPose.Parts(model, e, placed, look, ModelPose.BaseOf(placed), around, ShapeTable.Default, into);
        return placed.Kind == PlacedKind.Piece && placed.Shape == RenderKind.Table && !e.Flipped ? DrawnAs.Piece : DrawnAs.Model;
    }

    /// <summary>
    /// Whether a thing with a model is met where its model is: every one but the shaped pieces, whose boxes know what is open and what is glass. Of those a lamp is, and a
    /// table: its top and each of its legs, or the board on its edge once it is flipped over.
    /// </summary>
    public static bool ByModel(in Placed placed) => placed.Kind != PlacedKind.Piece || placed.Shape is RenderKind.LightFixture or RenderKind.Table;

    private static readonly PartBoxes TableBoxes = PieceOf((new Placed { Kind = PlacedKind.Piece, Shape = RenderKind.Table }, false, false, null));

    /// <summary>
    /// A standing table with the room under its top: bodies walk against it and stand on it, and what is thrown comes down on it or before it, since whatever lies on a table's
    /// tile lies on the table.
    /// </summary>
    public static ShapePart TableBlock(int x, int y) => new(TableBoxes, Matrix4x4.CreateTranslation((x - 0.5f) * TileSpace.TileSize, 0f, -(y - 0.5f) * TileSpace.TileSize));

    private static readonly ConcurrentDictionary<(string Icon, string State), ModelEntry[]> Drawing = new();

    /// <summary>The model that draws a thing (<see cref="ModelCatalog.Find"/>, without asking every entry each time); null for a flat picture.</summary>
    public static ModelEntry ModelOf(ThingLook look)
    {
        if (look.ModelIcon is not { } icon || icon.StartsWith("iconops:", StringComparison.Ordinal)) // (a picture put together while the game runs has no model)
            return null;
        ModelEntry[] entries = Drawing.GetOrAdd((icon, look.State), key => Catalog.Entries.Where(m => m.Draws(key.Icon, key.State)).ToArray());
        return Array.Find(entries, m => m.NeedsOverlays && m.HasOverlays(look.OverlayStates)) ?? Array.Find(entries, m => !m.NeedsOverlays);
    }

    // A door's own picture says whether it is shut (open shutters behind a window are open although nobody walks through their tile), else its tile does.
    private static bool IsOpen(RenderKind shape, string state, bool solid) => shape switch
    {
        RenderKind.Firelock when state != null => ModelRules.SlidesOpen(state),
        RenderKind.Windoor => !DoorAnimation.WindoorShut(state),
        _ => !(DoorAnimation.OwnSolid(state) ?? solid),
    };

    private static PartBoxes PieceOf((Placed Piece, bool Open, bool Windowed, bool? SpansNorth) key)
    {
        double wall = WorldScale.WallHeight;
        IEnumerable<PieceBox> boxes = key.Piece.Shape switch
        {
            _ when key.SpansNorth is { } north => PieceBoxes.TwoTileDoor(wall, key.Open, north),
            RenderKind.LightFixture => [PieceBoxes.Lamp(key.Piece, WorldGeometry.LampHalfWidth, WorldGeometry.LampHalfHeight)],
            RenderKind.Airlock or RenderKind.PodDoor or RenderKind.Firelock or RenderKind.DoorAssembly or RenderKind.Curtain when key.Windowed => PieceBoxes.AcrossGlass(key.Piece, wall, key.Open),
            _ => PieceBoxes.For(key.Piece, wall, key.Open, standalone: !key.Windowed, blocks: true),
        };
        return new PartBoxes(boxes.Select(b => new ShapeBox(Units(b.MinEast), Units(b.MinUp), Units(-b.MaxNorth), Units(b.MaxEast), Units(b.MaxUp), Units(-b.MinNorth))).ToArray());
    }

    private static int Units(double metres) => (int)Math.Round(metres * ShapeBox.UnitsPerMetre);

    internal static string Read(string resource)
    {
        using Stream stream = typeof(ThingShapes).Assembly.GetManifestResourceStream(resource);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
