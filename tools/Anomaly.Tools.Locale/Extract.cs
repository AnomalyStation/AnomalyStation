using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Anomaly.Core.Locale;

namespace Anomaly.Tools.Locale;

/// <summary>
/// Collects the English text a player can read out of the code and writes it as gettext templates
/// (<c>godot/assets/locale/templates/*.pot</c>). The templates are generated, never edited by hand: a new message
/// shows up as untranslated in every language the next time <c>update</c> runs.
/// </summary>
public static class Extract
{
    /// <summary>One key with where it was first seen and how many places use it.</summary>
    public sealed class Key
    {
        public string Id;
        public string Where;
        public int Uses;
    }

    /// <summary>Keys in the order found, with no repeats.</summary>
    public sealed class KeySet
    {
        readonly Dictionary<string, Key> _byId = new(StringComparer.Ordinal);
        public readonly List<Key> Keys = new();

        public void Add(string id, string where)
        {
            if (string.IsNullOrWhiteSpace(id)) return;
            if (_byId.TryGetValue(id, out Key key)) { key.Uses++; return; }
            key = new Key { Id = id, Where = where, Uses = 1 };
            _byId[id] = key;
            Keys.Add(key);
        }

        public bool Contains(string id) => _byId.ContainsKey(id);

        public PoFile ToPot()
        {
            var po = new PoFile { Header = "Content-Type: text/plain; charset=UTF-8\n" };
            foreach (Key k in Keys)
                po.Entries.Add(new PoEntry { Id = k.Id, Comments = { k.Uses > 1 ? $"#: {k.Where} (+{k.Uses - 1})" : $"#: {k.Where}" } });
            return po;
        }
    }

    /// <summary>Game messages: the template of every <c>I18n.T(template, ...)</c> call under <paramref name="folder"/>.</summary>
    public static KeySet Messages(string repo, string folder)
    {
        var keys = new KeySet();
        foreach (string file in SourceFiles(Path.Combine(repo, folder)))
        {
            string text = File.ReadAllText(file);
            string rel = Path.GetRelativePath(repo, file).Replace('\\', '/');
            for (int at = text.IndexOf("I18n.T(", StringComparison.Ordinal); at >= 0; at = text.IndexOf("I18n.T(", at + 7, StringComparison.Ordinal))
            {
                int i = at + 7;
                if (!CSharpStrings.TryRead(text, ref i, out string template)) continue;
                char next = CSharpStrings.Peek(text, i);
                if (next != ',' && next != ')') continue;        // text built at run time has no fixed key
                keys.Add(template, rel + ":" + Line(text, at));
            }
        }
        return keys;
    }

    static readonly Regex TypeDefault = new(@"^\s+(name|desc) = (Dm\.text\()?(""(?:[^""\\]|\\.)*"")\)?;\s*$", RegexOptions.Compiled);

    /// <summary>Object names and descriptions: the type-level defaults of <c>name</c> and <c>desc</c> in the generated types.</summary>
    public static (KeySet Names, KeySet Descriptions) TypeDefaults(string repo)
    {
        var names = new KeySet();
        var descriptions = new KeySet();
        string folder = Path.Combine(repo, "src", "Core", "Tg", "Generated", "Types");
        foreach (string file in Directory.GetFiles(folder, "*.g.cs").OrderBy(f => f, StringComparer.Ordinal))
        {
            string rel = Path.GetFileName(file);
            int number = 0;
            foreach (string line in File.ReadLines(file))
            {
                number++;
                Match m = TypeDefault.Match(line);
                if (!m.Success) continue;
                int i = 0;
                if (!CSharpStrings.TryRead(m.Groups[3].Value, ref i, out string value)) continue;
                value = Shown(value);
                if (value == null) continue;
                (m.Groups[1].Value == "name" ? names : descriptions).Add(value, rel + ":" + number);
            }
        }
        return (names, descriptions);
    }

    /// <summary>
    /// A type default as a player sees it: tg's <c>\improper</c> and <c>\proper</c> marks removed. Null for a text
    /// with any other text macro, whose shown form depends on what it is joined to.
    /// </summary>
    public static string Shown(string value)
    {
        value = value.Replace("\\improper ", "").Replace("\\proper ", "").Replace("\\improper", "").Replace("\\proper", "");
        return value.Contains('\\') ? null : value;
    }

    internal static IEnumerable<string> SourceFiles(string folder) =>
        Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            .OrderBy(f => f, StringComparer.Ordinal);

    internal static int Line(string text, int at)
    {
        int line = 1;
        for (int i = 0; i < at; i++) if (text[i] == '\n') line++;
        return line;
    }
}
