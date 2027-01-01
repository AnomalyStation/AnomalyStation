using System.IO;

namespace Anomaly.Server.Tests.Client.Models;

/// <summary>
/// A model that is pulled keeps its place in the batch, and one offset is added to its parts each frame: CarryOffset, where it is drawn now less where it was
/// placed. HingeTransform adds it to the moving parts (a lid), MoveCarried to the fixed ones. A fixed part built with HingeTransform got it twice: a crate opened
/// while it was pulled had its body as far from its lid as the crate was from where it was placed.
/// </summary>
public class CarriedModelTests
{
    [Fact]
    public void OnlyTheMovingPartsOfAModelAreBuiltWithTheCarryOffset()
    {
        Assert.NotEmpty(FixedPartsOnAHinge("                AddModelInstance(record, mesh, picture, HingeTransform(record, pivot, Vector3.Up, 0f));")); // as it was
        Assert.NotEmpty(FixedPartsOnAHinge("AddModelInstance(record, mesh, picture,\n    HingeTransform(record, pivot, Vector3.Up, 0f));"));
        string source = File.ReadAllText(RepoFile("godot", "scripts", "MapRenderer.Models.cs"));
        Assert.Contains("AddModelInstance(record, mesh, picture, HingeTransform(", source); // a lid
        Assert.Empty(FixedPartsOnAHinge(source));
    }

    // The statements that build a part with HingeTransform but do not keep it with the hinged ones.
    private static IEnumerable<string> FixedPartsOnAHinge(string source)
        => source.Split(';').Where(s => s.Contains("AddModelInstance(") && s.Contains("HingeTransform(") && !s.Contains("record.Hinged.Add("));

    private static string RepoFile(params string[] parts)
    {
        string dir = AppContext.BaseDirectory;
        while (dir != null)
        {
            string candidate = Path.Combine(new[] { dir }.Concat(parts).ToArray());
            if (File.Exists(candidate))
                return candidate;
            dir = Path.GetDirectoryName(dir);
        }
        throw new FileNotFoundException(string.Join("/", parts));
    }
}
