using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Anomaly.Core.Locale;

namespace Anomaly.Tools.Locale;

/// <summary>
/// Fills the Russian files from BandaStation, a Russian fork of tgstation that replaces the English literals in place.
/// Its <c>ru_names</c> files become <c>names.toml</c>; every changed string literal of a <c>code/**/*.dm</c> file is
/// paired with the tg literal it replaced, converted to a template (<see cref="DmLiterals.Convert"/>) and kept when
/// the game has its English text as a key.
/// </summary>
public static class BandaImport
{
    const string Mark = "# BandaStation:";

    sealed class Counts
    {
        public int Files, HunksPaired, HunksSkipped, Pairs, Matched, Unmatched;
        public readonly SortedDictionary<string, int> Rejected = new(StringComparer.Ordinal);
        public readonly Dictionary<string, List<string>> Examples = new(StringComparer.Ordinal);
    }

    /// <summary>One hunk of a diff: the lines taken out and the lines put in.</summary>
    sealed class Hunk
    {
        public readonly List<string> Removed = new(), Added = new();
    }

    static readonly Regex Cyrillic = new("[Ѐ-ӿ]", RegexOptions.Compiled);

    public static int Run(string repo, string locale, string banda, string tg)
    {
        string ru = Path.Combine(locale, "ru"), templates = Path.Combine(locale, "templates");
        string translations = Path.Combine(banda, "modular_bandastation", "translations", "public");
        if (!Directory.Exists(banda) || !Directory.Exists(tg)) { Console.Error.WriteLine("BandaStation or tgstation folder not found; pass --banda and --tg"); return 2; }

        var pots = new Dictionary<char, HashSet<string>>
        {
            ['m'] = Keys(Path.Combine(templates, "messages.pot")),
            ['d'] = Keys(Path.Combine(templates, "descriptions.pot")),
            ['n'] = new HashSet<string>(Keys(Path.Combine(templates, "names.pot")), StringComparer.OrdinalIgnoreCase),
        };

        // names: every ru_names file in one
        string namesPath = Path.Combine(ru, "names.toml");
        var names = File.Exists(namesPath) ? NamesFile.Load(namesPath) : new Dictionary<string, NameForms>(StringComparer.Ordinal);
        foreach (string file in Directory.GetFiles(Path.Combine(translations, "ru_names"), "*.toml").OrderBy(f => f, StringComparer.Ordinal))
            foreach (var pair in NamesFile.Load(file)) names.TryAdd(pair.Key, pair.Value);
        var lower = new HashSet<string>(names.Keys, StringComparer.OrdinalIgnoreCase);
        Console.WriteLine($"names: {names.Count} entries, {pots['n'].Count(lower.Contains)} of the {pots['n'].Count} keys of names.pot");

        // pairs from the code
        var votes = new Dictionary<(char Target, string Key), List<(string Text, string Source)>>();
        var unmatched = new Dictionary<string, PoEntry>(StringComparer.Ordinal);
        var counts = new Counts();
        string codeRoot = Path.Combine(banda, "code");
        foreach (string file in Directory.EnumerateFiles(codeRoot, "*.dm", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
        {
            string rel = Path.GetRelativePath(banda, file).Replace('\\', '/');
            string original = Path.Combine(tg, rel);
            if (!File.Exists(original) || !Cyrillic.IsMatch(File.ReadAllText(file, Encoding.UTF8))) continue;
            counts.Files++;
            foreach (Hunk hunk in Hunks(Diff(original, file)))
                foreach (var (en, translated) in Pairing(hunk, counts))
                {
                    if (!Cyrillic.IsMatch(translated.Raw) || Cyrillic.IsMatch(en.Raw)) continue;
                    counts.Pairs++;
                    string text, key = en.Key();
                    try { text = DmLiterals.Convert(en, translated); }
                    catch (Reject r) { Reject(counts, r.Message, key + "  =>  " + translated.Raw); continue; }
                    text = FixLookalikes(text);
                    if (HalfTranslated(text)) { Reject(counts, "half translated", key + "  =>  " + translated.Raw); continue; }
                    Offer(pots, lower, votes, unmatched, counts, en.Assign, key, text, rel);
                }
        }

        // emotes, verbs and reagents
        int fromTables = 0;
        // the names of emotes are no key of the code (they are data of the emote types), yet the client shows them on
        // the action buttons and in the emote wheel: they go to a file of their own, which the game loads with the rest
        var extra = new PoFile { Header = "Content-Type: text/plain; charset=UTF-8\n" };
        foreach (string table in new[] { "ru_emotes.toml", "ru_verbs.toml", "ru_reagents.toml" })
            foreach (var (section, key, value) in NamesFile.TomlLines(File.ReadAllText(Path.Combine(translations, table), Encoding.UTF8)))
            {
                if (key == null || string.IsNullOrEmpty(value) || key.Length == 0) continue;
                char target = pots['m'].Contains(key) ? 'm' : pots['d'].Contains(key) ? 'd' : pots['n'].Contains(key) ? 'n' : '\0';
                if (target == '\0' && section == "emote_names")
                    extra.Entries.Add(new PoEntry { Id = key, Str = value, Comments = { "# BandaStation: modular_bandastation/translations/public/" + table } });
                if (target == '\0') continue;
                fromTables++;
                AddVote(votes, lower, target, key, value, "modular_bandastation/translations/public/" + table);
            }

        extra.Save(Path.Combine(ru, "extra.po"));

        // the names the code gave, then the .po files
        int filledNames = 0;
        foreach (var ((target, key), list) in votes.Where(v => v.Key.Target == 'n'))
            if (!lower.Contains(key)) { names[key] = new NameForms { Forms = { new KeyValuePair<string, string>("nominative", Winner(list).Text) } }; lower.Add(key); filledNames++; }
        File.WriteAllText(namesPath, NamesFile.Write(names), new UTF8Encoding(false));
        int filledMessages = Fill(Path.Combine(ru, "messages.po"), votes, 'm');
        int filledDescriptions = Fill(Path.Combine(ru, "descriptions.po"), votes, 'd');

        string unmatchedPath = Path.Combine(repo, "build", "locale", "banda-unmatched.po");
        Directory.CreateDirectory(Path.GetDirectoryName(unmatchedPath));
        var unmatchedFile = new PoFile { Header = "Content-Type: text/plain; charset=UTF-8\n" };
        unmatchedFile.Entries.AddRange(unmatched.Values);
        unmatchedFile.Save(unmatchedPath);

        Console.WriteLine($"files compared: {counts.Files}; hunks paired {counts.HunksPaired}, skipped {counts.HunksSkipped}; pairs {counts.Pairs}");
        Console.WriteLine($"rejected: {counts.Rejected.Values.Sum()}, matched keys: {counts.Matched}, unmatched pairs: {counts.Unmatched} ({unmatched.Count} distinct, in {unmatchedPath})");
        foreach (var reason in counts.Rejected.OrderByDescending(r => r.Value))
        {
            Console.WriteLine($"  {reason.Value,6}  {reason.Key}");
            foreach (string example in counts.Examples[reason.Key]) Console.WriteLine("          " + example);
        }
        Console.WriteLine($"tables: {fromTables} keys match; filled: messages.po {filledMessages}, descriptions.po {filledDescriptions}, names.toml +{filledNames} from names");
        return 0;
    }

    static HashSet<string> Keys(string pot) => new(PoFile.Load(pot).Entries.Select(e => e.Id), StringComparer.Ordinal);

    static void Reject(Counts counts, string reason, string example)
    {
        counts.Rejected[reason] = counts.Rejected.GetValueOrDefault(reason) + 1;
        if (!counts.Examples.TryGetValue(reason, out var list)) counts.Examples[reason] = list = new List<string>();
        if (list.Count < 2) list.Add(example);
    }

    /// <summary>Routes a converted pair to the file whose template has its key, or to the unmatched list.</summary>
    static void Offer(Dictionary<char, HashSet<string>> pots, HashSet<string> lower, Dictionary<(char, string), List<(string, string)>> votes,
        Dictionary<string, PoEntry> unmatched, Counts counts, string assign, string key, string text, string source)
    {
        string shown = Extract.Shown(key);
        char target = '\0';
        if (assign == "name") { if (shown != null && !text.Contains('[') && pots['n'].Contains(shown)) { target = 'n'; key = shown; } }
        else if (assign == "desc") { if (shown != null && pots['d'].Contains(shown)) { target = 'd'; key = shown; } }
        else target = pots['m'].Contains(key) ? 'm' : pots['d'].Contains(key) ? 'd' : '\0';
        if (target == '\0')
        {
            counts.Unmatched++;
            unmatched.TryAdd(key, new PoEntry { Id = key, Str = text, Comments = { Mark + " " + source } });
            return;
        }
        counts.Matched++;
        AddVote(votes, lower, target, key, text, source);
    }

    static void AddVote(Dictionary<(char, string), List<(string, string)>> votes, HashSet<string> lower, char target, string key, string text, string source)
    {
        if (!votes.TryGetValue((target, key), out var list)) votes[(target, key)] = list = new List<(string, string)>();
        list.Add((text, source));
    }

    /// <summary>The most frequent text of the votes, the first of equals.</summary>
    static (string Text, string Source) Winner(List<(string Text, string Source)> list) =>
        list.GroupBy(v => v.Text).OrderByDescending(g => g.Count()).First().First();

    /// <summary>Sets the translation of every voted key in a .po file, except where somebody else has translated it. Returns how many were set.</summary>
    const string LatinLookalikes = "aceopxyABCEHKMOPTX", CyrillicLookalikes = "асеорхуАВСЕНКМОРТХ";
    static readonly Regex LetterRun = new(@"\p{L}+", RegexOptions.Compiled);

    /// <summary>
    /// A Latin letter typed inside a Russian word in place of the Cyrillic letter that looks the same ("улучшeно"
    /// with a Latin e) is made Cyrillic: the word reads the same, and searching and spell checking find it again.
    /// Words wholly in Latin letters are names and stay.
    /// </summary>
    static string FixLookalikes(string text) => LetterRun.Replace(text, m =>
    {
        string word = m.Value;
        if (!Cyrillic.IsMatch(word)) return word;
        var sb = new StringBuilder(word.Length);
        foreach (char c in word)
        {
            int at = c < 0x80 ? LatinLookalikes.IndexOf(c) : -1;
            sb.Append(at >= 0 ? CyrillicLookalikes[at] : c);
        }
        return sb.ToString();
    });

    static readonly Regex Slots = new(@"\[[^\]]*\]|<[^>]*>", RegexOptions.Compiled);
    static readonly Regex EnglishWord = new(@"(?<![A-Za-z])[a-z]{2,}(?![A-Za-z])", RegexOptions.Compiled);
    static readonly Regex AnyWord = new(@"[A-Za-zЀ-ӿ]{2,}", RegexOptions.Compiled);

    /// <summary>
    /// True for a text with English words left among the Russian: a line the translators changed only in part, or a
    /// hunk whose literals were paired wrongly. Words with a capital are not counted: names stay Latin.
    /// </summary>
    static bool HalfTranslated(string text)
    {
        string plain = Slots.Replace(text, " ");
        int english = EnglishWord.Matches(plain).Count;
        return english >= 2 && english * 4 >= AnyWord.Matches(plain).Count;
    }

    static int Fill(string path, Dictionary<(char Target, string Key), List<(string Text, string Source)>> votes, char target)
    {
        PoFile po = PoFile.Load(path);
        var byId = new Dictionary<string, PoEntry>(StringComparer.Ordinal);
        foreach (PoEntry e in po.Entries) if (e.Context == null) byId.TryAdd(e.Id, e);
        int filled = 0, cleared = 0;
        foreach (var ((t, key), list) in votes)
        {
            if (t != target || !byId.TryGetValue(key, out PoEntry entry)) continue;
            if (entry.Str.Length > 0 && !entry.Comments.Any(c => c.StartsWith(Mark, StringComparison.Ordinal))) continue;
            var (text, source) = Winner(list);
            entry.Comments.RemoveAll(c => c.StartsWith(Mark, StringComparison.Ordinal));
            entry.Fuzzy = false;
            // a translation that the check would flag (the source data differs in tags or arguments) stays empty
            if (Catalogs.Problems(key, text).Count > 0) { entry.Str = ""; cleared++; continue; }
            entry.Str = text;
            entry.Comments.Add(Mark + " " + source);
            filled++;
        }
        po.Save(path);
        if (cleared > 0) Console.WriteLine($"{Path.GetFileName(path)}: {cleared} left empty because the check flags them");
        return filled;
    }

    /// <summary>The literal pairs of a hunk: all by position when both sides have as many, else line by line when the lines are as many.</summary>
    static IEnumerable<(DmLiteral, DmLiteral)> Pairing(Hunk hunk, Counts counts)
    {
        List<DmLiteral> en = hunk.Removed.SelectMany(DmLiterals.Scan).ToList(), ru = hunk.Added.SelectMany(DmLiterals.Scan).ToList();
        if (en.Count == ru.Count) { counts.HunksPaired++; return en.Zip(ru); }
        if (hunk.Removed.Count == hunk.Added.Count)
        {
            var pairs = new List<(DmLiteral, DmLiteral)>();
            for (int i = 0; i < hunk.Removed.Count; i++)
            {
                List<DmLiteral> a = DmLiterals.Scan(hunk.Removed[i]), b = DmLiterals.Scan(hunk.Added[i]);
                if (a.Count == b.Count) pairs.AddRange(a.Zip(b));
            }
            counts.HunksPaired++;
            return pairs;
        }
        counts.HunksSkipped++;
        return Array.Empty<(DmLiteral, DmLiteral)>();
    }

    static IEnumerable<Hunk> Hunks(string diff)
    {
        Hunk hunk = null;
        foreach (string raw in diff.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.StartsWith("@@", StringComparison.Ordinal)) { if (hunk != null) yield return hunk; hunk = new Hunk(); }
            else if (hunk == null || line.Length == 0) continue;
            else if (line[0] == '-') hunk.Removed.Add(line.Substring(1));
            else if (line[0] == '+') hunk.Added.Add(line.Substring(1));
        }
        if (hunk != null) yield return hunk;
    }

    static string Diff(string original, string changed)
    {
        var info = new ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, StandardOutputEncoding = Encoding.UTF8 };
        foreach (string a in new[] { "-c", "core.autocrlf=false", "diff", "--no-index", "-U0", "--no-color", "--ignore-cr-at-eol", original, changed }) info.ArgumentList.Add(a);
        using Process git = Process.Start(info);
        git.ErrorDataReceived += (_, _) => { };
        git.BeginErrorReadLine();
        string output = git.StandardOutput.ReadToEnd();
        git.WaitForExit();
        return output;
    }
}
