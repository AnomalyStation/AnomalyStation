using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Tx = Anomaly.Client.Texts.client_Shared_Guidebook_GuidebookWiki;

namespace Anomaly.Client.Shared.Guidebook;

/// <summary>A finished load: the guidebook (the downloaded wiki, if any, and the game's own pages), its search, and why the download could not be read, if so.</summary>
public sealed record GuidebookLoaded(GuidebookData Data, GuidebookSearch Search, string WikiError, long Milliseconds);

/// <summary>What a download did since the last frame.</summary>
public enum WikiDownloadStep { Idle, Running, Cancelled, Failed, Finished }

/// <summary>
/// What the "/tg/station wiki" panel, or a page not downloaded yet, shows: its line (empty: none), its button (drawn in the accent colour when
/// <paramref name="Highlight"/>), the progress bar, a note (an error in the accent colour) and the panel's Delete button (null: none).
/// </summary>
public sealed record WikiPanelView(string Text, string Button, bool ButtonEnabled, bool ShowBar, float Fill, string Note, bool NoteIsError, bool Highlight = false,
    string Delete = null);

/// <summary>
/// The guidebook window's steps that need no engine (docs/ai/specs/guidebook.md, "Downloading"), which GuidebookWindow runs and the gameplay
/// test drives: what a load builds (the downloaded wiki from the cache folder, the game's own pages after it, the search index; off the main
/// thread), the "/tg/station wiki" panel's words and buttons, which download the contents and every guide's text or delete the download, and a
/// page's own Download, which downloads its pictures (or the page, when its text failed); one download at a time, started, cancelled and finished here (after which the window loads again). The window only polls it each frame and
/// draws what it says.
/// </summary>
public sealed class GuidebookWiki
{
    /// <summary>The guidebook's cache folder: the downloaded wiki is <c>wiki/</c> in it, another language's <c>wiki-CODE/</c> (<see cref="WikiSource.Folder"/>).</summary>
    public const string CacheFolder = "user://guidebook";

    public const string DownloadButton = "Get guides from the wiki", AgainButton = "Update the guides", CancelButton = "Cancel";
    public const string DeleteButton = "Delete the wiki", DeleteAgainButton = "Press again to delete";
    public const string DeleteText = "This deletes every guide and picture downloaded from the wiki.";
    public const string PageButton = "Download this guide", PicturesButton = "Download pictures";

    /// <summary>What a page whose pictures are not downloaded yet says above its text.</summary>
    public static string PicturesText(int missing) =>
        Loc.T(Tx.of_this_guide_not_downloaded_yet_once, missing, missing == 1 ? "picture" : "pictures", missing == 1 ? "is" : "are");

    private readonly Func<byte[], WikiPicture> _picture;
    private readonly Func<WikiSource, WikiClient> _client;
    private readonly IReadOnlyList<string> _titles;
    private Task<string> _download;
    private GuidebookData _loaded; // which wiki each page of the contents is from
    private CancellationTokenSource _cancel;

    /// <param name="root">The cache folder as a path on disk.</param>
    /// <param name="picture">A downloaded picture to the file to keep (the window's Godot Image code).</param>
    /// <param name="client">Makes the client a download from a wiki uses; null: the network.</param>
    /// <param name="titles">The pages the /tg/station wiki's contents list; null: all of them (<see cref="WikiSource.Titles"/>).</param>
    public GuidebookWiki(string root, Func<byte[], WikiPicture> picture, Func<WikiSource, WikiClient> client = null, IReadOnlyList<string> titles = null)
    {
        Root = root;
        _picture = picture;
        _client = client ?? (source => new WikiClient(source: source));
        _titles = titles;
    }

    public string Root { get; }
    /// <summary>The wiki of the client's language: what the panel downloads and deletes.</summary>
    public WikiSource Source { get; private set; } = WikiSource.Tg;
    public string Folder => Source.FolderIn(Root);

    /// <summary>Changes the wiki when the client's language did: a download under way is cancelled. True when it is another one, and the pages must load again.</summary>
    public bool Use(WikiSource source)
    {
        if (source.Folder == Source.Folder)
            return false;
        Cancel();
        Source = source;
        (Note, NoteIsError, PageNote, WikiError, ConfirmingDelete) = (null, false, null, null, false);
        return true;
    }

