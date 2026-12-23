using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Anomaly.Core.Locale;

namespace Anomaly.Tools.Locale;

/// <summary>Work on the languages' own files, against the generated templates.</summary>
public static class Catalogs
{
    static IEnumerable<string> Languages(string locale, string only) =>
        LocaleData.List(locale).Select(l => l.Code).Where(c => only == null || c == only).Select(c => Path.Combine(locale, c));

    /// <summary>
    /// Brings each language's <c>.po</c> files up to the templates: a key the code no longer has is dropped, a new
    /// key is added with no translation, and everything else keeps its translation, flag and comments. The names
    /// template is merged only for a language that keeps a <c>names.po</c> (one that needs no forms of a name).
    /// </summary>
    public static int Update(string locale, string only)
    {
        foreach (string folder in Languages(locale, only))
            foreach (string pot in Directory.GetFiles(Path.Combine(locale, "templates"), "*.pot").OrderBy(f => f, StringComparer.Ordinal))
            {
                string po = Path.Combine(folder, Path.GetFileNameWithoutExtension(pot) + ".po");
                bool isNames = Path.GetFileName(pot) == "names.pot";
                if (isNames && !File.Exists(po)) continue;
                PoFile template = PoFile.Load(pot);
                PoFile old = File.Exists(po) ? PoFile.Load(po) : new PoFile { Header = template.Header };
                var have = new Dictionary<(string, string), PoEntry>();
                foreach (PoEntry e in old.Entries) have.TryAdd((e.Context, e.Id), e);
                var merged = new PoFile { Header = old.Header };
                int added = 0;
                var seen = new HashSet<(string, string)>();
                foreach (PoEntry t in template.Entries)
                {
                    seen.Add((null, t.Id));
                    if (have.TryGetValue((null, t.Id), out PoEntry kept))
                    {
                        // the place in the code is the template's; a translator's own notes stay
                        kept.Comments = t.Comments.Concat(kept.Comments.Where(c => !c.StartsWith("#:"))).ToList();
                        merged.Entries.Add(kept);
                    }
                    else { merged.Entries.Add(t); added++; }
                }
                // entries with a context are a translator's own additions: kept while their English text is still a key
                foreach (PoEntry e in old.Entries)
                    if (e.Context != null && seen.Contains((null, e.Id))) merged.Entries.Add(e);
                int dropped = old.Entries.Count(e => e.Context == null && !seen.Contains((null, e.Id)));
                merged.Save(po);
                Console.WriteLine($"{Path.GetFileName(folder)}/{Path.GetFileName(po)}: {merged.Entries.Count} keys, {added} new, {dropped} dropped");
            }
        return 0;
    }

    /// <summary>
    /// Per file: how many keys are translated by people, how many are machine drafts waiting for a person, and how
    /// many have no translation. <c>stats --machine</c> also lists the machine drafts, to work them down.
    /// </summary>
    public static int Stats(string locale, string only, bool listMachine = false)
    {
        foreach (string folder in Languages(locale, only))
        {
            string code = Path.GetFileName(folder);
            foreach (string po in Directory.GetFiles(folder, "*.po").OrderBy(f => f, StringComparer.Ordinal))
            {
                PoFile file = PoFile.Load(po);
                int total = file.Entries.Count, done = file.Entries.Count(e => e.Str.Length > 0);
                int machine = file.Entries.Count(e => e.Str.Length > 0 && e.Machine), draft = file.Entries.Count(e => e.Str.Length > 0 && e.Fuzzy && !e.Machine);
                Console.WriteLine($"{code}/{Path.GetFileName(po)}: {total} keys: {done - machine - draft} human ({Percent(done - machine - draft, total)}), {machine} machine drafts ({Percent(machine, total)}), {draft} other drafts, {total - done} untranslated ({Percent(total - done, total)})");
                if (listMachine)
                    foreach (PoEntry e in file.Entries.Where(e => e.Str.Length > 0 && e.Machine)) Console.WriteLine($"  {e.Id}\t{e.Str}".Replace("\n", "\\n"));
            }
            string names = Path.Combine(folder, "names.toml"), pot = Path.Combine(locale, "templates", "names.pot");
            if (!File.Exists(names) || !File.Exists(pot)) continue;
            var forms = NamesFile.Load(names);
            var lower = new Dictionary<string, NameForms>();
            foreach (var pair in forms) lower.TryAdd(pair.Key.ToLowerInvariant(), pair.Value);
            PoFile template = PoFile.Load(pot);
            int found = 0, machineNames = 0;
            foreach (PoEntry e in template.Entries)
                if (lower.TryGetValue(e.Id.ToLowerInvariant(), out NameForms f)) { found++; if (f.Machine) machineNames++; }
            int all = template.Entries.Count;
            Console.WriteLine($"{code}/names.toml: {forms.Count} names; of the game's {all}: {found - machineNames} human ({Percent(found - machineNames, all)}), {machineNames} machine drafts ({Percent(machineNames, all)}), {all - found} untranslated ({Percent(all - found, all)})");
        }
        return 0;
    }

