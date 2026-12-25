using System.Globalization;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.Json;
using Tx = Anomaly.Client.Texts.client_Shared_Guidebook_GuidebookGenerated;

namespace Anomaly.Client.Shared.Guidebook;

// The guidebook's own pages (docs/ai/specs/guidebook.md, "The port's own features"): made from the game's data, with no prose
// written for them, under the group "This game", after the wiki's groups. A page's title and group stay English, as every text of the
// interface: they name the page in any language and are translated where they are shown. What a page says is in the client's language, so the
// pages are made again when the language changes. Engine-free.

/// <summary>One row of the Settings window as the guidebook lists it: its tab, its group (empty when none) and its name, in English, and its range in the client's language.</summary>
public readonly record struct GuidebookSetting(string Tab, string Group, string Name, string Range);

/// <summary>A map of the game's maps folder: its json's name (the server's <c>--map</c> and Change Map word) and tg's <c>map_name</c>.</summary>
public readonly record struct GuidebookMap(string Id, string Name);

public static class GuidebookGenerated
{
    /// <summary>The group's name; as the pages' titles, in English, and shown through <see cref="Loc"/>.</summary>
    public const string Group = "This game";
    public const string ControlsTitle = "Controls";
    public const string MapsTitle = "Maps in this game"; // the wiki has a page called Maps
    public const string SettingsTitle = "Settings";

    /// <summary>Whether a page of the contents is one of the game's own, not the wiki's.</summary>
    public static bool IsGenerated(GuidebookPageInfo info) => info.Group == Group;

    /// <summary>A preset's name as the guidebook and Settings show it (DV720).</summary>
    public static string PresetName(ControlPreset preset) => preset switch { ControlPreset.ClassicTg => Tx.classic_tg.Text, ControlPreset.Ss14 => Tx.ss14_faithful.Text, _ => Tx.defaults.Text };

    /// <summary>
    /// The controls page: every action (in the Settings window's order and words) and the keys <paramref name="bindings"/> give it, under the
    /// preset in use (<paramref name="preset"/>); an action whose keys differ from that preset's stock keys is marked, with the preset's keys beside it.
    /// </summary>
    public static GuidebookPage Controls(KeyBindings bindings, ControlPreset preset)
    {
        KeyBindings stock = KeyBindings.Preset(preset);
        string presetName = Loc.T(PresetName(preset));
        var actions = Enum.GetValues<PlayAction>().Where(a => bindings.Listed(a, bothModes: false)).ToArray();
        int changed = actions.Count(a => IsChanged(bindings, stock, a));
        var text = new StringBuilder();
        text.Append("[b]" + Loc.T(Texts.client_Hud_OptionsPanel.preset) + ":[/b] ").Append(presetName).Append('\n');
        text.Append("[b]" + Loc.T(Tx.changed_from_the_preset) + "[/b] ").Append(changed.ToString(CultureInfo.InvariantCulture)).Append('\n');
        text.Append("[table=3]");
        Cells(text, "[b]" + Loc.T(Texts.client_Shared_Play_FeedbackModels.action) + "[/b]", "[b]" + Loc.T(Tx.keys) + "[/b]", "[b]" + presetName + "[/b]");
        foreach (PlayAction action in actions)
        {
            bool differs = IsChanged(bindings, stock, action);
            string keys = KeysText(bindings.KeysOf(action));
            Cells(text, GuidebookData.Escape(Loc.T(KeyBindings.TitleOf(action))), differs ? "[b]" + keys + "[/b] " + Loc.T(Tx.changed) : keys, differs ? KeysText(stock.KeysOf(action)) : "");
        }
        text.Append("[/table]");
        return Page(ControlsTitle, Loc.T(Tx.the_keys_set_in_settings_controls_now), ("", text.ToString()));
    }

    /// <summary>Whether an action's keys differ from the preset's (the same keys in another order count as the same).</summary>
    public static bool IsChanged(KeyBindings bindings, KeyBindings stock, PlayAction action)
    {
        IReadOnlyList<string> own = bindings.KeysOf(action), preset = stock.KeysOf(action);
        return own.Count != preset.Count || own.Except(preset, StringComparer.Ordinal).Any();
    }

    /// <summary>The keys of an action by their names in the options file.</summary>
    public static string KeysText(IReadOnlyList<string> keys) => keys.Count == 0 ? Loc.T(Tx.unbound) : GuidebookData.Escape(string.Join(" / ", keys));

    /// <summary>The maps page: each map of the maps folder, by its name and its word.</summary>
    public static GuidebookPage Maps(IReadOnlyList<GuidebookMap> maps)
    {
        var text = new StringBuilder("[table=2]");
        Cells(text, "[b]" + Loc.T(Texts.client_Hud_SettingsPreviewDrawing.map) + "[/b]", Loc.T(Tx.b_name_on_the_server_b));
        foreach (GuidebookMap map in maps)
            Cells(text, GuidebookData.Escape(map.Name), GuidebookData.Escape(map.Id));
        text.Append("[/table]");
        return Page(MapsTitle, Loc.T(Tx.the_maps_folders_map_jsons), ("", text.ToString()));
    }

