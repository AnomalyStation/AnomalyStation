using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Anomaly.Core.DmShim;
using Anomaly.Core.Locale;

namespace Anomaly.Tools.Locale;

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

    internal static string FileOf(string repo, string code, string group) => Path.Combine(repo, "locale", code, group + ".ftl");

    static bool IsTypes(string group) => group.StartsWith("types/", StringComparison.Ordinal);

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
        var types = english.Where(g => IsTypes(g.Key)).SelectMany(g => g.Value).ToList();
        int descriptions = types.Count(k => k.EndsWith("--desc", StringComparison.Ordinal));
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
        Console.WriteLine($"of the keys {types.Count - descriptions} are names of types and {descriptions} are their descriptions");
        return 0;
    }

    static readonly Regex Tag = new(@"</?([a-zA-Z][a-zA-Z0-9]*)", RegexOptions.Compiled);
    static readonly Regex Token = new(@"%[A-Z][A-Z_]+%?", RegexOptions.Compiled);
    static readonly Regex Word = new(@"\p{L}+", RegexOptions.Compiled);

    // the HTML tags of a text, in one order, to compare two texts by
    // bold is left out: a translation may write a bold word itself where the English gets it as a value (EXAMINE_HINT)
    static string Tags(string s) => string.Join(",", Tag.Matches(s).Select(m => m.Value.ToLowerInvariant()).Where(t => t is not ("<b" or "</b")).OrderBy(t => t, StringComparer.Ordinal));

    // %PRONOUN_Their, %VICTIM and the like are filled in by the game's code after the text is made: they stay as they are
    static string Tokens(string s) => string.Join(",", Token.Matches(s).Select(m => m.Value).OrderBy(t => t, StringComparer.Ordinal));

    /// <summary>
    /// The first word of <paramref name="text"/> that has Latin letters and letters of another script together: a
    /// slip of the keyboard or a lookalike letter, which reads right and is found by no search. Null when there is none.
    /// </summary>
    static string MixedScript(string text)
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
        if (Tags(english.Template) != Tags(pattern)) yield return "HTML tags differ from the English text";
        if (Tokens(english.Template) != Tokens(pattern)) yield return "%TOKENS differ from the English text";
        if (MixedScript(pattern) is { } word) yield return "the word '" + word + "' mixes Latin letters with another script";
    }

    static readonly string[] Forms = { "gen", "dat", "acc", "ins", "pre" };

    // the genders a name may have in a language
    static string[] Genders(string repo, string code)
    {
        string file = Path.Combine(repo, "godot", "assets", "locale", code, "language.toml");
        var language = new LocaleData();
        if (File.Exists(file)) language.ReadLanguage(File.ReadAllText(file));
        return language.Genders;
    }

    /// <summary>
    /// The problems of a translated entry against its English text. Its attributes are the forms of a name or a word, each
    /// checked as the text is, and its gender. Any message may be a name: code makes names too ("frozen beaker").
    /// </summary>
    static IEnumerable<string> Problems((string Template, int[] Order) english, FtlFile.Block entry, string[] genders)
    {
        foreach (string problem in Problems(english, entry.Value)) yield return problem;
        foreach (var (name, value) in entry.Attributes)
            // a name around another one may take its gender: { GENDER($a1) }
            if (name == "gender") { if (!genders.Contains(value) && !value.StartsWith('{')) yield return $"the gender {value} is not one of the language's: {string.Join(" ", genders)}"; }
            else if (!Forms.Contains(name)) yield return "." + name + " is no form of a name: ." + string.Join(" .", Forms) + " .gender";
            else foreach (string problem in Problems(english, value)) yield return "." + name + ": " + problem;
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
            string[] genders = Genders(repo, code);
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
                    foreach (string problem in Problems(source, entry, genders))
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
    /// <c>_obsolete</c>, one whose English changed since <paramref name="since"/> is marked for review. A type's
    /// translation follows its English to another file of <c>types/</c>.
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
        // where the entry of a type is now: the type tool moves it when the type's generated code changes file
        var typeEntries = new Lazy<Dictionary<string, (string Group, string Value)>>(() =>
            Groups(Path.Combine(repo, "locale", "en")).Where(IsTypes)
                .SelectMany(g => Entries(FileOf(repo, "en", g)).Values.Select(e => (Group: g, Entry: e)))
                .GroupBy(e => e.Entry.Name).ToDictionary(e => e.Key, e => (e.First().Group, e.First().Entry.Value), StringComparer.Ordinal));
        // true when the English of the entry changed and the entry had no mark yet: the oldest text is kept
        static bool Mark(FtlFile.Block entry, string before, string now)
        {
            if (before == null || before == now || entry.Comments.Any(c => c.StartsWith(Review, StringComparison.Ordinal))) return false;
            entry.Lines.Insert(entry.Body++, $"{Review}: the English was \"{Regex.Replace(before, @"\s*\n\s*", " ")}\"\n");
            return true;
        }
        foreach (string code in Languages(repo, only))
        {
            int moved = 0, marked = 0, deleted = 0, followed = 0;
            foreach (string group in Groups(Path.Combine(repo, "locale", code)))
            {
                string path = FileOf(repo, code, group);
                FtlFile file = FtlFile.Load(path);
                var english = Entries(FileOf(repo, "en", group));
                var gone = file.Entries.Where(e => !english.ContainsKey(e.Name)).ToList();
                bool changed = gone.Count > 0;
                foreach (FtlFile.Block entry in file.Entries.Except(gone))
                {
                    if (!Mark(entry, Old(group).GetValueOrDefault(entry.Name), english[entry.Name].Value)) continue;
                    marked++;
                    changed = true;
                }
                if (!changed) continue;
                if (gone.Count > 0)
                {
                    foreach (FtlFile.Block entry in gone)
                    {
                        string target = "_obsolete/" + group;
                        if (IsTypes(group) && typeEntries.Value.TryGetValue(entry.Name, out var now) && !Entries(FileOf(repo, code, now.Group)).ContainsKey(entry.Name))
                        {
                            target = now.Group;
                            if (Mark(entry, Old(group).GetValueOrDefault(entry.Name), now.Value)) marked++;
                            followed++;
                        }
                        else moved++;
                        // written before it is taken out of its file, so a failure between the two loses nothing
                        FtlFile.Append(FileOf(repo, code, target), entry.Text.TrimEnd() + "\n");
                    }
                    file.Blocks.RemoveAll(gone.Contains);
                }
                if (file.Entries.Any()) FtlFile.Write(path, file.ToString());
                else { File.Delete(path); deleted++; }
            }
            Console.WriteLine($"{code} messages: {moved} moved to _obsolete, {followed} moved to the new file of their type, {marked} marked for review, {deleted} empty files deleted (English compared with {since})");
        }
        return 0;
    }

    // {0}: the language; {1}: its genders
    const string ListHelp =
        "# Messages to translate. An item: a number, a tab, the message's key, a tab, its English Fluent text.\n" +
        "# Answer in the file of the same name with .{0}.tsv in place of .en.tsv: a number, a tab, your Fluent pattern.\n" +
        "# A pattern of several lines (a selector) continues on indented lines, as in a .ftl file.\n" +
        "# Keep the arguments {{ $a1 }}, HTML tags and %TOKENS. CASE($a1, \"acc\"), GENDER($a1), WORD($a1), CAPITALIZE(...) may be used.\n" +
        "# Lines under an item that start with # are notes: the translation it has now, and where the code uses it.\n" +
        "# A name (types/... without --desc, misc/names/...) or a word (misc/zones/...) gives its other forms under its text, each on an indented line:\n" +
        "# .gen = ..., .dat, .acc, .ins, .pre, and .gender (one of: {1}). The marks \\improper and \\proper are left out.\n" +
        "# So does a text that the code gives a thing as its name (\"name = I18n...\" in the code): \"frozen {{ $a1 }}\" has .gen, .acc... with the value in them, and .gender = {{ GENDER($a1) }}.\n";

    // a translation under a list's item, as a note: its state, then its lines
    static string Note(FtlFile.Block entry)
    {
        string state = entry.Comments.Any() ? string.Join("; ", entry.Comments.Select(c => c.TrimStart('#', ' '))) : "human";
        return $"# now ({state}):\n" + string.Concat(string.Concat(entry.Lines.Skip(entry.Body)).TrimEnd().Split('\n').Select(l => "#     " + l.TrimEnd() + "\n"));
    }

    /// <summary>
    /// Writes the keys with no translation as numbered lists <c>&lt;name&gt;.NNN.en.tsv</c>. With <paramref name="keysFile"/> the keys it names
    /// instead (a key a line, then optionally a tab and a note such as a place in the code), each with the translation it has now.
    /// </summary>
    public static int DraftExport(string repo, string code, string outFolder, string name, int size, string only = null, string skip = null, string keysFile = null)
    {
        Directory.CreateDirectory(outFolder);
        // a new numbering would put answers given for the old one on other keys
        if (Directory.GetFiles(outFolder, $"{name}.*.{code}.tsv").Length > 0)
        {
            Console.Error.WriteLine($"messages: {outFolder} holds answers ({name}.*.{code}.tsv); apply and remove them first");
            return 2;
        }
        ILookup<string, string> chosen = keysFile == null ? null
            : File.ReadLines(keysFile).Where(l => l.Length > 0).Select(l => l.Split('\t', 2)).ToLookup(l => l[0], l => l.Length > 1 ? "# " + l[1] + "\n" : "");
        foreach (string stale in Directory.GetFiles(outFolder, $"{name}.*.en.tsv")) File.Delete(stale);
        var todo = new List<string>();
        foreach (string group in Groups(Path.Combine(repo, "locale", "en")))
        {
            // a part of the texts at a time (the interface first), and never what is not translated (admin and debug tools)
            if (only != null && !Regex.IsMatch(group, only, RegexOptions.IgnoreCase)) continue;
            if (skip != null && Regex.IsMatch(group, skip, RegexOptions.IgnoreCase)) continue;
            var have = Entries(FileOf(repo, code, group));
            foreach (FtlFile.Block e in FtlFile.Load(FileOf(repo, "en", group)).Entries)
            {
                string key = group + "/" + e.Name;
                if (chosen == null ? have.ContainsKey(e.Name) : !chosen.Contains(key)) continue;
                todo.Add($"{key}\t{e.Value.Replace("\r", "")}\n" + (chosen == null ? "" : (have.TryGetValue(e.Name, out FtlFile.Block now) ? Note(now) : "") + string.Concat(chosen[key])));
            }
        }
        int files = 0;
        for (int at = 0; at < todo.Count; at += size, files++)
            FtlFile.Write(Path.Combine(outFolder, $"{name}.{files + 1:000}.en.tsv"),
                string.Format(ListHelp, code, string.Join(" ", Genders(repo, code))) + string.Concat(todo.Skip(at).Take(size).Select((t, i) => (at + i + 1) + "\t" + t)));
        Console.WriteLine($"messages: {todo.Count} keys {(chosen == null ? $"without a {code} translation" : "of " + keysFile)} in {files} files under {outFolder}");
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

    /// <summary>
    /// Puts the answers to the lists named <paramref name="name"/> into the language's files as machine drafts. A key that has a
    /// translation keeps it, unless <paramref name="replace"/>: then the answer takes its place, and is a draft whoever wrote the old text.
    /// </summary>
    public static int DraftApply(string repo, string code, string folder, string name, bool replace)
    {
        var fluent = new FluentMessages(Path.Combine(repo, "locale", code), code, null);
        string[] genders = Genders(repo, code);
        var english = new Dictionary<string, Dictionary<string, (string Template, int[] Order)>>(StringComparer.Ordinal);
        var have = new Dictionary<string, Dictionary<string, FtlFile.Block>>(StringComparer.Ordinal);
        var changed = new Dictionary<string, FtlFile>(StringComparer.Ordinal);
        var add = new SortedDictionary<string, StringBuilder>(StringComparer.Ordinal);
        int applied = 0, replaced = 0, rejected = 0, kept = 0;
        foreach (string list in Directory.GetFiles(folder, name + ".*.en.tsv").OrderBy(f => f, StringComparer.Ordinal))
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
                string group = id.Substring(0, slash), key = id.Substring(slash + 1);
                if (!english.TryGetValue(group, out var keys))
                {
                    english[group] = keys = File.Exists(FileOf(repo, "en", group)) ? TextGroup.Parse(File.ReadAllText(FileOf(repo, "en", group)), null) : new();
                    have[group] = Entries(FileOf(repo, code, group));
                }
                if (!keys.TryGetValue(key, out var source)) { Reject(id + " is not an English key"); continue; }
                if (have[group].TryGetValue(key, out FtlFile.Block now) && !replace) { kept++; continue; }
                string entry = key + " = " + pattern + "\n";
                fluent.Problems.Clear();
                var bundle = fluent.Bundle(entry, id);
                var problems = fluent.Problems.ToList();
                if (pattern.Length == 0 || !bundle.HasMessage(key)) problems.Add("no text");
                FtlFile parsed = FtlFile.Parse(entry);
                if (parsed.Blocks.Count != 1) problems.Add("a line that is not indented");
                FtlFile.Block answer = parsed.Blocks[0];
                problems.AddRange(Problems(source, answer, genders));
                if (answer.Value == source.Template) problems.Add("the same as the English");
                if (problems.Count > 0) { Reject(id + ": " + string.Join("; ", problems)); continue; }
                if (now != null)
                {
                    // the same text given again is no edit: it stays whose it was
                    if (string.Concat(now.Lines.Skip(now.Body)).TrimEnd() == entry.TrimEnd()) { kept++; continue; }
                    if (!changed.TryGetValue(group, out FtlFile file)) changed[group] = file = FtlFile.Load(FileOf(repo, code, group));
                    FtlFile.Block old = file.Entries.First(b => b.Name == key);
                    old.Lines.Clear();
                    old.Lines.Add(Machine + "\n");
                    old.Lines.AddRange(answer.Lines);
                    old.Body = 1;
                    replaced++;
                    continue;
                }
                if (!add.TryGetValue(group, out StringBuilder lines)) add[group] = lines = new StringBuilder();
                lines.Append(Machine).Append('\n').Append(entry);
                have[group].Add(key, answer);
                applied++;
            }
        }
        foreach (var (group, file) in changed) FtlFile.Write(FileOf(repo, code, group), file.ToString());
        foreach (var (group, lines) in add) FtlFile.Append(FileOf(repo, code, group), lines.ToString());
        Console.WriteLine($"messages: {applied} drafts applied, {replaced} translations replaced, {rejected} rejected, {kept} keys kept as they were");
        return 0;
    }
}
