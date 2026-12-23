using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Anomaly.Core.DmShim;
using Anomaly.Tools.Locale;

namespace Anomaly.Tools.Types;

/// <summary>
/// The English names and descriptions of the types, <c>locale/en/types/*.ftl</c> (types-converter.md 3.6): the tool
/// decides which entries exist and in which file; the text of an entry that exists belongs to whoever edits the file.
/// </summary>
internal static class TypeTexts
{
    public const string Dir = "locale/en/types";

    /// <summary><c>/obj/item/crowbar</c>: <c>obj-item-crowbar</c> for the name, <c>obj-item-crowbar--desc</c> for the description.</summary>
    public static string EntryName(string path, string var)
        => path.TrimStart('/').Replace('/', '-') + (var == "desc" ? "--desc" : "");

    /// <summary>The entries of every file of <paramref name="folder"/>, by name, each with its comments.</summary>
    public static Dictionary<string, FtlFile.Block> Load(string folder)
    {
        var entries = new Dictionary<string, FtlFile.Block>(StringComparer.Ordinal);
        if (!Directory.Exists(folder)) return entries;
        foreach (string file in Directory.EnumerateFiles(folder, "*.ftl").OrderBy(f => f, StringComparer.Ordinal))
            foreach (FtlFile.Block entry in FtlFile.Load(file).Entries)
                if (!entries.TryAdd(entry.Name, entry)) throw new InvalidDataException($"{file}: {entry.Name} is given twice in {Dir}; keep one");
        return entries;
    }

    /// <summary>A file with exactly the entries of <paramref name="templates"/> (name to <c>Dm.text</c> template), sorted: an existing entry as it stands, a new one with its template.</summary>
    public static string Merge(IReadOnlyDictionary<string, string> templates, IReadOnlyDictionary<string, FtlFile.Block> existing)
    {
        var sb = new StringBuilder();
        foreach (var (name, template) in templates.OrderBy(t => t.Key, StringComparer.Ordinal))
            sb.Append(existing.TryGetValue(name, out FtlFile.Block kept) ? kept.Text.TrimEnd() : name + " = " + Ftl.Pattern(template, out _)).Append('\n');
        return sb.ToString();
    }

    /// <summary>What the entries of a checked-in file lack or have too many of against a fresh file; their texts do not count.</summary>
    public static List<string> Differences(string fresh, string checkedIn)
    {
        var want = TextGroup.Parse(fresh, null).Keys;
        var have = TextGroup.Parse(checkedIn, null).Keys;
        return want.Except(have).Select(n => "no entry " + n).Concat(have.Except(want).Select(n => "no type for the entry " + n)).ToList();
    }
}
