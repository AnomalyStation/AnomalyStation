using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Anomaly.Tools.Locale;

/// <summary>
/// A Fluent file as blocks of lines: an entry with the comment lines right above it, or other text (blank lines,
/// lone comments) with no name. Lines keep their line ends, so an untouched file is written back byte for byte.
/// </summary>
public sealed class FtlFile
{
    public sealed class Block
    {
        public string Name;                        // null: not an entry
        public readonly List<string> Lines = new();
        public int Body;                           // the index of the "name =" line; the comments are above it

        public IEnumerable<string> Comments => Lines.Take(Body).Select(l => l.TrimEnd());
        /// <summary>The Fluent pattern of the entry's text as the file has it, without the attributes.</summary>
        public string Value
        {
            get { string body = string.Concat(Lines.Skip(Body).TakeWhile(l => !Attribute.IsMatch(l))); return body.Substring(body.IndexOf('=') + 1).Trim(); }
        }
        /// <summary>The attributes (<c>.gen = ...</c>) under the entry's text.</summary>
        public IEnumerable<(string Name, string Value)> Attributes =>
            Lines.Skip(Body + 1).Select(l => Attribute.Match(l)).Where(m => m.Success).Select(m => (m.Groups[1].Value, m.Groups[2].Value));
        public string Text => string.Concat(Lines);
    }

    public readonly List<Block> Blocks = new();
    public IEnumerable<Block> Entries => Blocks.Where(b => b.Name != null);

    static readonly Regex Start = new(@"^(-?[A-Za-z][A-Za-z0-9_-]*)[ \t]*=", RegexOptions.Compiled);
    static readonly Regex Attribute = new(@"^[ \t]+\.([A-Za-z][A-Za-z0-9_-]*)[ \t]*=[ \t]*(.*?)\s*$", RegexOptions.Compiled);
    static readonly UTF8Encoding Utf8 = new(false);

    static bool IsComment(string line) => line.StartsWith('#') && !line.StartsWith("##");

    public static FtlFile Parse(string text)
    {
        var file = new FtlFile();
        var lines = Regex.Split(text, "(?<=\n)").Where(l => l.Length > 0).ToList();
        Block loose = new();                        // comments waiting to see whether an entry follows them
        void Flush() { if (loose.Lines.Count > 0) { file.Blocks.Add(loose); loose = new Block(); } }
        for (int i = 0; i < lines.Count; i++)
        {
            Match start = Start.Match(lines[i]);
            if (!start.Success)
            {
                if (!IsComment(lines[i])) Flush();
                loose.Lines.Add(lines[i]);
                if (!IsComment(lines[i])) Flush();
                continue;
            }
            Block entry = loose;
            loose = new Block();
            entry.Name = start.Groups[1].Value;
            entry.Body = entry.Lines.Count;
            entry.Lines.Add(lines[i]);
            // continuation: indented lines (and a select's closing brace), with the blank lines between them
            while (i + 1 < lines.Count)
            {
                int next = i + 1;
                while (next < lines.Count && lines[next].Trim().Length == 0) next++;
                if (next == lines.Count || lines[next].StartsWith('#') || Start.IsMatch(lines[next])) break;
                while (i < next) entry.Lines.Add(lines[++i]);
            }
            file.Blocks.Add(entry);
        }
        Flush();
        return file;
    }

    // no BOM handling by the reader: what the file starts with is what is written back
    public static string ReadText(string path) => Utf8.GetString(File.ReadAllBytes(path));
    public static FtlFile Load(string path) => Parse(ReadText(path));
    public override string ToString() => string.Concat(Blocks.Select(b => b.Text));

    public static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, Utf8.GetBytes(text));
    }

    /// <summary>Adds <paramref name="more"/> at the end of the file, on a line of its own.</summary>
    public static void Append(string path, string more)
    {
        string text = File.Exists(path) ? ReadText(path) : "";
        if (text.Length > 0 && !text.EndsWith('\n')) text += "\n";
        Write(path, text + more);
    }
}

/// <summary>Writing Fluent text.</summary>
public static class Ftl
{
    /// <summary>
    /// A <c>Dm.text</c> template as a Fluent pattern on one line: each <c>[]</c> becomes <c>{ $a1 }</c>,
    /// <c>{ $a2 }</c>... in order, and what Fluent would read differently is quoted (<c>{"{"}</c>, a line break as
    /// <c>{"\u000A"}</c>, white space at either end as <c>{" "}</c>). <paramref name="normal"/> is the template as it
    /// reads back: the same, with any space inside an argument's brackets gone.
    /// </summary>
    public static string Pattern(string template, out string normal)
    {
        if (template.Length == 0) { normal = ""; return "{\"\"}"; }
        var sb = new StringBuilder(template.Length + 16);
        var plain = new StringBuilder(template.Length);
        int argument = 0;
        for (int i = 0; i < template.Length; i++)
        {
            char c = template[i];
            if (c == '[')
            {
                int close = i + 1;
                while (close < template.Length && (template[close] == ' ' || template[close] == '\t')) close++;
                if (close < template.Length && template[close] == ']')
                {
                    sb.Append("{ $a").Append(++argument).Append(" }");
                    plain.Append("[]");
                    i = close;
                    continue;
                }
            }
            Text(sb, c, i == 0 || i == template.Length - 1);
            plain.Append(c);
            // an escaped character is text, never the start of an argument
            if (c == '\\' && i + 1 < template.Length)
            {
                i++;
                Text(sb, template[i], i == template.Length - 1);
                plain.Append(template[i]);
            }
        }
        normal = plain.ToString();
        return sb.ToString();
    }

    internal static void Text(StringBuilder sb, char c, bool atEdge)
    {
        if (c == '{' || c == '}') sb.Append("{\"").Append(c).Append("\"}");
        else if (c == ' ' && atEdge) sb.Append("{\" \"}");
        else if (char.IsControl(c) || (atEdge && char.IsWhiteSpace(c)) || c == '\u2028' || c == '\u2029')
            sb.Append("{\"\\u").Append(((int)c).ToString("X4")).Append("\"}");
        else sb.Append(c);
    }
}
