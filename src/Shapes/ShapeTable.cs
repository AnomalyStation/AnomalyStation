using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;

namespace Anomaly.Shapes;

/// <summary>
/// The boxes of every part of every model (Generated/ModelShapes.txt). One line per part: the model's id, the part's name, the size of the cells it was made
/// from in sprite pixels (0: made by hand), then its pivot and the boxes about it, three and six numbers each, in subunits. Tabs part the first three and the numbers.
/// The parts of a model that always stand together have one line, the first one's.
/// shortcut: the models as high as a wall are fitted to one of 2 m; scale their boxes when rounds are played with higher ones (the server's wall-height setting).
/// </summary>
public sealed class ShapeTable
{
    private readonly Dictionary<(string Model, string Part), PartBoxes> _parts = new();
    private readonly Dictionary<string, PartBoxes> _whole = new();

    private static readonly Lazy<ShapeTable> Embedded = new(() =>
    {
        using Stream stream = typeof(ShapeTable).Assembly.GetManifestResourceStream("Anomaly.Shapes.ModelShapes.txt");
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    });

    /// <summary>The table built into the library.</summary>
    public static ShapeTable Default => Embedded.Value;

    public int Count => _parts.Count;

    /// <summary>The boxes of a model's part; null for one with none (a glow, a lamp on the body, a part that shares another's).</summary>
    public PartBoxes Find(string model, string part) => _parts.GetValueOrDefault((model, part));

    /// <summary>One box around a whole model with everything shut: what a shut locker or crate is to a shot. Null for a model with no solid part.</summary>
    public PartBoxes Whole(string model) => _whole.GetValueOrDefault(model);

    public static ShapeTable Parse(string text)
    {
        var table = new ShapeTable();
        foreach (string line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (line[0] == '#')
                continue;
            string[] words = line.Split('\t');
            int[] n = words[3].Split(' ').Select(w => int.Parse(w, CultureInfo.InvariantCulture)).ToArray();
            var boxes = new ShapeBox[(n.Length - 3) / 6];
            for (int i = 0; i < boxes.Length; i++)
                boxes[i] = new ShapeBox(n[3 + i * 6], n[4 + i * 6], n[5 + i * 6], n[6 + i * 6], n[7 + i * 6], n[8 + i * 6]);
            table._parts.Add((words[0], words[1]), new PartBoxes(boxes, new Vector3(n[0], n[1], n[2]) / ShapeBox.UnitsPerMetre));
            ShapeBox all = boxes.Aggregate(ShapeBox.Around);
            all = new ShapeBox(all.X0 + n[0], all.Y0 + n[1], all.Z0 + n[2], all.X1 + n[0], all.Y1 + n[1], all.Z1 + n[2]);
            table._whole[words[0]] = new PartBoxes([table._whole.TryGetValue(words[0], out PartBoxes others) ? ShapeBox.Around(others.Boxes[0], all) : all]);
        }
        return table;
    }

    /// <summary>One line of the table; the boxes are given in the model's frame.</summary>
    public static string Line(string model, string part, int pixels, Vector3 pivot, IEnumerable<ShapeBox> boxes)
    {
        (int x, int y, int z) = (Units(pivot.X), Units(pivot.Y), Units(pivot.Z));
        var line = new StringBuilder($"{model}\t{part}\t{pixels}\t{x} {y} {z}");
        foreach (ShapeBox b in boxes)
            line.Append(CultureInfo.InvariantCulture, $" {b.X0 - x} {b.Y0 - y} {b.Z0 - z} {b.X1 - x} {b.Y1 - y} {b.Z1 - z}");
        return line.ToString();
    }

    private static int Units(float metres) => (int)MathF.Round(metres * ShapeBox.UnitsPerMetre);
}