    /// <summary>The file of a picture's [img] path, in the folder of the wiki it is from; null for any other path.</summary>
    public string PictureFile(string resPath) =>
        GuidebookImages.FileOf(Folder, resPath, Source.ImagePrefix) ?? GuidebookImages.FileOf(WikiSource.Tg.FolderIn(Root), resPath, WikiSource.Tg.ImagePrefix);

    private WikiSource SourceOf(string title) => _loaded?.Index.Pages.Find(p => p.Title == title)?.Wiki ?? Source;

    // ---- loading

    /// <summary>The load under way (null when none).</summary>
    public Task<GuidebookLoaded> Loading { get; private set; }
    /// <summary>Why the last load could not read the downloaded wiki; null when it could, or there is none.</summary>
    public string WikiError { get; private set; }

    /// <summary>Starts a load off the calling thread with the game's own pages made from these (copies read on the main thread).</summary>
    public Task<GuidebookLoaded> StartLoading(KeyBindings keys, ControlPreset preset, List<GuidebookSetting> settings, string mapsFolder)
    {
        (string folder, WikiSource source, string english) = (Folder, Source, WikiSource.Tg.FolderIn(Root));
        return Loading = Task.Run(() => Load(folder, keys, preset, settings, mapsFolder, source, english));
    }

    /// <summary>The finished load, once (null while it runs or when there is none); a load that failed throws its error here.</summary>
    public GuidebookLoaded TakeLoaded()
    {
        if (Loading is not { IsCompleted: true } done)
            return null;
        Loading = null;
        GuidebookLoaded loaded = done.GetAwaiter().GetResult();
        (WikiError, _loaded) = (loaded.WikiError, loaded.Data);
        return loaded;
    }