    static string Percent(int part, int whole) => whole == 0 ? "0%" : (100.0 * part / whole).ToString("0.#") + "%";

    static readonly Regex Tag = new(@"</?([a-zA-Z][a-zA-Z0-9]*)", RegexOptions.Compiled);

    /// <summary>The problems of one translation against its key; empty when it is sound.</summary>
    public static List<string> Problems(string id, string str)
    {
        var problems = new List<string>();
        int args = LocaleTemplate.Positions(id).Count;
        foreach (int position in LocaleTemplate.Positions(str))
            if (position > args) { problems.Add($"argument [{position}] but the English text has {args}"); break; }
        if (Tags(id) != Tags(str)) problems.Add("HTML tags differ from the English text");
        if (id.EndsWith('\n') != str.EndsWith('\n')) problems.Add("line break at the end differs");
        if (Tokens(id) != Tokens(str)) problems.Add("%TOKENS differ from the English text");
        if (MixedScript(str) is { } word) problems.Add("the word '" + word + "' mixes Latin letters with another script");
        return problems;
    }

    static readonly Regex Token = new(@"%[A-Z][A-Z_]+%?", RegexOptions.Compiled);

    /// <summary>The HTML tags of a text, in one order, to compare two texts by.</summary>
    public static string Tags(string s) => string.Join(",", Tag.Matches(s).Select(m => m.Value.ToLowerInvariant()).OrderBy(t => t, StringComparer.Ordinal));

    // %PRONOUN_Their, %VICTIM and the like are filled in by the game's code after the text is made: they stay as they are
    public static string Tokens(string s) => string.Join(",", Token.Matches(s).Select(m => m.Value).OrderBy(t => t, StringComparer.Ordinal));
    static readonly Regex Word = new(@"\p{L}+", RegexOptions.Compiled);

    /// <summary>
    /// The first word of <paramref name="text"/> that has Latin letters and letters of another script together: a
    /// slip of the keyboard or a lookalike letter, which reads right and is found by no search. Null when there is none.
    /// </summary>
    public static string MixedScript(string text)
    {
        foreach (Match m in Word.Matches(Tag.Replace(text, " ")))
        {
            bool latin = false, other = false;
            foreach (char c in m.Value)
                if (c < 0x250) latin = true; else other = true;
            if (latin && other) return m.Value;
        }
        return null;
    }

    /// <summary>Lists every broken translation; the exit code is 1 when there is any.</summary>
    public static int Check(string locale, string only)
    {
        int bad = 0;
        foreach (string folder in Languages(locale, only))
            foreach (string po in Directory.GetFiles(folder, "*.po").OrderBy(f => f, StringComparer.Ordinal))
                foreach (PoEntry e in PoFile.Load(po).Entries)
                {
                    if (e.Str.Length == 0) continue;
                    foreach (string problem in Problems(e.Id, e.Str))
                    {
                        bad++;
                        Console.WriteLine($"{Path.GetFileName(folder)}/{Path.GetFileName(po)}: {problem}\n  {e.Id}\n  {e.Str}");
                    }
                }
        Console.WriteLine(bad == 0 ? "no problems" : bad + " problems");
        return bad == 0 ? 0 : 1;
    }

