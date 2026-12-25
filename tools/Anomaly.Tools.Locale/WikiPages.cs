using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Anomaly.Client.Shared.Guidebook;
using Anomaly.Core.Locale;

namespace Anomaly.Tools.Locale;

/// <summary>
/// <c>wiki-pages</c>: writes the <c>[pages]</c> of a language's <c>guidebook.toml</c>, the title each of the guidebook's pages
/// (<see cref="GuidebookWikiPages"/>) has on the language's wiki, by asking that wiki. A page is found by its /tg/station title: the page itself,
/// where a redirect leads, or where the wiki's log says it was moved. An empty page is left out, and so is one that is still in English when the
/// language has letters of its own (the <c>layout</c> of its <c>language.toml</c>); the latter's title goes to <c>[untranslated]</c> when it is another
/// one, for the links to it. Only titles are written, nothing a page says.
/// </summary>
public static class WikiPages
{
    // Fewer letters of the text than this are no page; and the least share of the language's own letters for a page to count as translated.
    const int LeastLetters = 50;
    const double LeastShare = 0.1;

    public static int Run(string repo, string lang)
    {
        string folder = Path.Combine(repo, "godot", "assets", "locale", lang), file = Path.Combine(folder, "guidebook.toml");
        string toml = File.ReadAllText(file).Replace("\r\n", "\n");
        Dictionary<string, string> values = LocaleData.TomlLines(toml).Where(l => l.Table == null && l.Key != null).ToDictionary(l => l.Key, l => l.Value);
        string api = "https://" + values["host"] + values.GetValueOrDefault("api", "/api.php");
        HashSet<char> letters = [.. LocaleData.TomlLines(File.ReadAllText(Path.Combine(folder, "language.toml"))).Where(l => l.Key == "layout").SelectMany(l => l.Value).Where(c => char.IsLetter(c) && !char.IsAscii(c))];

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("AnomalyStation-Guidebook/1.0");
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        Dictionary<string, string> found = Find(http, api, GuidebookWikiPages.Titles, texts);

        // a page moved without a redirect: from title to title, as the wiki's log has it
        var moves = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (JsonElement query in Ask(http, api, ("list", "logevents"), ("letype", "move"), ("lelimit", "500"), ("leprop", "title|details")))
            foreach (JsonElement e in query.GetProperty("logevents").EnumerateArray())
                if (e.TryGetProperty("title", out JsonElement from) && e.TryGetProperty("params", out JsonElement p) && p.TryGetProperty("target_title", out JsonElement to))
                    moves.TryAdd(from.GetString(), to.GetString()); // the newest first
        var moved = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string title in GuidebookWikiPages.Titles.Where(t => !found.ContainsKey(t)))
        {
            string at = title;
            for (int hop = 0; hop < 10 && moves.TryGetValue(at, out string next); hop++) at = next;
            if (at != title) moved[title] = at;
        }
        Dictionary<string, string> foundMoved = Find(http, api, [.. moved.Values.Distinct()], texts);
        foreach ((string title, string to) in moved)
            if (foundMoved.TryGetValue(to, out string page) && page == to) found[title] = page; // a redirect there may since lead to something else

        var pages = new StringBuilder();
        var english = new List<string>();
        var untranslated = new StringBuilder();
        int kept = 0;
        foreach (string title in GuidebookWikiPages.Titles)
        {
            if (!found.TryGetValue(title, out string page)) continue;
            if (!Translated(texts[page], letters))
            {
                english.Add(title);
                if (page != title) untranslated.Append(Quote(title)).Append(" = ").Append(Quote(page)).Append('\n');
                continue;
            }
            pages.Append(Quote(title)).Append(" = ").Append(Quote(page)).Append('\n');
            kept++;
        }
        int table = toml.IndexOf("[pages]\n", StringComparison.Ordinal);
        File.WriteAllText(file, (table < 0 ? toml.TrimEnd() + "\n\n" : toml.Substring(0, table)) + "[pages]\n" + pages + "\n# Pages this wiki has in English only: links to them open the /tg/station wiki's page.\n[untranslated]\n" + untranslated);
        Console.WriteLine($"{lang}: {kept} of {GuidebookWikiPages.Titles.Length} pages; {english.Count} empty or not translated: {string.Join("; ", english)}");
        Console.WriteLine($"not on the wiki: {string.Join("; ", GuidebookWikiPages.Titles.Where(t => !found.ContainsKey(t)))}");
        return 0;
    }

    static bool Translated(string wikitext, HashSet<char> own)
    {
        string text = Regex.Replace(wikitext, @"\[\[[^\]|]*:[^\]]*\]\]|<!--.*?-->|<[^>]*>|https?://\S+|(?:style|class)=""[^""]*""", " ", RegexOptions.Singleline);
        int all = text.Count(char.IsLetter), ours = text.Count(c => own.Contains(char.ToLowerInvariant(c)));
        return all >= LeastLetters && (own.Count == 0 || ours >= all * LeastShare);
    }

    // each title's page (through a redirect), with the page's wikitext put in texts
    static Dictionary<string, string> Find(HttpClient http, string api, IReadOnlyList<string> titles, Dictionary<string, string> texts)
    {
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string[] chunk in titles.Chunk(50))
        {
            var renamed = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (JsonElement query in Ask(http, api, ("titles", string.Join("|", chunk)), ("redirects", "1"), ("prop", "revisions"), ("rvprop", "content"), ("rvslots", "main")))
            {
                foreach (string list in new[] { "normalized", "redirects" })
                    if (query.TryGetProperty(list, out JsonElement entries))
                        foreach (JsonElement e in entries.EnumerateArray()) renamed[e.GetProperty("from").GetString()] = e.GetProperty("to").GetString();
                foreach (JsonElement page in query.GetProperty("pages").EnumerateArray())
                    if (page.TryGetProperty("revisions", out JsonElement revisions))
                        texts[page.GetProperty("title").GetString()] = revisions[0].GetProperty("slots").GetProperty("main").GetProperty("content").GetString();
            }
            foreach (string title in chunk)
            {
                string at = title;
                for (int hop = 0; hop < 3 && renamed.TryGetValue(at, out string to); hop++) at = to;
                if (texts.ContainsKey(at)) found[title] = at;
            }
        }
        return found;
    }

    // the "query" of each answer of an action=query, its continued answers included, one request at a time
    static IEnumerable<JsonElement> Ask(HttpClient http, string api, params (string Key, string Value)[] parameters)
    {
        Dictionary<string, string> next = [];
        do
        {
            System.Threading.Thread.Sleep(500);
            string url = api + "?" + string.Join("&", parameters.Select(p => (p.Key, p.Value)).Concat(next.Select(p => (p.Key, p.Value)))
                .Append(("action", "query")).Append(("format", "json")).Append(("formatversion", "2")).Select(p => p.Item1 + "=" + Uri.EscapeDataString(p.Item2)));
            using JsonDocument doc = JsonDocument.Parse(http.GetStringAsync(url).GetAwaiter().GetResult());
            JsonElement root = doc.RootElement.Clone();
            if (root.TryGetProperty("error", out JsonElement error)) throw new InvalidDataException("the wiki says: " + error);
            if (root.TryGetProperty("query", out JsonElement query)) yield return query;
            next = root.TryGetProperty("continue", out JsonElement more) ? more.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.ToString()) : [];
        }
        while (next.Count > 0);
    }

    static string Quote(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
}
