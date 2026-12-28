using System.IO;
using System.Linq;
using System.Numerics;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;
using Anomaly.Shapes;
using Anomaly.Tools.Shapes;

namespace Anomaly.Server.Tests.Shapes;

/// <summary>The shapes library (docs/ai/specs/real-3d.md, section 5.1): its table is up to date, and a line meets a thing where the thing is drawn.</summary>
public class ShapeTests
{
    [Fact]
    public void The_table_is_made_from_the_models_as_they_are_now()
    {
        string root = RepositoryRoot();
        string made = ShapeMaker.MakeTable(Path.Combine(root, "godot", "assets", "models"));
        string kept = File.ReadAllText(Path.Combine(root, "src", "Shapes", "Generated", "ModelShapes.txt")).Replace("\r\n", "\n");
        string[] now = made.Split('\n'), before = kept.Split('\n');
        Assert.True(made == kept, "a model or its catalog entry changed: run `dotnet run --project tools/Anomaly.Tools.Shapes`. First difference: "
            + now.Except(before).Concat(before.Except(now)).FirstOrDefault()?.Split('\t').Take(2).Aggregate((a, b) => a + " " + b));
    }

    // (such a shape would lie over the whole map and past it)
    [Fact]
    public void No_part_of_a_model_opens_to_a_gigantic_one()
        => Assert.All(ModelCatalog.Parse(File.ReadAllText(Path.Combine(RepositoryRoot(), "godot", "assets", "models", "models.json"))).Entries.SelectMany(e => e.Parts.Values),
            part => Assert.InRange(part.OpenScale.Length(), 0f, 20f));

    [Theory]
    [InlineData(0.20f, false)] // between its legs
    [InlineData(0.50f, true)] // the seat
    [InlineData(1.00f, true)] // the back
    [InlineData(1.30f, false)] // over it
    public void A_line_along_a_chairs_middle_meets_only_its_seat_and_back(float height, bool hits)
    {
        List<ShapePart> chair = PartsOf("/obj/structure/chair", "icons/obj/chairs.dmi", "chair", ByondDirConst.South);
        Assert.Equal(hits, Meets(chair, new Vector3(9f, height, -5f), -Vector3.UnitZ, out _));
    }

    [Fact]
    public void A_turned_chairs_back_is_on_its_other_side()
    {
        // the tile's middle is 9 m east and 9 m north; the line comes from the south at the height of the back
        var from = new Vector3(9f, 1f, -5f);
        Assert.True(Meets(PartsOf("/obj/structure/chair", "icons/obj/chairs.dmi", "chair", ByondDirConst.South), from, -Vector3.UnitZ, out float south));
        Assert.True(Meets(PartsOf("/obj/structure/chair", "icons/obj/chairs.dmi", "chair", ByondDirConst.North), from, -Vector3.UnitZ, out float north));
        Assert.True(south > 4f && north < 4f, $"facing south its back is behind the middle ({south}), facing north before it ({north})");
    }

    [Fact]
    public void A_shut_locker_or_crate_is_one_box_and_an_open_one_is_hollow()
    {
        foreach ((string path, string icon, string state, string open) in new[]
                 {
                     ("/obj/structure/closet/crate", "icons/obj/storage/crates.dmi", "crate", "crateopen"),
                 })
        {
            List<ShapePart> shut = PartsOf(path, icon, state, ByondDirConst.South), opened = PartsOf(path, icon, open, ByondDirConst.South);
            Assert.Single(Assert.Single(shut).Boxes.Boxes);
            // straight down on its middle: the lid, or the floor inside
            Assert.True(Meets(shut, new Vector3(9f, 2f, -9f), -Vector3.UnitY, out float lid) && Meets(opened, new Vector3(9f, 2f, -9f), -Vector3.UnitY, out float inside) && inside > lid + 0.3f);
        }
    }

    /// <summary>A shape costs every shot, look and step that comes near it: a few boxes each, more only for what is bigger than a tile.</summary>
    [Fact]
    public void Shapes_are_simple()
    {
        string root = Path.Combine(RepositoryRoot(), "src", "Shapes", "Generated", "ModelShapes.txt");
        int[] boxes = File.ReadLines(root).Where(l => l[0] != '#').Select(l => (l.Split('\t')[3].Split(' ').Length - 3) / 6).ToArray();
        Assert.True(boxes.Average() < 3, $"{boxes.Average()} boxes a part");
        Assert.True(boxes.Count(n => n > BoxMaker.MostBoxes) < boxes.Length / 50, $"{boxes.Count(n => n > BoxMaker.MostBoxes)} parts have more than {BoxMaker.MostBoxes} boxes");
    }

    [Fact]
    public void A_line_leaves_a_box_it_starts_in()
    {
        var part = new ShapePart(new PartBoxes([new ShapeBox(-64, 0, -64, 64, 128, 64)]), Matrix4x4.Identity);
        Assert.False(part.Hit(new Vector3(0f, 0.5f, 0f), Vector3.UnitX, 10f, out _, out _));
        Assert.True(part.Hit(new Vector3(-2f, 0.5f, 0f), Vector3.UnitX, 10f, out float at, out Vector3 face));
        Assert.Equal((1.5f, -Vector3.UnitX), (at, face));
    }

    private static List<ShapePart> PartsOf(string path, string icon, string state, byte dir)
    {
        var parts = new List<ShapePart>();
        Assert.Equal(DrawnAs.Model, ThingShapes.Hit(new PlanEntity(1, path, 5, 5, 1, dir, new TableRef(1, false), 0, 0, default, state), new ThingLook { Icon = icon, State = state }, true,
            new PlanProbe { IsWall = (_, _, _) => false }, new ModelPose.Surroundings(), parts));
        return parts;
    }

    private static bool Meets(List<ShapePart> parts, Vector3 from, Vector3 along, out float nearest)
    {
        nearest = 20f;
        bool any = false;
        foreach (ShapePart part in parts)
            if (part.Hit(from, along, nearest, out float at, out _))
                (any, nearest) = (true, at);
        return any;
    }

    private static string RepositoryRoot()
    {
        DirectoryInfo at = new(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(at.FullName, "AnomalyStation.sln")))
            at = at.Parent;
        return at.FullName;
    }
}
