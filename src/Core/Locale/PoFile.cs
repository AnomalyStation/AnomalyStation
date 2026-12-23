using System.IO;
using System.Text;

namespace Anomaly.Core.Locale;

/// <summary>One entry of a gettext PO file.</summary>
public sealed class PoEntry
{
    /// <summary><c>msgctxt</c>, or null. Set only where one English text needs two translations.</summary>
    public string Context;
    /// <summary><c>msgid</c>: the English text, which is the key.</summary>
    public string Id = "";
    /// <summary><c>msgstr</c>: the translation; empty when there is none yet.</summary>
    public string Str = "";
    /// <summary>The standard "needs review" flag: a draft nobody has checked.</summary>
    public bool Fuzzy;
    /// <summary>Comment lines above the entry, each with its leading <c>#</c> (the fuzzy flag line is not among them).</summary>
    public List<string> Comments = new();

    /// <summary>The comment line that marks a machine-made draft, beside the fuzzy flag.</summary>
    public const string MachineComment = "# machine draft";

    /// <summary>
    /// True for a machine-made draft nobody has reviewed: the entry is fuzzy and carries <see cref="MachineComment"/>.
    /// An editor clears the fuzzy flag when a person changes the entry, which ends the mark.
    /// </summary>
    public bool Machine => Fuzzy && Comments.Contains(MachineComment);
}

/// <summary>
/// A gettext PO file: the format translation tools (Poedit, Weblate) read and write. Only what the game uses is
/// kept: context, id, translation, the fuzzy flag and comments. Plural entries are read as their first form, since
/// the game's templates carry their own number forms (<see cref="LocaleTemplate"/>).
/// </summary>
public sealed class PoFile
{
    /// <summary>The header entry's text (the <c>msgstr</c> of the empty <c>msgid</c>), or empty.</summary>
    public string Header = "";
    public List<PoEntry> Entries = new();

    public static PoFile Load(string path) => Parse(File.ReadAllText(path, Encoding.UTF8));

    public static PoFile Parse(string text)
    {
        var file = new PoFile();
        PoEntry entry = null;
        StringBuilder target = null;
        StringBuilder context = null, id = null, str = null;
        var comments = new List<string>();
        bool fuzzy = false;

        void Flush()
        {
            if (id == null) return;
            if (id.Length == 0 && context == null) file.Header = str?.ToString() ?? "";
            else
            {
                entry = new PoEntry { Context = context?.ToString(), Id = id.ToString(), Str = str?.ToString() ?? "", Fuzzy = fuzzy, Comments = comments };
                file.Entries.Add(entry);
            }
            context = id = str = target = null;
            comments = new List<string>();
            fuzzy = false;
        }

        foreach (string raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0) { Flush(); continue; }
            if (line[0] == '#')
            {
                if (id != null && str != null) Flush();
                if (line.StartsWith("#~")) continue;                       // an obsolete entry
                if (line.StartsWith("#,")) { if (line.Contains("fuzzy")) fuzzy = true; continue; }
                comments.Add(line);
                continue;
            }
            if (line[0] == '"') { if (target != null) Unquote(line, target); continue; }
            int space = line.IndexOf(' ');
            if (space < 0) continue;
            string word = line.Substring(0, space), rest = line.Substring(space + 1).Trim();
            switch (word)
            {
                case "msgctxt": if (str != null) Flush(); target = context = new StringBuilder(); break;
                case "msgid": if (str != null) Flush(); target = id = new StringBuilder(); break;
                case "msgid_plural": target = new StringBuilder(); break;      // read and dropped
                case "msgstr": case "msgstr[0]": target = str = new StringBuilder(); break;
                default: target = word.StartsWith("msgstr[") ? new StringBuilder() : null; break;
            }
            if (target != null) Unquote(rest, target);
        }
        Flush();
        return file;
    }

    static void Unquote(string quoted, StringBuilder into)
    {
        int end = quoted.LastIndexOf('"');
        for (int i = 1; i < end; i++)
        {
            char c = quoted[i];
            if (c != '\\' || i + 1 >= end) { into.Append(c); continue; }
            c = quoted[++i];
            into.Append(c switch { 'n' => '\n', 't' => '\t', 'r' => '\r', _ => c });
        }
    }

    public void Save(string path) => File.WriteAllText(path, ToString(), new UTF8Encoding(false));

    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.Append("msgid \"\"\nmsgstr \"\"\n");
        foreach (string line in Header.Split('\n'))
            if (line.Length > 0) sb.Append('"').Append(Escape(line + "\n")).Append("\"\n");
        foreach (PoEntry e in Entries)
        {
            sb.Append('\n');
            foreach (string c in e.Comments) sb.Append(c).Append('\n');
            if (e.Fuzzy) sb.Append("#, fuzzy\n");
            if (e.Context != null) sb.Append("msgctxt \"").Append(Escape(e.Context)).Append("\"\n");
            sb.Append("msgid \"").Append(Escape(e.Id)).Append("\"\n");
            sb.Append("msgstr \"").Append(Escape(e.Str)).Append("\"\n");
        }
        return sb.ToString();
    }

    static string Escape(string s)
    {
        var sb = new StringBuilder(s.Length + 8);
        foreach (char c in s)
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\n': sb.Append("\\n"); break;
                case '\t': sb.Append("\\t"); break;
                case '\r': sb.Append("\\r"); break;
                default: sb.Append(c); break;
            }
        return sb.ToString();
    }
}