    /// <summary>
    /// The maps of a maps folder (<c>map_jsons/*.json</c>, as the server's Change Map lists them: by file name, ordinal), each with its json's
    /// <c>map_name</c> (the file name when the json has none or cannot be read); empty when the folder has no map_jsons.
    /// </summary>
    public static List<GuidebookMap> ReadMaps(string mapsFolder)
    {
        var maps = new List<GuidebookMap>();
        string jsons = mapsFolder == null ? null : Path.Combine(mapsFolder, "map_jsons");
        if (jsons == null || !Directory.Exists(jsons))
            return maps;
        foreach (string file in Directory.GetFiles(jsons, "*.json").OrderBy(f => Path.GetFileNameWithoutExtension(f), StringComparer.Ordinal))
        {
            string id = Path.GetFileNameWithoutExtension(file), name = id;
            try
            {
                using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(file));
                if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("map_name", out JsonElement n) && n.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(n.GetString()))
                    name = n.GetString();
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
            {
                // the file name stands for a map json that cannot be read
            }
            maps.Add(new GuidebookMap(id, name));
        }
        return maps;
    }

    /// <summary>The nearest <c>maps</c> folder with a <c>map_jsons</c> at or above any of <paramref name="starts"/>, in their order; null when none has one.</summary>
    public static string FindMapsFolder(params string[] starts)
    {
        foreach (string start in starts)
        {
            if (string.IsNullOrEmpty(start))
                continue;
            for (string dir = Path.GetFullPath(start); dir != null; dir = Path.GetDirectoryName(dir))
            {
                if (Directory.Exists(Path.Combine(dir, "maps", "map_jsons")))
                    return Path.Combine(dir, "maps");
            }
        }
        return null;
    }

    /// <summary>The settings page: a section per tab of the Settings window, then one per group in it, each a table of the rows' names and ranges. A section's anchor is made of its English heading, so it is the same in every language.</summary>
    public static GuidebookPage Settings(IReadOnlyList<GuidebookSetting> settings)
    {
        var sections = new List<(string Heading, int Level, string Text)>();
        foreach (IGrouping<string, GuidebookSetting> tab in settings.GroupBy(s => s.Tab))
        {
            bool first = true;
            foreach (IGrouping<string, GuidebookSetting> group in tab.GroupBy(s => s.Group ?? ""))
            {
                if (first && group.Key.Length > 0)
                    sections.Add((tab.Key, 2, ""));
                var text = new StringBuilder("[table=2]");
                foreach (GuidebookSetting s in group)
                    Cells(text, GuidebookData.Escape(Loc.T(s.Name)), GuidebookData.Escape(s.Range));
                text.Append("[/table]");
                sections.Add(first && group.Key.Length == 0 ? (tab.Key, 2, text.ToString()) : (group.Key, 3, text.ToString()));
                first = false;
            }
        }
        GuidebookPage page = Page(SettingsTitle, Loc.T(Tx.the_settings_windows_rows));
        var anchors = new HashSet<string>(StringComparer.Ordinal);
        foreach ((string heading, int level, string text) in sections)
            page.Sections.Add(new GuidebookSection { Heading = Loc.T(heading), Level = level, Anchor = Anchor(heading, anchors), Text = text });
        return page;
    }

    /// <summary>
    /// The wiki's guidebook with the game's own pages after it, in the group <see cref="Group"/> (added last to the groups); the wiki's pages keep
    /// their numbers.
    /// </summary>
    public static GuidebookData Add(GuidebookData wiki, IReadOnlyList<GuidebookPage> pages)
    {
        var index = new GuidebookIndex
        {
            Source = wiki.Index.Source, Licence = wiki.Index.Licence, LicenceUrl = wiki.Index.LicenceUrl, Scraped = wiki.Index.Scraped,
            Skipped = wiki.Index.Skipped, Groups = new List<string>(wiki.Index.Groups), Pages = new List<GuidebookPageInfo>(wiki.Index.Pages), OtherTitles = wiki.Index.OtherTitles,
        };
        if (!index.Groups.Contains(Group))
            index.Groups.Add(Group);
        foreach (GuidebookPage page in pages)
            index.Pages.Add(new GuidebookPageInfo { Title = page.Title, File = "", Group = Group, Url = "", Modified = "" });
        return new GuidebookData(index, wiki.Pages.Concat(pages).ToList());
    }

    /// <summary>The foot of every page of the game's own.</summary>
    public const string FootPrefix = "Made by the game from its own data, not from the wiki: ";

    private static GuidebookPage Page(string title, string source, params (string Heading, string Text)[] sections)
    {
        var page = new GuidebookPage { Title = title, Foot = Loc.T(FootPrefix) + source };
        foreach ((string heading, string text) in sections)
            page.Sections.Add(new GuidebookSection { Heading = heading, Level = heading.Length == 0 ? 0 : 2, Anchor = "", Text = text });
        return page;
    }

    private static void Cells(StringBuilder text, params string[] cells)
    {
        foreach (string cell in cells)
            text.Append("[cell]").Append(cell).Append("[/cell]");
    }

    // a heading's anchor as the wiki makes one (spaces as underscores), unique on the page
    private static string Anchor(string heading, HashSet<string> taken)
    {
        string anchor = heading.Replace(' ', '_');
        for (int n = 2; !taken.Add(anchor); n++)
            anchor = heading.Replace(' ', '_') + "_" + n.ToString(CultureInfo.InvariantCulture);
        return anchor;
    }
}
