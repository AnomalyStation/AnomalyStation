using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Anomaly.Core.DmShim;
using Anomaly.Core.Locale;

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
        /// <summary>The Fluent pattern as the file has it.</summary>
        public string Value
        {
            get { string body = string.Concat(Lines.Skip(Body)); return body.Substring(body.IndexOf('=') + 1).Trim(); }
        }
        public string Text => string.Concat(Lines);
    }

    public readonly List<Block> Blocks = new();
    public IEnumerable<Block> Entries => Blocks.Where(b => b.Name != null);

    static readonly Regex Start = new(@"^(-?[A-Za-z][A-Za-z0-9_-]*)[ \t]*=", RegexOptions.Compiled);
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

/// <summary>
/// The tool's commands for the messages named by keys: the English in <c>locale/en/&lt;group&gt;.ftl</c>, each
/// translation in <c>locale/&lt;code&gt;/&lt;group&gt;.ftl</c> (docs/ai/specs/localization.md).
/// </summary>
public static class Messages
{
    const string Machine = "# machine draft", Review = "# needs review";

    static IEnumerable<string> Languages(string repo, string only) =>
        Directory.GetDirectories(Path.Combine(repo, "locale")).Select(Path.GetFileName)
            .Where(c => c != "en" && (only == null || c == only)).OrderBy(c => c, StringComparer.Ordinal);

    // the groups of a language's folder; _obsolete holds what no longer has an English text
    static List<string> Groups(string folder) => !Directory.Exists(folder) ? new() :
        Directory.EnumerateFiles(folder, "*.ftl", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/'))
            .Where(g => !g.StartsWith("_obsolete/", StringComparison.Ordinal))
            .Select(g => g.Substring(0, g.Length - ".ftl".Length))
            .OrderBy(g => g, StringComparer.Ordinal).ToList();

    static string FileOf(string repo, string code, string group) => Path.Combine(repo, "locale", code, group + ".ftl");

    static Dictionary<string, FtlFile.Block> Entries(string path)
    {
        var entries = new Dictionary<string, FtlFile.Block>(StringComparer.Ordinal);
        if (File.Exists(path)) foreach (FtlFile.Block b in FtlFile.Load(path).Entries) entries.TryAdd(b.Name, b);
        return entries;
    }

    public static int Stats(string repo, string only)
    {
        var english = Groups(Path.Combine(repo, "locale", "en"))
            .ToDictionary(g => g, g => TextGroup.Parse(File.ReadAllText(FileOf(repo, "en", g)), null).Keys.ToList());
        int total = english.Values.Sum(k => k.Count);
        foreach (string code in Languages(repo, only))
        {
            int human = 0, machine = 0, review = 0;
            foreach (var (group, keys) in english)
            {
                var have = Entries(FileOf(repo, code, group));
                foreach (string key in keys)
                {
                    if (!have.TryGetValue(key, out FtlFile.Block entry)) continue;
                    if (entry.Comments.Contains(Machine)) machine++; else human++;
                    if (entry.Comments.Any(c => c.StartsWith(Review, StringComparison.Ordinal))) review++;
                }
            }
            Console.WriteLine($"{code} messages: {total} keys: {human} human, {machine} machine drafts, {total - human - machine} missing; {review} need review");
        }
        return 0;
    }

    static readonly Regex Argument = new(@"\$a([0-9]+)", RegexOptions.Compiled);

    // the highest argument the English uses; it may use them out of order, twice, or skip one
    static int Arguments((string Template, int[] Order) english) =>
        english.Order == null ? Regex.Matches(english.Template, @"\[\]").Count : english.Order.Max() + 1;

    /// <summary>The problems of one translated pattern against its English text; empty when it is sound.</summary>
    static IEnumerable<string> Problems((string Template, int[] Order) english, string pattern)
    {
        int args = Arguments(english);
        foreach (Match m in Argument.Matches(pattern))
            if (int.Parse(m.Groups[1].Value) is var n && n > args) { yield return $"argument $a{n} but the English text has {args}"; break; }
        if (Catalogs.Tags(english.Template) != Catalogs.Tags(pattern)) yield return "HTML tags differ from the English text";
        if (Catalogs.Tokens(english.Template) != Catalogs.Tokens(pattern)) yield return "%TOKENS differ from the English text";
        if (Catalogs.MixedScript(pattern) is { } word) yield return "the word '" + word + "' mixes Latin letters with another script";
    }

    public static int Check(string repo, string only)
    {
        int bad = 0;
        void Bad(string what) { bad++; Console.WriteLine("messages: " + what); }
        var english = new Dictionary<string, Dictionary<string, (string Template, int[] Order)>>(StringComparer.Ordinal);
        var classes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string group in Groups(Path.Combine(repo, "locale", "en")))
        {
            string text = FtlFile.ReadText(FileOf(repo, "en", group));
            if (FtlFile.Parse(text).ToString() != text) Bad($"en/{group}: the tool does not write it back unchanged");
            var problems = new List<string>();
            english[group] = TextGroup.Parse(text, problems);
            foreach (string problem in problems) Bad($"en/{group}: {problem}");
            string name = AssignKeys.ClassName(group);
            if (!classes.TryAdd(name, group)) Bad($"en/{group} and en/{classes[name]} share the key class name {name}");
        }
        foreach (string code in Languages(repo, only))
        {
            var fluent = new FluentMessages(Path.Combine(repo, "locale", code), code, null);
            foreach (string group in Groups(Path.Combine(repo, "locale", code)))
            {
                string text = FtlFile.ReadText(FileOf(repo, code, group));
                FtlFile file = FtlFile.Parse(text);
                if (file.ToString() != text) Bad($"{code}/{group}: the tool does not write it back unchanged");
                fluent.Bundle(text, code + "/" + group);
                english.TryGetValue(group, out var keys);
                foreach (FtlFile.Block entry in file.Entries)
                {
                    if (keys == null || !keys.TryGetValue(entry.Name, out var source)) { Bad($"{code}/{group}/{entry.Name}: obsolete: run update"); continue; }
                    foreach (string problem in Problems(source, entry.Value))
                        Bad($"{code}/{group}/{entry.Name}: {problem}\n  en: {source.Template}\n  {code}: {entry.Value}");
                }
            }
            foreach (string problem in fluent.Problems) Bad(problem);
        }
        Console.WriteLine(bad == 0 ? "messages: no problems" : $"messages: {bad} problems");
        return bad == 0 ? 0 : 1;
    }

