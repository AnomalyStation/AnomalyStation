using Anomaly.Tools.Locale;
using Anomaly.Tools.Types;

namespace Anomaly.Core.Tests.Tools.Types;

/// <summary>The types' language files (docs/ai/specs/types-converter.md 3.6): the converter owns the entries, not their text.</summary>
public class TypeTextsTests
{
    [Fact]
    public void AnEditedTextNeedsNoRegenerationAndSurvivesOne()
    {
        var types = new Dictionary<string, string> { ["obj-item-crowbar"] = "crowbar", ["obj-item-crowbar--desc"] = "Pries \\[things\\]. " };
        string made = TypeTexts.Merge(types, new Dictionary<string, FtlFile.Block>());
        Assert.Equal("obj-item-crowbar = crowbar\nobj-item-crowbar--desc = Pries \\[things\\].{\" \"}\n", made);

        string edited = made.Replace("obj-item-crowbar = crowbar", "# reworded\nobj-item-crowbar = pry bar");
        Assert.Empty(TypeTexts.Differences(made, edited));

        // a new type brings its entry; the edited one stays with its comment, a gone one goes
        types.Remove("obj-item-crowbar--desc");
        types["obj-item"] = "item";
        var existing = FtlFile.Parse(edited).Entries.ToDictionary(e => e.Name);
        string again = TypeTexts.Merge(types, existing);
        Assert.Equal("obj-item = item\n# reworded\nobj-item-crowbar = pry bar\n", again);
        Assert.Equal(new[] { "no entry obj-item", "no type for the entry obj-item-crowbar--desc" }, TypeTexts.Differences(again, edited));
    }
}