    /// <summary>The downloaded wiki in <paramref name="folder"/> (none, or one that cannot be read: the game's own pages only) and the game's own pages.</summary>
    /// <param name="source">The wiki the folder is of; null: <see cref="WikiSource.Tg"/>.</param>
    /// <param name="english">The /tg/station wiki's folder: its pages, when downloaded, stand for those <paramref name="source"/> lacks.</param>
    public static GuidebookLoaded Load(string folder, KeyBindings keys, ControlPreset preset, List<GuidebookSetting> settings, string mapsFolder,
        WikiSource source = null, string english = null)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        GuidebookPage[] own =
        {
            GuidebookGenerated.Controls(keys, preset),
            GuidebookGenerated.Maps(GuidebookGenerated.ReadMaps(mapsFolder)),
            GuidebookGenerated.Settings(settings ?? new List<GuidebookSetting>()),
        };
        source ??= WikiSource.Tg;
        if (GuidebookData.Exists(folder) || (source != WikiSource.Tg && GuidebookData.Exists(english)))
        {
            try
            {
                // the downloaded part, its search index included: anything in it that fails leaves the game's own pages
                GuidebookData withWiki = GuidebookGenerated.Add(LoadWiki(folder, source, english), own);
                return new GuidebookLoaded(withWiki, new GuidebookSearch(withWiki), null, clock.ElapsedMilliseconds);
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                GuidebookData gameOnly = GuidebookGenerated.Add(GuidebookData.Empty(), own); // the panel offers the download again
                return new GuidebookLoaded(gameOnly, new GuidebookSearch(gameOnly), e.Message, clock.ElapsedMilliseconds);
            }
        }
        GuidebookData data = GuidebookGenerated.Add(GuidebookData.Empty(), own);
        return new GuidebookLoaded(data, new GuidebookSearch(data), null, clock.ElapsedMilliseconds);
    }

    private static GuidebookData LoadWiki(string folder, WikiSource source, string english)
    {
        GuidebookData own = GuidebookData.Exists(folder) ? GuidebookData.Load(folder) : null;
        foreach (GuidebookPageInfo info in own?.Index.Pages ?? new())
            info.Wiki = source;
        if (source == WikiSource.Tg)
            return own;
        GuidebookData tg = null;
        if (GuidebookData.Exists(english))
        {
            try
            {
                tg = GuidebookData.Load(english);
            }
            catch (Exception) when (own != null)
            {
                // the language's own pages can be read: they are shown without the English ones, whose download says so in English
            }
        }
        Dictionary<string, string> covered = own == null ? new(StringComparer.Ordinal) : source.PagesIn(own.Index);
        foreach ((string page, string title) in covered.ToArray())
            if (tg?.Index.Find(page) is string now)
                covered[now] = title; // the English page's name now, when that wiki renamed it
        // the English pages: all of them while the language's are not downloaded, then those the language's wiki does not have
        GuidebookIndex index = own?.Index ?? new GuidebookIndex { Groups = tg?.Index.Groups ?? new() };
        var pages = new List<GuidebookPage>(own?.Pages ?? Array.Empty<GuidebookPage>());
        var had = new HashSet<string>(index.Pages.Select(p => p.Title), StringComparer.OrdinalIgnoreCase);
        var added = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < (tg?.Pages.Count ?? 0); i++)
        {
            GuidebookPageInfo info = tg.Index.Pages[i];
            if (covered.ContainsKey(info.Title) || had.Contains(info.Title))
                continue;
            info.Wiki = WikiSource.Tg;
            index.Pages.Add(info);
            pages.Add(tg.Pages[i]);
            added.Add(info.Title);
        }
        if (own != null)
        {
            index.OtherTitles = covered;
            // left out: what neither wiki gives
            index.Skipped.RemoveAll(s => added.Any(t => source.Pages.TryGetValue(t, out string title) && s.StartsWith(title + ": ", StringComparison.Ordinal)));
            foreach (string title in GuidebookWikiPages.Titles.Where(t => !covered.ContainsKey(t)))
            {
                bool listed = added.Contains(tg?.Index.Find(title) ?? title);
                if (!listed && source.Pages.ContainsKey(title))
                    continue; // named already, by the language's title
                if (tg?.Index.Skipped.Find(s => s.StartsWith(title + ": ", StringComparison.Ordinal)) is string why)
                    index.Skipped.Add(why);
                else if (!listed)
                    index.Skipped.Add(title + ": " + Tx.not_in_this_language.Text);
            }
            LinkToEnglish(own, source, covered, tg?.Index);
        }
        return new GuidebookData(index, pages);
    }

    private static readonly Regex Link = new(@"\[url=(gb:[^\]]*)\](.*?)\[/url\]", RegexOptions.Compiled | RegexOptions.Singleline);

    // The links of the language's pages to names its wiki has no page of (GuidebookBuilder.Resolve keeps them): to the page the name, or a redirect
    // of it, means on the /tg/station wiki, or in the language when that one has it there; a name of neither wiki becomes plain text.
    private static void LinkToEnglish(GuidebookData own, WikiSource source, Dictionary<string, string> covered, GuidebookIndex tg)
    {
        var known = new Dictionary<string, LinkTarget>(StringComparer.OrdinalIgnoreCase);
        foreach (GuidebookPageInfo info in own.Index.Pages)
            known[info.Title] = new LinkTarget(info.Title, "");
        foreach ((string page, string title) in covered)
            known.TryAdd(page, new LinkTarget(title, ""));
        foreach (GuidebookPageInfo info in tg?.Pages ?? new())
            known.TryAdd(info.Title, new LinkTarget(info.Title, ""));
        foreach ((string name, string page) in source.Untranslated)
            if (known.TryGetValue(tg?.Find(page) ?? page, out LinkTarget target))
                known.TryAdd(name, target);
        foreach ((string name, string to) in tg?.Redirects ?? new())
        {
            string[] parts = (to ?? "").Split('#', 2);
            if (known.TryGetValue(parts[0], out LinkTarget target))
                known.TryAdd(name, new LinkTarget(target.Title, parts.Length > 1 ? parts[1].Replace(' ', '_') : ""));
        }
        foreach (GuidebookSection section in own.Pages.SelectMany(p => p.Sections))
            section.Text = Link.Replace(section.Text, m =>
            {
                if (!GuidebookData.TryParseLink(m.Groups[1].Value, out string name, out string anchor) || !known.TryGetValue(name, out LinkTarget to))
                    return m.Groups[2].Value;
                return to.Title == name ? m.Value : "[url=" + PageConverter.LinkValue(to with { Anchor = anchor.Length > 0 ? anchor : to.Anchor }) + "]" + m.Groups[2].Value + "[/url]";
            });
    }

    // ---- downloading

    public bool Downloading => _download != null;
    /// <summary>The page being downloaded; null while the contents are, or nothing is.</summary>
    public string DownloadingPage { get; private set; }
    /// <summary>The download's progress (the last one's once it is over).</summary>
    public WikiDownloadProgress Progress { get; private set; }
    /// <summary>What the panel says about the last download of the contents (cancelled, failed); null when there is nothing to say.</summary>
    public string Note { get; private set; }
    public bool NoteIsError { get; private set; }
    /// <summary>What a page says about its last download (cancelled, failed), and which page; null when there is nothing to say.</summary>
    public (string Title, string Text, bool IsError)? PageNote { get; private set; }
    /// <summary>What the last download that finished did, for the log.</summary>
    public string LastResult { get; private set; }

    /// <summary>The panel's button: downloads the contents and every guide's text off the calling thread, from the language's wiki and then what it
    /// lacks from the /tg/station wiki, into that wiki's own download; false while a download runs or the pages are being read.</summary>
    public bool StartDownload(string today) => Start(null, today);

    /// <summary>A page's Download: downloads that page and its pictures off the calling thread; false while a download runs or the pages are being read.</summary>
    public bool StartPageDownload(string title) => Start(title, null);

    private bool Start(string page, string today)
    {
        if (Downloading || Loading != null)
            return false;
        ConfirmingDelete = false;
        Directory.CreateDirectory(Root);
        WikiSource source = page == null ? Source : SourceOf(page);
        var progress = Progress = new WikiDownloadProgress();
        _cancel = new CancellationTokenSource();
        CancellationToken cancel = _cancel.Token;
        string root = Root;
        _download = Task.Run(async () =>
        {
            async Task<T> From<T>(WikiSource wiki, Func<WikiDownloader, Task<T>> run)
            {
                using WikiClient client = _client(wiki);
                return await run(new WikiDownloader(client, _picture, wiki == WikiSource.Tg ? _titles : null, progress)).ConfigureAwait(false);
            }
            if (page != null)
            {
                WikiPageResult result = await From(source, d => d.RunPageAsync(root, page, cancel)).ConfigureAwait(false);
                return $"downloaded \"{page}\" with {result.Pictures} pictures ({result.SkippedPictures} left out)";
            }
            static string Did(WikiSource wiki, WikiIndexResult r) =>
                $"listed {r.Index.Pages.Count} pages of {wiki.Host}: {r.Downloaded} downloaded, {r.Kept} unchanged, {r.Covered} covered, {r.Failed} failed ({r.Index.Skipped.Count - r.Failed} not on the wiki)";
            if (source == WikiSource.Tg)
                return Did(source, await From(source, d => d.RunIndexAsync(root, today, cancel)).ConfigureAwait(false));
            progress.Wiki(0, 2, source.Host);
            WikiIndexResult own = await From(source, d => d.RunIndexAsync(root, today, cancel)).ConfigureAwait(false);
            progress.Wiki(1, 2, WikiSource.Tg.Host);
            WikiIndexResult english = await From(WikiSource.Tg, d => d.RunIndexAsync(root, today, cancel, source.PagesIn(own.Index).Keys)).ConfigureAwait(false);
            return Did(source, own) + "; " + Did(WikiSource.Tg, english);
        });
        DownloadingPage = page;
        if (page == null)
            (Note, NoteIsError) = (null, false);
        else
            PageNote = null;
        return true;
    }

    /// <summary>Cancel, and leaving the game: the download stops and the files written before stay.</summary>
    public void Cancel() => _cancel?.Cancel();

    /// <summary>The panel's Delete asks before it deletes: true from its first press until it is pressed again or a download starts.</summary>
    public bool ConfirmingDelete { get; private set; }

    /// <summary>
    /// The panel's Delete: the first press asks, the second deletes the downloaded wiki (its whole folder, and in a language with a wiki of its own
    /// also the English pages, which the same download brought; the window then loads again).
    /// True when it was deleted; false while a download runs or the pages are being read, on the first press, or when it could not be deleted.
    /// </summary>
    public bool PressDelete()
    {
        if (Downloading || Loading != null)
            return false;
        if (!ConfirmingDelete)
        {
            ConfirmingDelete = true;
            return false;
        }
        ConfirmingDelete = false;
        PageNote = null;
        try
        {
            foreach (string folder in new[] { Folder, WikiSource.Tg.FolderIn(Root) }.Distinct())
                if (Directory.Exists(folder))
                    Directory.Delete(folder, recursive: true);
            (Note, NoteIsError, WikiError) = (null, false, null);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            (Note, NoteIsError) = (Loc.T(Tx.the_wiki_could_not_be_deleted, e.Message), true);
            return false;
        }
    }

    /// <summary>Called each frame: what the download did. <see cref="WikiDownloadStep.Finished"/> means its files are written and the window loads again.</summary>
    public WikiDownloadStep StepDownload()
    {
        if (_download == null)
            return WikiDownloadStep.Idle;
        if (!_download.IsCompleted)
            return WikiDownloadStep.Running;
        Task<string> done = _download;
        string page = DownloadingPage;
        _download = null;
        DownloadingPage = null;
        _cancel.Dispose();
        _cancel = null;
        (string text, bool error, WikiDownloadStep step) = done.IsCanceled || done.Exception?.GetBaseException() is OperationCanceledException
            ? (page == null ? Tx.the_download_was_cancelled_the_guides_it.Text : Tx.the_download_was_cancelled_nothing_was_c.Text, false, WikiDownloadStep.Cancelled)
            : done.IsFaulted
                ? (Loc.T(Tx.the_download_failed, done.Exception?.GetBaseException().Message ?? Tx.unknown_error.Text), true, WikiDownloadStep.Failed)
                : (null, false, WikiDownloadStep.Finished);
        if (step == WikiDownloadStep.Finished)
        {
            LastResult = done.Result;
            if (page == null)
                WikiError = null;
        }
        else if (page == null)
            (Note, NoteIsError) = (text, error);
        else
            PageNote = (page, text, error);
        return step;
    }

    // ---- the panel and a page not downloaded yet

    /// <summary>What the panel shows now, given the guidebook loaded (null while the first load runs).</summary>
    public WikiPanelView Panel(GuidebookData data)
    {
        if (Downloading && DownloadingPage == null)
        {
            (string text, float fill) = Progress.Describe();
            return new WikiPanelView(text, CancelButton, true, true, fill, null, false);
        }
        // the guides whose text is here: the contents also list those that failed, and in English those a download in another language had no need of
        int Here(WikiSource source) => data?.Index.Pages.Where((p, i) => p.Wiki == source && !data.Pages[i].NotDownloaded).Count() ?? 0;
        int wiki = data?.Index.Pages.Count(p => p.Wiki == Source) ?? 0, here = Here(Source), english = Source == WikiSource.Tg ? 0 : Here(WikiSource.Tg);
        string line = wiki == 0 ? "" : here == wiki ? Loc.T(Tx.guides_downloaded_on, wiki, Source.Host, data.Index.Scraped) : Loc.T(Tx.of_guides_downloaded_on, here, wiki, Source.Host, data.Index.Scraped);
        if (english > 0)
            line += (line.Length > 0 ? " " : "") + Loc.T(Tx.guides_in_english, english, WikiSource.Tg.Host);
        string note = ConfirmingDelete ? DeleteText : Note;
        if (note == null && WikiError != null)
            note = Loc.T(Tx.the_downloaded_wiki_could_not_be_read, WikiError);
        List<string> skipped = data?.Index.Skipped;
        if (note == null && wiki > 0 && skipped?.Count > 0)
            note = Loc.T(Tx.left_out, skipped.Count, skipped.Count == 1 ? Tx.guide_was.Text : Tx.guides_were.Text, string.Join("; ", skipped.Take(5)), skipped.Count > 5 ? "…" : "");
        bool idle = Loading == null && !Downloading;
        string delete = idle && (wiki > 0 || WikiError != null) ? ConfirmingDelete ? DeleteAgainButton : DeleteButton : null;
        return new WikiPanelView(line, wiki > 0 ? AgainButton : DownloadButton, idle, false, 0, note,
            !ConfirmingDelete && (NoteIsError || (Note == null && WikiError != null)), Highlight: wiki == 0, Delete: delete);
    }

    /// <summary>
    /// What a page of the contents shows above its text when its text (<see cref="GuidebookPage.NotDownloaded"/>) or some of its pictures
    /// (<see cref="GuidebookPage.MissingPictures"/>) are not downloaded yet: a line, Download (Cancel while it downloads) and its progress.
    /// </summary>
    public WikiPanelView PageView(string title, GuidebookPage page)
    {
        if (DownloadingPage == title)
        {
            (string text, float fill) = Progress.Describe();
            return new WikiPanelView(text, CancelButton, true, true, fill, null, false);
        }
        (string Title, string Text, bool IsError)? note = PageNote is { } n && n.Title == title ? n : null;
        bool whole = page == null || page.NotDownloaded;
        return new WikiPanelView(whole ? Loc.T(Tx.this_guide_is_not_downloaded_yet, SourceOf(title).Name) : PicturesText(page.MissingPictures), whole ? PageButton : PicturesButton, !Downloading && Loading == null, false, 0,
            note?.Text, note?.IsError ?? false, Highlight: true);
    }
}
