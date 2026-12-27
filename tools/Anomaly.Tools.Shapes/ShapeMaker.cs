using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Numerics;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.Models;
using Anomaly.Shapes;

namespace Anomaly.Tools.Shapes;

/// <summary>
/// Reads the models and writes the table of their solid boxes. The parts of a model that always stand together share one shape, which the table gives to the first of
/// them; a leaf that opens has its own, and so has a part drawn only for some looks, unless it lies on the rest (a lamp, a screen, a sticker).
/// </summary>
public static class ShapeMaker
{
    private const string Header = "# The solid boxes of every model part, in 1/128 m: made by tools/Anomaly.Tools.Shapes, read by src/Shapes/ShapeTable.cs. Do not edit.\n";

    /// <summary>What lies this near the shape without it, in sprite pixels, adds nothing to it.</summary>
    private const int Near = 2;

    // A part as it stands at rest: its surfaces in the model's frame.
    private sealed record Part(string Name, ModelPart Spec, List<Surface> Surfaces, Vector3 Pivot);

    // How a group of parts moves together when the thing opens or the sun goes round; the default one stays where it is.
    private readonly record struct Motion(Vector3 Pivot, Vector3 Axis, float Degrees, Vector3 Move, Vector3 Scale, bool Turns);

    /// <summary>The table for the catalog and the models in <paramref name="folder"/> (godot/assets/models), sorted by model and part.</summary>
    public static string MakeTable(string folder)
    {
        ModelCatalog catalog = ModelCatalog.Parse(File.ReadAllText(Path.Combine(folder, "models.json")));
        var files = new ConcurrentDictionary<string, Lazy<ModelFile>>();
        ModelFile Open(string name) => files.GetOrAdd(name, f => new Lazy<ModelFile>(() => new ModelFile(GlbFile.Read(File.ReadAllBytes(Path.Combine(folder, f)))))).Value;
        return Header + string.Concat(catalog.Entries.Where(e => !e.Hidden && e.Rule != ModelRule.Airlock) // (a door is a shaped piece: PieceBoxes)
            .AsParallel()
            .SelectMany(e => Lines(e, Open).Select(l => (e.Id, l.Name, l.Line)))
            .OrderBy(p => p.Id, StringComparer.Ordinal).ThenBy(p => p.Name, StringComparer.Ordinal)
            .Select(p => p.Line + "\n"));
    }

    private static List<(string Name, string Line)> Lines(ModelEntry entry, Func<string, ModelFile> open)
    {
        var lines = new List<(string, string)>();
        var shape = new List<ShapeBox>(); // everything that always stands there, at rest
        var alone = new List<Part>();
        var together = new List<(Motion Motion, List<Part> Parts)>();
        bool? filled = null;
        foreach ((string name, ModelPart spec) in entry.Parts)
        {
            if (spec.Passable || Read(entry, name, spec, open(spec.File)) is not { } part)
                continue;
            if (!Always(entry, name, spec))
                alone.Add(part);
            else if (together.Find(g => g.Motion == MotionOf(entry, part)).Parts is { } others)
                others.Add(part);
            else
                together.Add((MotionOf(entry, part), [part]));
        }
        List<Surface> every = ModelPose.IsContainer(entry) ? [] : together.SelectMany(g => g.Parts).Concat(alone).SelectMany(p => p.Surfaces).ToList();
        foreach ((_, List<Part> parts) in together)
            Add(parts.Find(p => !p.Spec.Pivot) ?? parts[0], parts);
        foreach (Part part in alone)
            Add(part, [part]);
        return lines;

        void Add(Part bearer, List<Part> parts)
        {
            filled ??= entry.Rule == ModelRule.Smooth4 && IsFull(entry, open);
            List<Surface> surfaces = parts.SelectMany(p => p.Surfaces).ToList();
            bool extra = alone.Contains(bearer);
            if (extra && shape.Count > 0 && BoxMaker.Cells(surfaces, BoxMaker.PixelUnits).All(c => shape.Any(s => BoxMaker.IsNear(c, s, Near))))
                return;
            (List<ShapeBox> boxes, int pixels) = BoxMaker.Make(surfaces, filled.Value, extra ? null : every);
            if (boxes.Count == 0)
                return;
            if (!extra)
                shape.AddRange(boxes);
            lines.Add((bearer.Name, ShapeTable.Line(entry.Id, bearer.Name, pixels, bearer.Pivot, boxes)));
        }
    }

