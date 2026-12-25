using System.IO;
using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Locale;
using Tx = Anomaly.Client.Texts.client_Shared_Guidebook_WikiSource;

namespace Anomaly.Client.Shared.Guidebook;

/// <summary>
/// A MediaWiki the guidebook downloads its guides from (docs/ai/specs/guidebook.md, "The wiki of a language"): where it is, what its pages
/// are called and the folder its download is kept in. The /tg/station wiki is <see cref="Tg"/>; a language names its own in the
/// <c>guidebook.toml</c> of its folder, and one that names none keeps tg's.
/// </summary>
public sealed class WikiSource
{
    /// <summary>The file in a language's folder that names its wiki.</summary>
    public const string FileName = "guidebook.toml";

    public static readonly WikiSource Tg = new()
    {
        Name = "/tg/station wiki", Host = "wiki.tgstation13.org", Licence = Tx.cc_by_nc_sa_4_0.Text, LicenceUrl = "https://creativecommons.org/licenses/by-nc-sa/4.0/",
        Titles = GuidebookWikiPages.Titles,
    };

    /// <summary>The wiki's name as the panel and a page's foot show it.</summary>
    public string Name { get; private init; } = "";
    /// <summary>Its host: the only one its download may ask.</summary>
    public string Host { get; private init; } = "";
    /// <summary>The path its page addresses start with.</summary>
    public string Articles { get; private init; } = "/";
    /// <summary>The path of its MediaWiki API.</summary>
    public string ApiPath { get; private init; } = "/api.php";
    /// <summary>The licence it names for its text; empty when it names none.</summary>
    public string Licence { get; private init; } = "";
    public string LicenceUrl { get; private init; } = "";
    /// <summary>The folder of its download under the guidebook's cache folder.</summary>
    public string Folder { get; private init; } = "wiki";
    /// <summary>The titles to download, as this wiki names them.</summary>
    public IReadOnlyList<string> Titles { get; private init; } = Array.Empty<string>();
    /// <summary>The guidebook's pages (by the /tg/station wiki's title) this wiki has, with its own title for each; empty for tg's.</summary>
    public IReadOnlyDictionary<string, string> Pages { get; private init; } = new Dictionary<string, string>();

    /// <summary>The guidebook's pages this wiki has in English only, by its own title for each: a link to one opens the /tg/station wiki's page.</summary>
    public IReadOnlyDictionary<string, string> Untranslated { get; private init; } = new Dictionary<string, string>();

    public Uri Api => new("https://" + Host + ApiPath);

    /// <summary>What the path of each of its pictures starts with in the pages' [img] tags (<see cref="GuidebookImages.ResPrefix"/> for tg's).</summary>
    public string ImagePrefix => "res://guidebook-" + Folder + "/images/";

    /// <summary>Its download's folder in the guidebook's cache folder <paramref name="root"/>.</summary>
    public string FolderIn(string root) => Path.Combine(root, Folder);

    /// <summary>Whether the guidebook may fetch <paramref name="uri"/>: HTTPS, the wiki's host, its default port, no user name in it.</summary>
    public bool Allows(Uri uri) =>
        uri != null && uri.IsAbsoluteUri && uri.Scheme == Uri.UriSchemeHttps && string.Equals(uri.Host, Host, StringComparison.OrdinalIgnoreCase)
        && uri.IsDefaultPort && uri.UserInfo.Length == 0;

    /// <summary>A page's address on the wiki, as the guidebook's attribution line names it.</summary>
    public string PageUrl(string title) =>
        "https://" + Host + Articles + string.Join("/", title.Replace(' ', '_').Split('/').Select(Uri.EscapeDataString)).Replace("%3A", ":");

    /// <summary>The guidebook's pages (by the /tg/station wiki's title) that a download of this wiki has, with the title each has there now.</summary>
    public Dictionary<string, string> PagesIn(GuidebookIndex index)
    {
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach ((string page, string title) in Pages)
            if (index.Find(title) is string now)
                found[page] = now;
        return found;
    }

    /// <summary>The attribution at a page's foot, in English (as the page's file keeps it) or in the client's language.</summary>
    public string Foot(string title, string url, bool translated = false)
    {
        TextKey key = Licence.Length > 0 ? Tx.foot : Tx.foot_no_licence;
        object[] args = Licence.Length > 0 ? new object[] { Name, title, url, Licence, LicenceUrl } : new object[] { Name, title, url };
        return translated ? Loc.T(key, args) : I18n.T(key, args);
    }

    /// <summary>The wiki the language in <paramref name="folder"/> names; <see cref="Tg"/> when it names none. A file that names no usable wiki is a <see cref="FormatException"/>.</summary>
    public static WikiSource Load(string folder)
    {
        string file = Path.Combine(folder, FileName);
        return File.Exists(file) ? Read(Path.GetFileName(folder.TrimEnd('/', '\\')), File.ReadAllText(file)) : Tg;
    }

    /// <summary>Reads a <c>guidebook.toml</c>: <c>name</c>, <c>host</c>, <c>articles</c>, <c>api</c>, <c>licence</c>, <c>licence_url</c> and the tables <c>[pages]</c> and <c>[untranslated]</c>.</summary>
    public static WikiSource Read(string language, string toml)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var pages = new Dictionary<string, string>(StringComparer.Ordinal);
        var untranslated = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach ((string table, string key, string value) in LocaleData.TomlLines(toml))
            if (key != null)
                (table == "pages" ? pages : table == "untranslated" ? untranslated : values)[key] = value;
        string Value(string key, string otherwise) => values.TryGetValue(key, out string v) && v.Length > 0 ? v : otherwise;
        string host = Value("host", "");
        // a public host name: no address, port, path or name of the player's own network
        if (Uri.CheckHostName(host) != UriHostNameType.Dns || !host.Contains('.'))
            throw new FormatException(FileName + ": host is not a wiki's host name");
        string articles = Value("articles", "/"), api = Value("api", "/api.php");
        if (articles[0] != '/' || api[0] != '/')
            throw new FormatException(FileName + ": articles and api start with /");
        if (pages.Count == 0 || pages.Count > GuidebookData.MaxPages)
            throw new FormatException(FileName + ": [pages] is empty or too long");
        return new WikiSource
        {
            Name = Value("name", host), Host = host, Articles = articles, ApiPath = api, Licence = Value("licence", ""), LicenceUrl = Value("licence_url", ""),
            // the language's code is its folder's name; made safe, it cannot lead out of the cache folder
            Folder = "wiki-" + GuidebookBuilder.SafeName(language),
            Titles = pages.Values.Distinct(StringComparer.Ordinal).ToList(), Pages = pages,
            Untranslated = untranslated.DistinctBy(p => p.Value).ToDictionary(p => p.Value, p => p.Key, StringComparer.Ordinal),
        };
    }
}