    // git's answer, or null when it fails
    static string Git(string repo, params string[] args)
    {
        var start = new ProcessStartInfo("git") { RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
        start.ArgumentList.Add("-C");
        start.ArgumentList.Add(repo);
        foreach (string a in args) start.ArgumentList.Add(a);
        using Process git = Process.Start(start);
        string output = git.StandardOutput.ReadToEnd();
        git.WaitForExit();
        return git.ExitCode == 0 ? output : null;
    }

    /// <summary>
    /// Brings every language up to the English files: a translation of a key that is gone moves to
    /// <c>_obsolete</c>, one whose English changed since <paramref name="since"/> is marked for review.
    /// </summary>
    public static int Update(string repo, string only, string since)
    {
        // only the files that differ from the ref can hold a changed text
        string diff = Git(repo, "diff", "--name-only", "--no-renames", "--relative", "-z", since, "--", "locale/en");
        if (diff == null) { Console.Error.WriteLine($"messages: cannot compare locale/en with {since}; nothing changed"); return 2; }
        var differ = new HashSet<string>(diff.Split('\0', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
        var old = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        Dictionary<string, string> Old(string group)
        {
            if (!old.TryGetValue(group, out var texts))
            {
                old[group] = texts = new(StringComparer.Ordinal);
                string path = $"locale/en/{group}.ftl";
                // null: the file was not there at the ref
                if (differ.Contains(path) && Git(repo, "show", $"{since}:./{path}") is { } text)
                    foreach (FtlFile.Block b in FtlFile.Parse(text).Entries) texts.TryAdd(b.Name, b.Value);
            }
            return texts;
        }
        foreach (string code in Languages(repo, only))
        {
            int moved = 0, marked = 0, deleted = 0;
            foreach (string group in Groups(Path.Combine(repo, "locale", code)))
            {
                string path = FileOf(repo, code, group);
                FtlFile file = FtlFile.Load(path);
                var english = Entries(FileOf(repo, "en", group));
                var gone = file.Entries.Where(e => !english.ContainsKey(e.Name)).ToList();
                bool changed = gone.Count > 0;
                foreach (FtlFile.Block entry in file.Entries.Except(gone))
                {
                    if (!Old(group).TryGetValue(entry.Name, out string before) || before == english[entry.Name].Value) continue;
                    if (entry.Comments.Any(c => c.StartsWith(Review, StringComparison.Ordinal))) continue;    // the oldest text is kept
                    entry.Lines.Insert(entry.Body++, $"{Review}: the English was \"{Regex.Replace(before, @"\s*\n\s*", " ")}\"\n");
                    marked++;
                    changed = true;
                }
                if (!changed) continue;
                if (gone.Count > 0)
                {
                    // written before it is taken out of its file, so a failure between the two loses nothing
                    FtlFile.Append(FileOf(repo, code, "_obsolete/" + group), string.Concat(gone.Select(e => e.Text.TrimEnd() + "\n")));
                    file.Blocks.RemoveAll(gone.Contains);
                    moved += gone.Count;
                }
                if (file.Entries.Any()) FtlFile.Write(path, file.ToString());
                else { File.Delete(path); deleted++; }
            }
            Console.WriteLine($"{code} messages: {moved} moved to _obsolete, {marked} marked for review, {deleted} empty files deleted (English compared with {since})");
        }
        return 0;
    }

    const string ListHelp =
        "# Messages to translate. An item: a number, a tab, the message's key, a tab, its English Fluent text.\n" +
        "# Answer in the file of the same name with .{0}.tsv in place of .en.tsv: a number, a tab, your Fluent pattern.\n" +
        "# A pattern of several lines (a selector) continues on indented lines, as in a .ftl file.\n" +
        "# Keep the arguments {{ $a1 }}, HTML tags and %TOKENS. CASE($a1, \"acc\"), GENDER($a1), CAPITALIZE(...) may be used.\n";

    public static int DraftExport(string repo, string code, string outFolder, int size)
    {
        Directory.CreateDirectory(outFolder);
        // a new numbering would put answers given for the old one on other keys
        if (Directory.GetFiles(outFolder, $"messages.*.{code}.tsv").Length > 0)
        {
            Console.Error.WriteLine($"messages: {outFolder} holds answers (messages.*.{code}.tsv); apply and remove them first");
            return 2;
        }
        foreach (string stale in Directory.GetFiles(outFolder, "messages.*.en.tsv")) File.Delete(stale);
        var todo = new List<string>();
        foreach (string group in Groups(Path.Combine(repo, "locale", "en")))
        {
            var have = Entries(FileOf(repo, code, group));
            foreach (FtlFile.Block e in FtlFile.Load(FileOf(repo, "en", group)).Entries)
                if (!have.ContainsKey(e.Name)) todo.Add($"{group}/{e.Name}\t{e.Value.Replace("\r", "")}");
        }
        int files = 0;
        for (int at = 0; at < todo.Count; at += size, files++)
            FtlFile.Write(Path.Combine(outFolder, $"messages.{files + 1:000}.en.tsv"),
                string.Format(ListHelp, code) + string.Concat(todo.Skip(at).Take(size).Select((t, i) => (at + i + 1) + "\t" + t + "\n")));
        Console.WriteLine($"messages: {todo.Count} keys without a {code} translation in {files} files under {outFolder}");
        return 0;
    }

    static readonly Regex Item = new(@"^([0-9]+)\t(.*)$", RegexOptions.Compiled);

    // the items of a list file: the number, and the rest of its line with the lines that continue it
    static IEnumerable<(string Number, string Text)> Items(string path)
    {
        string number = null;
        var text = new StringBuilder();
        foreach (string line in File.ReadLines(path))
        {
            Match m = Item.Match(line);
            if (m.Success)
            {
                if (number != null) yield return (number, text.ToString().Trim());
                number = m.Groups[1].Value;
                text.Clear().Append(m.Groups[2].Value);
            }
            else if (number != null && !line.StartsWith('#')) text.Append('\n').Append(line);
        }
        if (number != null) yield return (number, text.ToString().Trim());
    }

    public static int DraftApply(string repo, string code, string folder)
    {
        var fluent = new FluentMessages(Path.Combine(repo, "locale", code), code, null);
        var english = new Dictionary<string, Dictionary<string, (string Template, int[] Order)>>(StringComparer.Ordinal);
        var have = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var add = new SortedDictionary<string, StringBuilder>(StringComparer.Ordinal);
        int applied = 0, rejected = 0, kept = 0;
        foreach (string list in Directory.GetFiles(folder, "messages.*.en.tsv").OrderBy(f => f, StringComparer.Ordinal))
        {
            string draft = list.Substring(0, list.Length - "en.tsv".Length) + code + ".tsv";
            if (!File.Exists(draft)) continue;
            var ids = new Dictionary<string, string>();
            foreach (var (number, text) in Items(list)) ids[number] = text.Split('\t')[0];
            foreach (var (number, pattern) in Items(draft))
            {
                void Reject(string why) { rejected++; Console.WriteLine($"rejected {Path.GetFileName(draft)} {number}: {why}"); }
                if (!ids.TryGetValue(number, out string id)) { Reject("no such number in the English list"); continue; }
                int slash = id.LastIndexOf('/');
                string group = id.Substring(0, slash), name = id.Substring(slash + 1);
                if (!english.TryGetValue(group, out var keys))
                {
                    english[group] = keys = File.Exists(FileOf(repo, "en", group)) ? TextGroup.Parse(File.ReadAllText(FileOf(repo, "en", group)), null) : new();
                    have[group] = Entries(FileOf(repo, code, group)).Keys.ToHashSet();
                }
                if (!keys.TryGetValue(name, out var source)) { Reject(id + " is not an English key"); continue; }
                if (have[group].Contains(name)) { kept++; continue; }
                string entry = name + " = " + pattern + "\n";
                fluent.Problems.Clear();
                var bundle = fluent.Bundle(entry, id);
                var problems = fluent.Problems.ToList();
                if (pattern.Length == 0 || !bundle.HasMessage(name)) problems.Add("no text");
                if (FtlFile.Parse(entry).Blocks.Count != 1) problems.Add("a line that is not indented");
                if (pattern == source.Template) problems.Add("the same as the English");
                problems.AddRange(Problems(source, pattern));
                if (problems.Count > 0) { Reject(id + ": " + string.Join("; ", problems)); continue; }
                if (!add.TryGetValue(group, out StringBuilder lines)) add[group] = lines = new StringBuilder();
                lines.Append(Machine).Append('\n').Append(entry);
                have[group].Add(name);
                applied++;
            }
        }
        foreach (var (group, lines) in add) FtlFile.Append(FileOf(repo, code, group), lines.ToString());
        Console.WriteLine($"messages: {applied} drafts applied, {rejected} rejected, {kept} keys already translated");
        return 0;
    }
}