    // Whether a kit's module that stands alone, closed on every side, fills most of the space it takes: a tank or sandbags, not a table.
    private static bool IsFull(ModelEntry entry, Func<string, ModelFile> open)
    {
        if (!entry.Parts.TryGetValue("single", out ModelPart spec) || Read(entry, "single", spec, open(spec.File)) is not { } single)
            return false;
        HashSet<(int X, int Y, int Z)> cells = BoxMaker.Cells(single.Surfaces, BoxMaker.PixelUnits);
        return cells.Count * 2 > (cells.Max(c => c.X) + 1 - cells.Min(c => c.X)) * (cells.Max(c => c.Y) + 1) * (cells.Max(c => c.Z) + 1 - cells.Min(c => c.Z));
    }

    // Whether a part is drawn for every look of the thing, and turned with the others.
    private static bool Always(ModelEntry entry, string name, ModelPart spec)
        => entry.Rule is not (ModelRule.Smooth4 or ModelRule.Dir4 or ModelRule.Dir8) // (one part of several stands there)
           && spec is { Turn: 0f, Deck: null, OverlayPixelW: null, AnimFrame: < 0, BlinkOn: 0f } && spec.Flick?.Shown != true
           && spec.Overlays.Length + spec.AllOverlays.Length + spec.ExceptOverlays.Length + spec.States.Length + spec.ExceptStates.Length + spec.Dirs.Length == 0
           && !(entry.Rule == ModelRule.Console && entry.Texture != ModelTexture.Model && name is ModelRules.Screen or ModelRules.Keyboard);

    private static Motion MotionOf(ModelEntry entry, Part part)
    {
        bool head = entry.Rule == ModelRule.Sun && part.Name.StartsWith(ModelRules.SunHead, StringComparison.Ordinal);
        ModelPart spec = part.Spec;
        bool opens = spec.Pivot && (entry.Rule is ModelRule.Closet or ModelRule.Sun || spec.Degrees != 0f || spec.Move != default || spec.OpenScale != Vector3.One);
        return new Motion(opens ? part.Pivot : default, opens ? spec.Axis : default, opens ? spec.Degrees : 0f, spec.Move, spec.OpenScale, head);
    }

    // The part's surfaces about its pivot, as its mesh is built; null for a part with nothing solid (a glow).
    private static Part Read(ModelEntry entry, string name, ModelPart part, ModelFile file)
    {
        var surfaces = new List<Surface>();
        Vector3 pivot = Vector3.Zero;
        foreach (int material in ModelMesh.MaterialsOf(file.Model, part))
        {
            if (material >= 0 && ModelLightLayers.Is(file.Model.Materials[material].Name))
                continue;
            ModelMeshData mesh = ModelMesh.Build(file.Model, entry, part, TileSpace.TileSize, WorldScale.DefaultWallHeight, WorldScale.TableTop, material);
            int image = material >= 0 && entry.Image == null && !part.Opaque ? file.Model.Materials[material].Image : -1;
            pivot = mesh.Pivot;
            if (mesh.Indices.Length > 0)
                surfaces.Add(new Surface(Array.ConvertAll(mesh.Positions, p => p + mesh.Pivot), mesh.Indices, mesh.Uvs, image >= 0 ? file.ClearPictures[image].Value : null));
        }
        return surfaces.Count == 0 ? null : new Part(name, part, surfaces, pivot);
    }

    // A model file and those of its pictures that have clear pixels (null for one that has none).
    private sealed class ModelFile(GlbFile model)
    {
        public GlbFile Model { get; } = model;

        public Lazy<Raster>[] ClearPictures { get; } = model.Images.Select(png => new Lazy<Raster>(() => png != null && PngDecoder.Decode(png) is var image && HasClear(image) ? image : null)).ToArray();

        private static bool HasClear(Raster image)
        {
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (BoxMaker.Alpha(image, x, y) < BoxMaker.Seen)
                        return true;
            return false;
        }
    }
}
