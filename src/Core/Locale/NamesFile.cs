using System.IO;
using System.Text;

namespace Anomaly.Core.Locale;

/// <summary>The grammatical forms of one name in a language: its cases (or whatever forms the language has) and its gender.</summary>
public sealed class NameForms
{
    /// <summary>Form name to text, in the file's order; the first one is the plain form shown when no form is asked for.</summary>
    public readonly List<KeyValuePair<string, string>> Forms = new();
    /// <summary>The grammatical gender of the name in this language, or null.</summary>
    public string Gender;
    /// <summary>
    /// True for a machine-made draft nobody has reviewed (<c>machine = "true"</c> in the file). It is shown like any
    /// other name; the mark only tells translators which names still need a person.
    /// </summary>
    public bool Machine;

    /// <summary>The plain (first) form.</summary>
    public string Plain => Forms.Count > 0 ? Forms[0].Value : null;

    /// <summary>
    /// The form whose name is <paramref name="form"/> or starts with it (<c>acc</c> finds <c>accusative</c>), ignoring
    /// case; the plain form when the name has no such form.
    /// </summary>
    public string Form(string form)
    {
        if (!string.IsNullOrEmpty(form))
            foreach (var pair in Forms)
                if (pair.Key.StartsWith(form, StringComparison.OrdinalIgnoreCase)) return pair.Value;
        return Plain;
    }
}

/// <summary>
/// A file of name forms: a TOML table per English name, each key a form and <c>gender</c> the gender. This is the
/// format of BandaStation's <c>ru_names</c> files, read as is. Only the part of TOML those files use is understood:
/// table headers and string values.
/// <code>
/// ["crowbar"]
/// nominative = "лом"
/// genitive = "лома"
/// gender = "male"
/// </code>
/// A machine-made draft carries <c>machine = "true"</c> until a person has reviewed it.
/// </summary>
public static class NamesFile
{
    public static Dictionary<string, NameForms> Load(string path) => Parse(File.ReadAllText(path, Encoding.UTF8));

    public static Dictionary<string, NameForms> Parse(string text)
    {
        var names = new Dictionary<string, NameForms>(StringComparer.Ordinal);
        foreach (var (table, key, value) in TomlLines(text))
        {
            if (table == null) continue;
            if (!names.TryGetValue(table, out NameForms forms)) names[table] = forms = new NameForms();
            if (key == null) continue;
            if (key == "gender") forms.Gender = value;
            else if (key == "machine") forms.Machine = value == "true";
            else forms.Forms.Add(new KeyValuePair<string, string>(key, value));
        }
        return names;
    }

    /// <summary>
    /// The lines of a simple TOML text as (table, key, value): a table header gives a line with a null key, and a
    /// key before any header has a null table.
    /// </summary>
    public static IEnumerable<(string Table, string Key, string Value)> TomlLines(string text)
    {
        string table = null;
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            if (line[0] == '[')
            {
                int close = line.LastIndexOf(']');
                if (close < 0) continue;
                table = Unquote(line.Substring(1, close - 1).Trim());
                yield return (table, null, null);
                continue;
            }
            int eq = line.IndexOf('=');
            if (eq <= 0) continue;
            yield return (table, Unquote(line.Substring(0, eq).Trim()), Unquote(line.Substring(eq + 1).Trim()));
        }
    }

    static string Unquote(string s)
    {
        if (s.Length >= 2 && s[0] == '\'' && s[^1] == '\'') return s.Substring(1, s.Length - 2);
        if (s.Length < 2 || s[0] != '"') return s;
        var sb = new StringBuilder(s.Length);
        for (int i = 1; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '"') break;
            if (c != '\\' || i + 1 >= s.Length) { sb.Append(c); continue; }
            c = s[++i];
            if (c == 'u' && i + 4 < s.Length && int.TryParse(s.AsSpan(i + 1, 4), System.Globalization.NumberStyles.HexNumber, null, out int code))
            {
                sb.Append((char)code);
                i += 4;
            }
            else sb.Append(c switch { 'n' => '\n', 't' => '\t', 'r' => '\r', _ => c });
        }
        return sb.ToString();
    }

    /// <summary>The file's text for <paramref name="names"/>, sorted by name so that diffs stay small.</summary>
    public static string Write(IReadOnlyDictionary<string, NameForms> names)
    {
        var keys = new List<string>(names.Keys);
        keys.Sort(StringComparer.Ordinal);
        var sb = new StringBuilder();
        foreach (string key in keys)
        {
            NameForms forms = names[key];
            sb.Append('[').Append(Quote(key)).Append("]\n");
            foreach (var pair in forms.Forms) sb.Append(pair.Key).Append(" = ").Append(Quote(pair.Value)).Append('\n');
            if (forms.Gender != null) sb.Append("gender = ").Append(Quote(forms.Gender)).Append('\n');
            if (forms.Machine) sb.Append("machine = \"true\"\n");
            sb.Append('\n');
        }
        return sb.ToString();
    }

    static string Quote(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n") + "\"";
}