    static string Tsv(string s) => s.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\t", "\\t").Replace("\r", "");
    static string UnTsv(string s)
    {
        var sb = new System.Text.StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] != '\\' || i + 1 >= s.Length) { sb.Append(s[i]); continue; }
            char c = s[++i];
            sb.Append(c switch { 'n' => '\n', 't' => '\t', _ => c });
        }
        return sb.ToString();
    }

    /// <summary>
    /// Writes the untranslated keys of one PO file as numbered lists for drafting: <c>NAME.001.en.tsv</c> and so on,
    /// each line a number, a tab and the English text (a line break in the text written as <c>\n</c>). A draft comes
    /// back as <c>NAME.001.ru.tsv</c> with the same numbers, and <see cref="DraftApply"/> puts it into the file.
    /// </summary>
    public static int DraftExport(string po, string outFolder, int size)
    {
        Directory.CreateDirectory(outFolder);
        string name = Path.GetFileNameWithoutExtension(po);
        var todo = PoFile.Load(po).Entries.Where(e => e.Str.Length == 0 && e.Context == null).ToList();
        int files = 0;
        for (int at = 0; at < todo.Count; at += size, files++)
            File.WriteAllLines(Path.Combine(outFolder, $"{name}.{files + 1:000}.en.tsv"),
                todo.Skip(at).Take(size).Select((e, i) => (at + i + 1) + "\t" + Tsv(e.Id)));
        Console.WriteLine($"{todo.Count} untranslated keys of {Path.GetFileName(po)} in {files} files under {outFolder}");
        return 0;
    }

    /// <summary>
    /// Puts drafts into a PO file: every <c>NAME.NNN.CODE.tsv</c> beside its <c>.en.tsv</c>. A draft fills only a
    /// key that has no translation, and is marked as a machine draft (fuzzy, with the comment), so people's text is
    /// never replaced and the drafts can be told apart. A draft the checks reject is left out.
    /// </summary>
    public static int DraftApply(string po, string folder)
    {
        string name = Path.GetFileNameWithoutExtension(po), code = Path.GetFileName(Path.GetDirectoryName(Path.GetFullPath(po)));
        PoFile file = PoFile.Load(po);
        var byId = new Dictionary<string, PoEntry>();
        foreach (PoEntry e in file.Entries) if (e.Context == null) byId.TryAdd(e.Id, e);
        int applied = 0, rejected = 0, kept = 0;
        foreach (string english in Directory.GetFiles(folder, name + ".*.en.tsv").OrderBy(f => f, StringComparer.Ordinal))
        {
            string draft = english.Substring(0, english.Length - "en.tsv".Length) + code + ".tsv";
            if (!File.Exists(draft)) continue;
            var ids = new Dictionary<string, string>();
            foreach (string line in File.ReadLines(english))
            {
                int tab = line.IndexOf('\t');
                if (tab > 0) ids[line.Substring(0, tab)] = UnTsv(line.Substring(tab + 1));
            }
            foreach (string line in File.ReadLines(draft))
            {
                int tab = line.IndexOf('\t');
                if (tab <= 0 || !ids.TryGetValue(line.Substring(0, tab).Trim(), out string id) || !byId.TryGetValue(id, out PoEntry entry)) continue;
                string text = UnTsv(line.Substring(tab + 1));
                if (text.Trim().Length == 0 || text.Trim() == id.Trim()) continue;      // nothing to say: the key stays untranslated
                if (entry.Str.Length > 0) { kept++; continue; }
                // the white space around the English text is kept: code joins these pieces
                text = id.Substring(0, id.Length - id.TrimStart().Length) + text.Trim() + id.Substring(id.TrimEnd().Length);
                if (Problems(id, text).Count > 0) { rejected++; continue; }
                entry.Str = text;
                entry.Fuzzy = true;
                if (!entry.Comments.Contains(PoEntry.MachineComment)) entry.Comments.Add(PoEntry.MachineComment);
                applied++;
            }
        }
        file.Save(po);
        Console.WriteLine($"{Path.GetFileName(po)}: {applied} drafts applied, {rejected} rejected by the checks, {kept} keys already translated");
        return 0;
    }

    /// <summary>
    /// Writes the names of the template that the language's <c>names.toml</c> lacks, as numbered lists like
    /// <see cref="DraftExport"/>'s (<c>names.001.en.tsv</c>).
    /// </summary>
    public static int DraftExportNames(string locale, string code, string outFolder, int size)
    {
        Directory.CreateDirectory(outFolder);
        string path = Path.Combine(locale, code, "names.toml");
        var have = new HashSet<string>((File.Exists(path) ? NamesFile.Load(path) : new Dictionary<string, NameForms>()).Keys.Select(k => k.ToLowerInvariant()));
        var todo = PoFile.Load(Path.Combine(locale, "templates", "names.pot")).Entries.Where(e => !have.Contains(e.Id.ToLowerInvariant())).ToList();
        int files = 0;
        for (int at = 0; at < todo.Count; at += size, files++)
            File.WriteAllLines(Path.Combine(outFolder, $"names.{files + 1:000}.en.tsv"), todo.Skip(at).Take(size).Select((e, i) => (at + i + 1) + "\t" + Tsv(e.Id)));
        Console.WriteLine($"{todo.Count} names without forms in {files} files under {outFolder}");
        return 0;
    }

    /// <summary>
    /// Puts drafted names into <c>names.toml</c>, marked as machine drafts. A draft line is a number, a tab, and
    /// the forms separated by <c>|</c> in the order of <paramref name="forms"/>, with the gender last. A name
    /// that already has an entry is left alone.
    /// </summary>
    public static int DraftApplyNames(string locale, string code, string folder, string[] forms)
    {
        string path = Path.Combine(locale, code, "names.toml");
        var names = File.Exists(path) ? NamesFile.Load(path) : new Dictionary<string, NameForms>();
        var have = new HashSet<string>(names.Keys.Select(k => k.ToLowerInvariant()));
        int applied = 0, rejected = 0;
        foreach (string english in Directory.GetFiles(folder, "names.*.en.tsv").OrderBy(f => f, StringComparer.Ordinal))
        {
            string draft = english.Substring(0, english.Length - "en.tsv".Length) + code + ".tsv";
            if (!File.Exists(draft)) continue;
            var ids = new Dictionary<string, string>();
            foreach (string line in File.ReadLines(english))
            {
                int tab = line.IndexOf('\t');
                if (tab > 0) ids[line.Substring(0, tab)] = UnTsv(line.Substring(tab + 1));
            }
            foreach (string line in File.ReadLines(draft))
            {
                int tab = line.IndexOf('\t');
                if (tab <= 0 || !ids.TryGetValue(line.Substring(0, tab).Trim(), out string id) || have.Contains(id.ToLowerInvariant())) continue;
                string[] parts = line.Substring(tab + 1).Split('|');
                if (parts.Length != forms.Length + 1 || parts.Any(p => p.Trim().Length == 0) || parts[0].Trim() == id || parts.Any(p => MixedScript(p) != null)) { rejected++; continue; }
                var entry = new NameForms { Gender = parts[^1].Trim(), Machine = true };
                for (int i = 0; i < forms.Length; i++) entry.Forms.Add(new KeyValuePair<string, string>(forms[i], parts[i].Trim()));
                names[id] = entry;
                have.Add(id.ToLowerInvariant());
                applied++;
            }
        }
        File.WriteAllText(path, NamesFile.Write(names), new System.Text.UTF8Encoding(false));
        Console.WriteLine($"names.toml: {applied} drafts applied, {rejected} left out (malformed, the same as the English, or a word of mixed scripts)");
        return 0;
    }
}
