using System.Linq;
using System.Text.RegularExpressions;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_LogViewer;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Ported from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/LogViewer.tsx, the admin's View Round Logs: a refresh button, the
// bar of log categories (None, All, and each enabled category, with a search), and the category viewer: its entries as collapsibles (the
// entry's message, its semver and its data as JSON), with a search by text or RegEx and a case switch. DEVIATION(DV1040): the entries shown are
// the first MaxRows that match (a category of a thousand entries is a thousand collapsibles); the server sends the newest entries only.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class LogViewer
{
    private const string CategoryAll = "all";
    private const int MaxRows = 200;

    // tg: LogViewer.tsx:44
    public static UiNode Render(TguiContext c)
    {
        string active = c.UseState("activeCategory", "");

        // the entries of the active category, or of all of them by id
        var entries = new List<UiValue>();
        double entryCount = 0;
        if (active.Length > 0)
        {
            IEnumerable<KeyValuePair<string, UiValue>> categories = c.Data.Obj("categories");
            foreach (KeyValuePair<string, UiValue> category in categories)
            {
                if (active != CategoryAll && category.Key != active)
                    continue;
                entries.AddRange(category.Value.Arr("entries"));
                entryCount += category.Value.Num("entry_count");
            }
            if (active == CategoryAll)
                entries = entries.OrderBy(e => e.Num("id")).ToList();
        }

        UiNode refresh = new UiNode(UiKind.Section) { Key = "refresh" }.With(new UiNode(UiKind.Button) { Key = "refresh-button", Icon = "sync", OnClick = () => c.Act("refresh") });
        return c.Window(720, 720, null, refresh, CategoryBar(c, active), CategoryViewer(c, active, entries, entryCount));
    }

    // tg: LogViewer.tsx:101
    private static UiNode CategoryBar(TguiContext c, string active)
    {
        string categorySearch = c.UseState("categorySearch", "");
        List<string> options = c.Data.Field("tree")?.Arr("enabled").Select(o => o.AsStr("")).OrderBy(o => o, StringComparer.Ordinal).ToList() ?? new List<string>();

        UiNode row = new UiNode(UiKind.Stack) { Key = "categories", Wrap = true }.With(
            new UiNode(UiKind.Button) { Key = "category-none", Selected = active == "", Text = Tx.none.Text, OnClick = () => c.SetState("activeCategory", "") },
            new UiNode(UiKind.Button) { Key = "category-all", Selected = active == CategoryAll, Tooltip = Tx.this_can_be_slow.Text, Text = Tx.all.Text, OnClick = () => c.SetState("activeCategory", CategoryAll) });
        foreach (string category in options.Where(o => o.Contains(categorySearch, StringComparison.OrdinalIgnoreCase)))
            row.With(new UiNode(UiKind.Button) { Key = "category:" + category, Selected = category == active, Text = category, OnClick = () => c.SetState("activeCategory", category) });

        return new UiNode(UiKind.Section)
        {
            Key = "category-bar", Title = Tx.categories.Text,
            Buttons = new UiNode(UiKind.Input) { Key = "category-search", Tooltip = Tx.search.Text, TextValue = categorySearch, OnInput = v => c.SetState("categorySearch", v ?? "") },
        }.With(row);
    }

    // tg: LogViewer.tsx:176
    private static UiNode CategoryViewer(TguiContext c, string active, List<UiValue> entries, double entryCount)
    {
        string search = c.UseState("search", "");
        bool searchRegex = c.UseState("searchRegex", false) && search.Length > 0; // tg: :180  an empty search turns the RegEx mode off
        bool caseSensitive = c.UseState("caseSensitive", false);

        Regex regex = null;
        string regexError = null;
        if (searchRegex)
        {
            try
            {
                regex = new Regex(search, caseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));
            }
            catch (ArgumentException e)
            {
                regexError = e.Message;
            }
        }

        UiNode buttons = new UiNode(UiKind.Stack) { Key = "viewer-tools" }.With(
            new UiNode(UiKind.Input) { Key = "search", Tooltip = Tx.search.Text, TextValue = search, OnInput = v => c.SetState("search", v ?? "") },
            new UiNode(UiKind.Button) { Key = "regex", Icon = "code", Tooltip = Tx.regex_search.Text, Selected = searchRegex, OnClick = () => c.SetState("searchRegex", !searchRegex) },
            new UiNode(UiKind.Button) { Key = "case", Icon = "font", Tooltip = Tx.case_sensitive.Text, Selected = caseSensitive, OnClick = () => c.SetState("caseSensitive", !caseSensitive) },
            new UiNode(UiKind.Button)
            {
                Key = "clear", Icon = "trash", Tooltip = Tx.clear_search.Text, Color = "bad",
                OnClick = () => { c.SetState("search", ""); c.SetState("searchRegex", false); },
            });

        var rows = new List<UiNode>();
        if (regexError != null)
            rows.Add(new UiNode(UiKind.NoticeBox) { Key = "regex-error", Color = "danger", Text = Loc.T(Tx.invalid_regex, regexError) });
        else
        {
            StringComparison comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            int matched = 0;
            foreach (UiValue entry in entries)
            {
                string message = entry.Str("message");
                if (search.Length > 0)
                {
                    bool hit;
                    try
                    {
                        hit = regex != null ? regex.IsMatch(message) : message.Contains(search, comparison);
                    }
                    catch (RegexMatchTimeoutException)
                    {
                        hit = false;
                    }
                    if (!hit)
                        continue;
                }
                if (++matched > MaxRows)
                    continue;
                string id = entry.Str("id");
                UiNode body = new UiNode(UiKind.Stack) { Key = "body:" + id, Vertical = true }.With(
                    new UiNode(UiKind.StackItem) { Key = "message:" + id }.With(new UiNode(UiKind.Box) { Key = "text:" + id, Text = message, Wrap = true }));
                UiValue semver = entry.Field("semver");
                if (semver != null && semver.Truthy)
                    body.With(new UiNode(UiKind.StackItem) { Key = "semver:" + id }.With(Json("semver-json:" + id, Tx.semver.Text, semver)));
                UiValue data = entry.Field("data");
                if (data != null && data.Truthy)
                    body.With(new UiNode(UiKind.StackItem) { Key = "data:" + id }.With(Json("data-json:" + id, Tx.data.Text, data)));
                rows.Add(new UiNode(UiKind.Collapsible) { Key = "entry:" + id, Title = "[" + id + "] - " + message }.With(body));
            }
            if (matched > MaxRows)
                rows.Add(new UiNode(UiKind.Box) { Key = "more", Color = "label", Text = Loc.T(Tx.showing_the_first_of_entries_refine_the, MaxRows, matched) });
        }

        string title = Loc.T(Tx.category_viewer, active.Length > 0 ? " - " + active + "[" + (int)entryCount + "]" : Tx.select_a_category.Text);
        return new UiNode(UiKind.Section) { Key = "viewer", Title = title, Buttons = buttons }.With(new UiNode(UiKind.Stack) { Key = "entries", Vertical = true }.With(rows));
    }

    // tg: LogViewer.tsx:259  JsonViewer
    private static UiNode Json(string key, string title, UiValue value) => new UiNode(UiKind.Collapsible) { Key = key, Title = title }.With(new UiNode(UiKind.Box) { Key = key + ":text", Text = value.ToJson(), Wrap = true });
}
