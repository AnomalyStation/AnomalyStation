using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Guidebook;

namespace Anomaly.Server.Tests.Client.Guidebook;

/// <summary>
/// The wiki of a language (docs/ai/specs/guidebook.md, "The wiki of a language"): what a <c>guidebook.toml</c> may say, the download of a wiki
/// whose namespaces and titles are not English, in a folder of its own, and the English pages that stand for those it lacks. The wiki is made
/// up here, in the shape of a Russian MediaWiki's answers; nothing goes to the network.
/// </summary>
public class LanguageWikiTests
{
    private const string Toml = """
        name = "вики Проба"
        host = "wiki.example.org"
        articles = "/index.php/"
        [pages]
        "Chemist" = "Химик"
        "Chemistry Lab" = "Химик"
        "Space Law" = "Закон"
        "Warden" = "Нет такой"
        [untranslated]
        "MetaStation" = "Мета"
        """;

    private static readonly WikiSource Source = WikiSource.Read("ru", Toml);

    private sealed class RussianWiki : HttpMessageHandler
    {
        public readonly System.Collections.Concurrent.ConcurrentQueue<Uri> Asked = new();

        private static readonly Dictionary<string, (string Html, string Category, string Alias)> Pages = new()
        {
            ["Химик"] = ("<div class=\"mw-parser-output\"><p>Варит зелья. Чти <a href=\"/index.php/%D0%97%D0%B0%D0%BA%D0%BE%D0%BD#%D0%9A%D1%80%D0%B0%D0%B6%D0%B0\">закон</a>"
                + ", <a href=\"https://wiki.example.org/index.php/Space_Law\" class=\"mw-redirect\">его же</a>"
                + ", <a href=\"/index.php?title=%D0%9D%D0%B5%D1%82&amp;action=edit&amp;redlink=1\" class=\"new\">ничего</a>"
                + " и <a href=\"https://evil.example/index.php/%D0%97%D0%B0%D0%BA%D0%BE%D0%BD\">чужое</a>.</p>"
                + "<p><a href=\"/index.php/%D0%A4%D0%B0%D0%B9%D0%BB:Gavel.png\" class=\"mw-file-description\"><img src=\"/images/thumb/9/97/Gavel.png/16px-Gavel.png\" width=\"16\" height=\"16\"/></a>"
                + "<a href=\"/index.php?title=%D0%A1%D0%BB%D1%83%D0%B6%D0%B5%D0%B1%D0%BD%D0%B0%D1%8F:%D0%97%D0%B0%D0%B3%D1%80%D1%83%D0%B7%D0%BA%D0%B0&amp;wpDestFile=Lost.png\" class=\"new\">Файл:Lost.png</a></p></div>", "Jobs", "Chemist"),
            ["Закон"] = ("<div class=\"mw-parser-output\"><p>Не укради, см. <a href=\"/index.php?title=MetaStation&amp;action=edit&amp;redlink=1\" class=\"new\">карту</a>, <a href=\"/index.php/%D0%9C%D0%B5%D1%82%D0%B0\">её же</a>, "
                + "<a href=\"/index.php/Major_Crimes#Theft\">кражи</a>, <a href=\"/index.php/Chemistry_Lab\">химию</a> и <a href=\"/index.php/%D0%9D%D0%B8%D0%B3%D0%B4%D0%B5\">нигде</a>.</p><h2><span class=\"mw-headline\" id=\"Кража\">Кража</span></h2><p>Пять минут.</p></div>", "Guides", "Space Law"),
        };

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            Asked.Enqueue(request.RequestUri);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = Answer(request.RequestUri) });
        }

        private static HttpContent Answer(Uri uri)
        {
            if (uri.AbsolutePath != "/api.php")
                return new ByteArrayContent(WikiFixture.Png(16, 16));
            Dictionary<string, string> q = uri.Query.TrimStart('?').Split('&').Select(p => p.Split('=')).ToDictionary(p => p[0], p => Uri.UnescapeDataString(p[1]));
            object answer = q["action"] == "parse"
                ? new { parse = new { title = q["page"], text = Pages[q["page"]].Html, categories = Array.Empty<object>() } }
                : q["prop"] == "imageinfo"
                ? new { query = new { pages = q["titles"].Split('|').Select(t => new { ns = 6, title = "Файл:" + t.Substring(5),
                    imageinfo = new[] { new { width = 16, height = 16, thumburl = "https://wiki.example.org/images/9/97/" + t.Substring(5) } } }) } }
                : new { query = new { pages = q["titles"].Split('|').Select(t => Pages.TryGetValue(t, out var p)
                    ? (object)new { ns = 0, title = t, revisions = new[] { new { timestamp = "2026-05-06T07:08:09Z" } }, categories = new[] { new { ns = 14, title = "Категория:" + p.Category } },
                        redirects = new[] { new { ns = 0, title = p.Alias } } }
                    : new { ns = 0, title = t, missing = true }) } };
            return new StringContent(JsonSerializer.Serialize(answer), Encoding.UTF8, "application/json");
        }
    }

    private static string NewRoot()
    {
        string root = Path.Combine(Path.GetTempPath(), "anomaly-guidebook-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    private static async Task<GuidebookData> Reload(GuidebookWiki wiki)
    {
        await wiki.StartLoading(KeyBindings.Defaults(), ControlPreset.Default, new List<GuidebookSetting>(), null);
        GuidebookLoaded loaded = wiki.TakeLoaded();
        Assert.Null(loaded.WikiError);
        return loaded.Data;
    }

    private static async Task Finish(GuidebookWiki wiki)
    {
        while (wiki.StepDownload() is var step && step != WikiDownloadStep.Finished)
        {
            Assert.Equal(WikiDownloadStep.Running, step);
            await Task.Delay(5);
        }
    }

    [Fact]
    public async Task A_wiki_in_another_language_is_downloaded_into_a_folder_of_its_own()
    {
        string root = NewRoot();
        var handler = new RussianWiki();
        using (var client = new WikiClient(handler, TimeSpan.Zero, source: Source))
        {
            WikiIndexResult result = await new WikiDownloader(client, WikiFixture.Picture).RunIndexAsync(root, "2026-12-24", CancellationToken.None);
            Assert.Equal((2, 2, 0), (result.Index.Pages.Count, result.Downloaded, result.Failed));
            WikiPageResult page = await new WikiDownloader(client, WikiFixture.Picture).RunPageAsync(root, "Химик", CancellationToken.None);
            Assert.Equal((1, 0), (page.Pictures, page.SkippedPictures));
        }
        Assert.All(handler.Asked, u => Assert.Equal("wiki.example.org", u.Host));
        Assert.Equal(new[] { "wiki-ru" }, Directory.GetDirectories(root).Select(Path.GetFileName));
        GuidebookData data = GuidebookData.Load(Source.FolderIn(root));
        Assert.Equal(new[] { ("Закон", "Guides"), ("Химик", "Jobs") }, data.Index.Pages.Select(p => (p.Title, p.Group)));
        Assert.Equal(new[] { "Нет такой: not on the wiki" }, data.Index.Skipped);
        // two titles that a safe file name makes the same keep files of their own, whatever else is listed
        string file = data.Index.Pages[1].File;
        Assert.Matches("^_[0-9A-F]{8}$", file);
        GuidebookIndex alone = new GuidebookBuilder(new[] { new WikiPage("Химик", "", "", "", Array.Empty<string>()) }, new Dictionary<string, string>(), Source).BuildIndex("2026-12-24");
        Assert.Equal(file, alone.Pages[0].File);

        GuidebookPage chemist = data.Pages[1];
        string text = string.Concat(chemist.Sections.Select(s => s.Text));
        Assert.Contains("[url=gb:Закон#Кража]закон[/url], [url=gb:Закон]его же[/url], [url=gb:Нет]ничего[/url] и чужое.", text);
        Assert.Contains("[img width=16 height=16]res://guidebook-wiki-ru/images/Gavel_", text);
        Assert.DoesNotContain("Lost.png", text);
        Assert.Equal("From the вики Проба: \"Химик\" (https://wiki.example.org/index.php/%D0%A5%D0%B8%D0%BC%D0%B8%D0%BA). The wiki names no licence; wording unchanged, formatted for the game.", chemist.Foot);
        Directory.Delete(root, true);
    }

    [Fact]
    public async Task English_pages_stand_for_those_the_languages_wiki_lacks_and_each_page_downloads_from_its_own_wiki()
    {
        string root = NewRoot();
        var (tg, russian) = (new WikiFixture(), new RussianWiki());
        WikiClient Client(WikiSource source) => new(source == WikiSource.Tg ? tg : russian, TimeSpan.Zero, source: source);
        using (WikiClient english = Client(WikiSource.Tg))
            await new WikiDownloader(english, WikiFixture.Picture, WikiFixture.Titles).RunIndexAsync(root, "2026-12-01", CancellationToken.None);

        var wiki = new GuidebookWiki(root, WikiFixture.Picture, Client, WikiFixture.Titles);
        Assert.True(wiki.Use(Source));
        Assert.False(wiki.Use(WikiSource.Read("ru", Toml)));

        // nothing downloaded in the language yet: every English page, and the panel offers the language's
        GuidebookData data = await Reload(wiki);
        Assert.Contains("Chemist", data.Index.Pages.Select(p => p.Title));
        WikiPanelView panel = wiki.Panel(data);
        Assert.Equal((GuidebookWiki.DownloadButton, true, "4 guides in English from wiki.tgstation13.org.", null), (panel.Button, panel.Highlight, panel.Text, panel.Delete));

        tg.Requests.Clear();
        Assert.True(wiki.StartDownload("2026-12-24"));
        await Finish(wiki);
        // of the English pages only those that failed before are asked for again: the others are on disk, or there in Russian
        Assert.Equal(new[] { "Broken page", "Huge page" }, Parsed(tg));
        data = await Reload(wiki);
        string[] titles = data.Index.Pages.Where(p => p.Wiki != null).Select(p => p.Title).ToArray();
        Assert.Equal(new[] { "Закон", "Химик", "Broken page", "Evil page", "Huge page", "MetaStation" }, titles); // Chemist and Space Law are there in Russian
        panel = wiki.Panel(data);
        Assert.Equal("2 guides from wiki.example.org, downloaded on 2026-12-24. 2 guides in English from wiki.tgstation13.org.", panel.Text);
        Assert.Contains("AI Chamber: not in this language", data.Index.Skipped);
        Assert.DoesNotContain(data.Index.Skipped, s => s.StartsWith("MetaStation:", StringComparison.Ordinal) || s.StartsWith("Chemist:", StringComparison.Ordinal));

        // a link of an English page, or a bookmark set in English, opens the language's page
        var nav = new GuidebookNavigator(data);
        Assert.True(nav.Follow("gb:Space Law"));
        Assert.Equal("Закон", data.Index.Pages[nav.Page].Title);

        // each page's pictures come from its own wiki and are read from its folder
        int before = russian.Asked.Count;
        Assert.True(wiki.StartPageDownload("MetaStation"));
        await Finish(wiki);
        Assert.Equal(before, russian.Asked.Count);
        Assert.True(wiki.StartPageDownload("Химик"));
        await Finish(wiki);
        data = await Reload(wiki);
        foreach (string title in new[] { "MetaStation", "Химик" })
        {
            string text = string.Concat(data.Pages.Single(p => p.Title == title).Sections.Select(s => s.Text));
            string path = System.Text.RegularExpressions.Regex.Match(text, @"\[img[^\]]*\]([^\[]*)\[/img\]").Groups[1].Value;
            Assert.True(File.Exists(wiki.PictureFile(path)), title + ": " + path);
        }
        Assert.Null(wiki.PictureFile("res://guidebook-wiki-ru/images/../index.json"));

        // Delete takes the language's download and the English pages that came with it
        wiki.PressDelete();
        Assert.True(wiki.PressDelete());
        Assert.Empty(Directory.GetDirectories(root));
        Directory.Delete(root, true);
    }

    // the pages whose text a wiki was asked for
    private static string[] Parsed(WikiFixture wiki) =>
        wiki.Requests.Select(r => r.Uri.Query).Where(q => q.Contains("action=parse")).Select(q => Uri.UnescapeDataString(q.Split("page=")[1].Split('&')[0])).Order(StringComparer.Ordinal).ToArray();

    private static string TextOf(GuidebookData data, string title) => string.Concat(data.Pages.Single(p => p.Title == title).Sections.Select(s => s.Text));

    [Fact]
    public async Task One_download_brings_the_languages_pages_and_the_english_ones_it_lacks()
    {
        string root = NewRoot();
        var (tg, russian) = (new WikiFixture { Delay = TimeSpan.FromMilliseconds(15) }, new RussianWiki());
        var wiki = new GuidebookWiki(root, WikiFixture.Picture, source => new WikiClient(source == WikiSource.Tg ? tg : russian, TimeSpan.Zero, source: source), WikiFixture.Titles);
        wiki.Use(Source);
        GuidebookData data = await Reload(wiki);
        Assert.True(wiki.StartDownload("2026-12-24"));
        var (lines, last) = (new List<string>(), 0f);
        while (wiki.StepDownload() is var step && step != WikiDownloadStep.Finished)
        {
            Assert.Equal(WikiDownloadStep.Running, step);
            WikiPanelView view = wiki.Panel(data);
            lines.Add(view.Text);
            Assert.InRange(view.Fill, 0, 1);
            last = view.Fill;
            await Task.Delay(1);
        }
        Assert.True(last >= 0.5f); // the English pages are the bar's second half
        Assert.Contains(lines, l => l.EndsWith(" of 4 guides in English from wiki.tgstation13.org", StringComparison.Ordinal));
        Assert.Equal(new[] { "Broken page", "Evil page", "Huge page", "MetaStation" }, Parsed(tg)); // not Chemist and Space Law

        data = await Reload(wiki);
        Assert.Equal("2 guides from wiki.example.org, downloaded on 2026-12-24. 2 guides in English from wiki.tgstation13.org.", wiki.Panel(data).Text);
        GuidebookPageInfo meta = data.Index.Pages.Single(p => p.Title == "MetaStation");
        Assert.Contains("From the /tg/station wiki: \"MetaStation\"", meta.Wiki.Foot(meta.Title, meta.Url));
        Assert.Contains("CC BY-NC-SA 4.0", meta.Wiki.Foot(meta.Title, meta.Url));

        // the Russian page's links: to the English page by its name and by its Russian one, to the Russian page an English name or redirect means, to nothing
        string law = TextOf(data, "Закон");
        Assert.Contains("[url=gb:MetaStation]карту[/url], [url=gb:MetaStation]её же[/url], [url=gb:Закон#Theft]кражи[/url], [url=gb:Химик]химию[/url] и нигде.", law);
        Assert.Contains("ничего и чужое.", TextOf(data, "Химик"));
        var nav = new GuidebookNavigator(data);
        Assert.True(nav.Follow("gb:MetaStation"));
        Assert.Same(WikiSource.Tg, data.Index.Pages[nav.Page].Wiki);

        // in English later: every page is listed, and the download asks only for those not here (and the ones that failed)
        wiki.Use(WikiSource.Tg);
        data = await Reload(wiki);
        Assert.Equal("2 of 6 guides from wiki.tgstation13.org, downloaded on 2026-12-24.", wiki.Panel(data).Text);
        tg.Requests.Clear();
        Assert.True(wiki.StartDownload("2026-12-25"));
        await Finish(wiki);
        Assert.Equal(new[] { "Broken page", "Chemist", "Huge page", "Space Law" }, Parsed(tg));
        Directory.Delete(root, true);
    }

    [Fact]
    public async Task A_download_stopped_at_the_english_pages_leaves_the_languages()
    {
        string root = NewRoot();
        var (tg, russian) = (new WikiFixture(), new RussianWiki());
        var wiki = new GuidebookWiki(root, WikiFixture.Picture, source => new WikiClient(source == WikiSource.Tg ? tg : russian, TimeSpan.Zero, source: source), WikiFixture.Titles);
        wiki.Use(Source);
        tg.ApiStatus = HttpStatusCode.TooManyRequests;
        Assert.True(wiki.StartDownload("2026-12-24"));
        while (wiki.Downloading && wiki.StepDownload() == WikiDownloadStep.Running)
            await Task.Delay(5);
        Assert.True(wiki.NoteIsError);
        GuidebookData data = await Reload(wiki);
        Assert.Equal("2 guides from wiki.example.org, downloaded on 2026-12-24.", wiki.Panel(data).Text);
        Assert.Contains("см. карту, её же, кражи, [url=gb:Химик]химию[/url] и нигде.", TextOf(data, "Закон")); // no English page to open
        Assert.Contains("MetaStation: not in this language", data.Index.Skipped);
        Directory.Delete(root, true);
    }

    [Fact]
    public async Task A_page_left_out_because_another_wiki_has_it_is_still_seen_to_have_changed()
    {
        string root = NewRoot(), folder = WikiSource.Tg.FolderIn(root);
        var tg = new WikiFixture();
        using var client = new WikiClient(tg, TimeSpan.Zero);
        var downloader = new WikiDownloader(client, WikiFixture.Picture, new[] { "Chemist", "Space Law" });
        await downloader.RunIndexAsync(root, "2026-12-01", CancellationToken.None);
        string file = Path.Combine(folder, "index.json");
        File.WriteAllText(file, File.ReadAllText(file).Replace("2026-07-26", "2020-01-01")); // Chemist's text on disk is of an earlier edit

        WikiIndexResult result = await downloader.RunIndexAsync(root, "2026-12-02", CancellationToken.None, new[] { "Chemist" });
        Assert.Equal((0, 1, 1, 0), (result.Downloaded, result.Kept, result.Covered, result.Failed));
        Assert.Equal("2020-01-01", result.Index.Pages.Single(p => p.Title == "Chemist").Modified);
        result = await downloader.RunIndexAsync(root, "2026-12-03", CancellationToken.None);
        Assert.Equal((1, 1, 0, 0), (result.Downloaded, result.Kept, result.Covered, result.Failed));
        Directory.Delete(root, true);
    }

    [Fact]
    public void A_language_that_names_no_wiki_keeps_the_english_one_and_a_bad_file_is_refused()
    {
        string folder = NewRoot();
        Assert.Same(WikiSource.Tg, WikiSource.Load(folder));
        Directory.Delete(folder, true);
        foreach (string host in new[] { "", "localhost", "127.0.0.1", "[::1]", "a.example/x", "a.example:8080", "user@a.example" })
            Assert.Throws<FormatException>(() => WikiSource.Read("xx", Toml.Replace("wiki.example.org", host)));
        Assert.Throws<FormatException>(() => WikiSource.Read("xx", "host = \"wiki.example.org\""));
        Assert.Equal("wiki-.._.._x", WikiSource.Read("../../x", Toml).Folder); // one folder name, whatever the language's folder is called
    }

    [Fact]
    public void The_shipped_wikis_name_only_the_guidebooks_pages()
    {
        string root = Path.Combine(RepoRoot(), "godot", "assets", "locale");
        string[] files = Directory.GetFiles(root, WikiSource.FileName, SearchOption.AllDirectories);
        Assert.NotEmpty(files);
        foreach (string file in files)
        {
            WikiSource source = WikiSource.Load(Path.GetDirectoryName(file));
            Assert.Empty(source.Pages.Keys.Concat(source.Untranslated.Values).Except(GuidebookWikiPages.Titles));
            Assert.Empty(source.Pages.Keys.Intersect(source.Untranslated.Values));
            Assert.All(source.Titles, t => Assert.True(t.Length is > 0 and <= 255 && t.IndexOfAny(new[] { '|', '#', '[', ']' }) < 0, t)); // titles, never text
        }
    }

    private static string RepoRoot()
    {
        for (string dir = AppContext.BaseDirectory; dir != null; dir = Path.GetDirectoryName(dir))
            if (File.Exists(Path.Combine(dir, "AnomalyStation.sln")))
                return dir;
        throw new InvalidOperationException("AnomalyStation.sln not found above the tests");
    }
}
