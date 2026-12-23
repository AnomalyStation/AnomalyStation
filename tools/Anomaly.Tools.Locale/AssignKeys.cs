using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Anomaly.Core.DmShim;

namespace Anomaly.Tools.Locale;

/// <summary>
/// <c>assign-keys</c> (docs/ai/specs/localization.md 3.6): gives every <c>I18n.T("English", ...)</c> of the
/// translated code a key, writes the English text into <c>locale/en/&lt;group&gt;.ftl</c> and rewrites the call to
/// name the key (<c>I18n.T(Tx.name, ...)</c>). A file's texts are one group, named as the file; the same text in
/// one file shares a key. <c>I18n.Kept</c>, for a text that something keeps, is treated the same. Run again after new code is written: calls that already name a key are left alone.
/// </summary>
public static class AssignKeys
{
    public const string TextsNamespace = "Anomaly.Core.Tg.Texts";

    public static int Run(string repo, bool listLeft)
    {
        string code = Path.Combine(repo, "src", "Core", "Tg");
        string english = Path.Combine(repo, "locale", "en");
        var classes = new Dictionary<string, string>(StringComparer.Ordinal);
        int files = 0, calls = 0, keys = 0, left = 0;
        foreach (string file in SourceFiles(code))
        {
            string text = File.ReadAllText(file);
            if (!Call.IsMatch(text)) continue;
            string group = Path.GetRelativePath(code, file).Replace('\\', '/');
            group = group.Substring(0, group.Length - ".cs".Length);
            string className = ClassName(group);

            string ftlPath = Path.Combine(english, group.Replace('/', Path.DirectorySeparatorChar) + ".ftl");
            var byTemplate = new Dictionary<string, string>(StringComparer.Ordinal);
            var names = new HashSet<string>(StringComparer.Ordinal);
            if (File.Exists(ftlPath))
                foreach (var pair in TextGroup.Parse(File.ReadAllText(ftlPath), null))
                {
                    names.Add(pair.Key);
                    if (pair.Value.Order == null) byTemplate.TryAdd(pair.Value.Template, pair.Key);
                }

            var added = new List<string>();
            var edits = new List<(int Start, int End, string With)>();
            foreach (Match call in Call.Matches(text))
            {
                int at = call.Index;
                if (InComment(text, at)) continue;
                int start = at + call.Length;
                while (start < text.Length && char.IsWhiteSpace(text[start])) start++;
                int end = start;
                if (text.AsSpan(start).StartsWith("Tx.")) continue;                  // already a key
                if (!CSharpStrings.TryRead(text, ref end, out string template) || CSharpStrings.Peek(text, end) is not (',' or ')'))
                {
                    left++;
                    if (listLeft) Console.WriteLine($"no key: {Path.GetRelativePath(repo, file).Replace('\\', '/')}:{Line(text, at)}");
                    continue;
                }
                string pattern = Ftl.Pattern(template, out string normal);
                if (!byTemplate.TryGetValue(normal, out string name))
                {
                    name = Unique(Slug(template), names, className);
                    string line = name + " = " + pattern;
                    // what is written must read back as the text the code had
                    if (!TextGroup.Parse(line + "\n", null).TryGetValue(name, out var back) || back.Template != normal || back.Order != null)
                        throw new InvalidOperationException($"{file}: the text does not survive its Fluent form:\n  {template}\n  {line}");
                    byTemplate[normal] = name;
                    added.Add(line);
                }
                edits.Add((start, end, "Tx." + FieldName(name)));
            }
            if (edits.Count == 0) continue;

            if (classes.TryGetValue(className, out string other) && other != group)
                throw new InvalidOperationException($"the groups {other} and {group} would share the class {className}; rename one of the files");
            classes[className] = group;

            var sb = new StringBuilder(text);
            for (int i = edits.Count - 1; i >= 0; i--)
                sb.Remove(edits[i].Start, edits[i].End - edits[i].Start).Insert(edits[i].Start, edits[i].With);
            WriteCode(file, WithAlias(sb.ToString(), TextsNamespace, className));

            if (added.Count > 0)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ftlPath));
                string before = File.Exists(ftlPath) ? File.ReadAllText(ftlPath) : "";
                if (before.Length > 0 && !before.EndsWith('\n')) before += "\n";
                File.WriteAllText(ftlPath, before + string.Join("\n", added) + "\n", new UTF8Encoding(false));
            }
            files++;
            calls += edits.Count;
            keys += added.Count;
        }
        Console.WriteLine($"{calls} calls in {files} files now name a key; {keys} new keys; {left} calls pass text made at run time and have no key" + (listLeft || left == 0 ? "" : " (--list names them)"));
        return 0;
    }

    static readonly Regex Call = new(@"\bI18n\.(?:T|Kept)\(", RegexOptions.Compiled);

    static IEnumerable<string> SourceFiles(string folder) =>
        Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            .OrderBy(f => f, StringComparer.Ordinal);

    static int Line(string text, int at) => text.AsSpan(0, at).Count('\n') + 1;

    /// <summary>Writes a code file back; it keeps its byte order mark, or its lack of one.</summary>
    public static void WriteCode(string file, string text)
    {
        byte[] head = new byte[3];
        using (FileStream stream = File.OpenRead(file)) stream.ReadExactly(head, 0, (int)Math.Min(3, stream.Length));
        File.WriteAllText(file, text, new UTF8Encoding(head[0] == 0xEF && head[1] == 0xBB && head[2] == 0xBF));
    }

    /// <summary>The class of a group's keys: as the key generator names it (tools/Anomaly.Analyzers/TextKeysGenerator.cs).</summary>
    public static string ClassName(string group)
    {
        var sb = new StringBuilder(group.Length + 1);
        if (group.Length > 0 && group[0] >= '0' && group[0] <= '9') sb.Append('_');
        foreach (char c in group) sb.Append(c < 128 && (char.IsLetterOrDigit(c) || c == '_') ? c : '_');
        return sb.ToString();
    }

    /// <summary>The field of a key: as the key generator names it.</summary>
    public static string FieldName(string name)
    {
        string field = name.Replace('-', '_');
        return Keywords.Contains(field) ? "@" + field : field;
    }

    // C#'s reserved words: a field named as one is written with @
    static readonly HashSet<string> Keywords = new(("abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else "
        + "enum event explicit extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out "
        + "override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof uint "
        + "ulong unchecked unsafe ushort using virtual void volatile while").Split(' '), StringComparer.Ordinal);

    /// <summary>
    /// A name for a text: its first words in lower case, joined by hyphens; tags, entities, text macros and
    /// arguments are left out. A name starts with a letter, as Fluent asks.
    /// </summary>
    public static string Slug(string template)
    {
        const int MaxLength = 40, MaxWords = 7;
        var slug = new StringBuilder();
        var word = new StringBuilder();
        int words = 0;
        void Flush()
        {
            if (word.Length == 0 || words >= MaxWords || slug.Length >= MaxLength) { word.Clear(); return; }
            if (slug.Length > 0) slug.Append('-');
            slug.Append(word);
            if (slug.Length > MaxLength) slug.Length = MaxLength;
            words++;
            word.Clear();
        }
        for (int i = 0; i < template.Length && words < MaxWords && slug.Length < MaxLength; i++)
        {
            char c = template[i];
            if (c == '<' && template.IndexOf('>', i) is int close and > 0) { Flush(); i = close; }
            else if (c == '&' && template.IndexOf(';', i) is int semi and > 0 && semi - i <= 8) { Flush(); i = semi; }
            else if (c == '\\')
            {
                Flush();
                while (i + 1 < template.Length && char.IsAsciiLetter(template[i + 1])) i++;
            }
            else if (char.IsAsciiLetterOrDigit(c)) word.Append(char.ToLowerInvariant(c));
            else if (c != '\'') Flush();
        }
        Flush();
        while (slug.Length > 0 && slug[^1] == '-') slug.Length--;
        if (slug.Length == 0) return "text";
        return char.IsAsciiDigit(slug[0]) ? "n" + slug : slug.ToString();
    }

    public static string Unique(string slug, HashSet<string> names, string className)
    {
        string name = slug;
        for (int n = 2; !Free(name); n++) name = slug + "-" + n;
        names.Add(name);
        return name;

        bool Free(string candidate) => !names.Contains(candidate) && candidate.Replace('-', '_') != className;
    }

    // true inside a // comment (the documentation of a method may quote a call)
    static bool InComment(string text, int at)
    {
        int line = text.LastIndexOf('\n', at) + 1;
        int comment = text.IndexOf("//", line, at - line, StringComparison.Ordinal);
        return comment >= 0 && text.AsSpan(line, comment - line).IndexOf('"') < 0;
    }

    // The file with "using Tx = <the group's class>;" after its using directives.
    public static string WithAlias(string text, string classes, string className)
    {
        string directive = "using Tx = " + classes + "." + className + ";";
        if (text.Contains("using Tx = ", StringComparison.Ordinal)) return text;
        string newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        int space = LineStart(text, "namespace ");
        int insert = -1;
        for (int at = 0; at < text.Length && (space < 0 || at < space);)
        {
            int end = text.IndexOf('\n', at);
            if (end < 0) end = text.Length - 1;
            if (text.AsSpan(at).StartsWith("using ") || text.AsSpan(at).StartsWith("global using ")) insert = end + 1;
            at = end + 1;
        }
        if (insert >= 0) return text.Insert(insert, directive + newline);
        // no using directive: before the namespace, or at the very top
        return space >= 0 ? text.Insert(space, directive + newline + newline) : directive + newline + newline + text;
    }

    static int LineStart(string text, string start)
    {
        if (text.StartsWith(start, StringComparison.Ordinal)) return 0;
        int at = text.IndexOf("\n" + start, StringComparison.Ordinal);
        return at < 0 ? -1 : at + 1;
    }
}
