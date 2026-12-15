using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoHeretic.tsx: the heretic's info window, from
// /datum/antagonist/heretic's ui_data (heretic_antag.dm:185): the introduction with the guide and the objectives (with the button that
// rejects ascension), the paths with their pros, cons and passives, and the research tab with the knowledge tree (DAWN to DUSK) and the
// knowledge shop. A knowledge node is tg's round button: the node background of icons/ui_icons/antags/heretic/knowledge.dmi under the
// knowledge's own icon, its cost in the corner; its tooltip is plain text (tg's BlockQuote headers become "Result:" and "Recipe:" lines).
// tg's DmIcon frame and direction are not read (the first frame, facing south), and the ascension node's icon fills its button. The paths not ported yet are not sent (DV1455), so the
// paths tab can be empty: it says so instead of tg's crash on an empty list.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoHeretic
{
    // tg: AntagInfoHeretic.tsx:24-46  hereticRed, hereticBlue, hereticPurple, hereticGreen, hereticYellow
    private const string HereticRed = "color:#e03c3c";
    private const string HereticBlue = "font-weight:bold;color:#2185d0";
    private const string HereticPurple = "font-weight:bold;color:#bd54e0";
    private const string HereticGreen = "font-weight:bold;color:#20b142";

    private const string KnowledgeIcon = "icons/ui_icons/antags/heretic/knowledge.dmi";

    private static string Span(string style, string text) => "<span style='" + style + "'>" + text + "</span>";

    // tg: AntagInfoHeretic.tsx:731  AntagInfoHeretic
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        IReadOnlyList<UiValue> paths = data.Arr("paths");
        IReadOnlyList<UiValue> tiers = data.Arr("knowledge_tiers");
        int currentTab = c.UseState("tab", 1);

        // tg: AntagInfoHeretic.tsx:737  only tiers has done variables set
        UiValue currentPath = paths.FirstOrDefault(path => tiers.Any(tier => tier.Arr("nodes").Any(node =>
            node.Truthy("done") && node.Str("path") == path.Field("starting_knowledge").Str("path"))));

        string[] labels = { "Information", "Paths", "Research" };
        string[] icons = { "info", "info", "book" };
        var tabs = new UiNode(UiKind.Tabs) { Key = "tabs", Fluid = true };
        for (int i = 0; i < labels.Length; i++)
        {
            int index = i;
            tabs.With(new UiNode(UiKind.Tab)
            {
                Key = "tab:" + labels[i], Icon = icons[i], Text = labels[i], Selected = currentTab == index,
                OnClick = () => c.SetState("tab", index),
            });
        }

        UiNode content = currentTab switch
        {
            0 => IntroductionSection(c, data),
            1 => PathInfo(c, data, paths, currentPath),
            _ => ResearchInfo(c, data),
        };

        // tg: AntagInfoHeretic.tsx:759  the theme (the per-path gradients are one heretic palette here)
        c.WindowTheme = "Heretic";
        return c.Window(750, 635, null,
            new UiNode(UiKind.Stack) { Key = "heretic", Vertical = true, Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "tabs" }.With(tabs),
                new UiNode(UiKind.StackItem) { Key = "content:" + currentTab, Grow = 1 }.With(content)));
    }

    private static UiNode TextItem(string key, string text, bool bold = false, string align = null, string color = null) =>
        new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Box) { Key = key, Text = text, Bold = bold, TextAlign = align, Color = color });

    private static UiNode Paragraph(string key, string html, string fontSize = null) =>
        new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Html) { Key = key, TextValue = html, FontSize = fontSize });

    // tg: AntagInfoHeretic.tsx:117  IntroductionSection
    private static UiNode IntroductionSection(TguiContext c, UiValue data)
    {
        bool ascended = data.Truthy("ascended");
        bool canChange = data.Truthy("can_change_objective");
        var column = new UiNode(UiKind.Stack) { Key = "intro", Vertical = true }.With(
            FlavorSection(),
            new UiNode(UiKind.Divider) { Key = "divider1" },
            GuideSection(data),
            new UiNode(UiKind.Divider) { Key = "divider2" },
            InformationSection(data),
            new UiNode(UiKind.Divider) { Key = "divider3" });
        if (!ascended)
        {
            // tg: AntagInfoHeretic.tsx:133  ObjectivePrintout with the Reject Ascension button
            column.With(new UiNode(UiKind.StackItem) { Key = "objectives" }.With(Objectives.ObjectivePrintout(data.Arr("objectives"),
                titleMessage: canChange ? "In order to ascend, you have these tasks to fulfill" : "Use your dark knowledge to fulfil your personal goal",
                objectiveFollowup: Objectives.ReplaceObjectivesButton(c, canChange, "Reject Ascension", "red",
                    "Turn your back on the Mansus to accomplish a task of your choosing. Selecting this option will prevent you from ascending!"))));
        }
        return new UiNode(UiKind.Section) { Key = "intro", Title = "You are the Heretic!", Fill = true, Scrollable = true, FontSize = "14px" }.With(column);
    }

    // tg: AntagInfoHeretic.tsx:162  FlavorSection
    private static UiNode FlavorSection() =>
        new UiNode(UiKind.StackItem) { Key = "flavor" }.With(new UiNode(UiKind.Stack) { Key = "flavor", Vertical = true, TextAlign = "center" }.With(
            Paragraph("flavor1", "<i>Another day at a meaningless job. You feel a " + Span(HereticBlue, "shimmer") + " around you, as a realization of something "
                + Span(HereticRed, "strange") + " in the air unfolds. You look inwards and discover something that will change your life.</i>", "14px"),
            Paragraph("flavor2", "<b>The " + Span(HereticPurple, "Gates of Mansus") + " open up to your mind.</b>", "14px")));

    // tg: AntagInfoHeretic.tsx:189  GuideSection
    private static UiNode GuideSection(UiValue data)
    {
        string pointsToAura = TguiFormat.JsNumber(data.Num("points_to_aura"));
        return new UiNode(UiKind.StackItem) { Key = "guide" }.With(new UiNode(UiKind.Stack) { Key = "guide", Vertical = true }.With(
            Paragraph("influences", "- Find reality smashing " + Span(HereticPurple, "influences") + " around the station invisible to the normal eye and <b>right click</b> on them to harvest them for "
                + Span(HereticBlue, "knowledge points") + ". Tapping them makes them visible to all after a short time. Dreaming of Mansus may help to find them.", "12px"),
            Paragraph("heart", "- Use your " + Span(HereticRed, "Living Heart action") + " to track down " + Span(HereticRed, "sacrifice targets")
                + ", but be careful: Pulsing it will produce a heartbeat sound that nearby people may hear. This action is tied to your <b>heart</b> - if you lose it, you must complete a ritual to regain it.", "12px"),
            Paragraph("rune", "- Draw a " + Span(HereticGreen, "transmutation rune") + " by using a drawing tool (a pen or crayon) on the floor while having "
                + Span(HereticGreen, "Mansus Grasp") + " active in your other hand. This rune allows you to complete rituals and sacrifices.", "12px"),
            Paragraph("sacrifice", "- Follow your " + Span(HereticRed, "Living Heart") + " to find your targets. Bring them back to a " + Span(HereticGreen, "transmutation rune")
                + " in critical or worse condition to " + Span(HereticRed, "sacrifice") + " them for " + Span(HereticBlue, "knowledge points") + ". The Mansus <b>ONLY</b> accepts targets pointed to by the "
                + Span(HereticRed, "Living Heart") + ".", "12px"),
            Paragraph("aura", "- Accumulating a total of <b>" + pointsToAura + "</b> " + Span(HereticBlue, "knowledge points") + " will manifest a visible aura of "
                + Span(HereticPurple, "Mansus energy") + " around you. This aura will be visible to all those around you and will mark you as a Heretic. Consider the risks before accumulating too much knowledge!", "12px")));
    }

    private static string Points(double charges) => "knowledge point" + (charges != 1 ? "s" : "");

    // tg: AntagInfoHeretic.tsx:240  InformationSection
    private static UiNode InformationSection(UiValue data)
    {
        double charges = data.Num("charges");
        var column = new UiNode(UiKind.Stack) { Key = "information", Vertical = true, Fill = true };
        if (data.Truthy("ascended"))
            column.With(Paragraph("ascended", "You have <span style='font-size:24px;color:yellow'>ASCENDED</span>!"));
        column.With(
            Paragraph("points", "You have <b>" + TguiFormat.JsNumber(charges) + "</b> " + Span(HereticBlue, Points(charges)) + "."),
            Paragraph("sacrifices", "You have made a total of <b>" + TguiFormat.JsNumber(data.Num("total_sacrifices")) + "</b> " + Span(HereticRed, "sacrifices") + "."));
        return new UiNode(UiKind.StackItem) { Key = "information" }.With(column);
    }

    // tg: AntagInfoHeretic.tsx:278  KnowledgeTree
    private static UiNode KnowledgeTree(TguiContext c, UiValue data)
    {
        List<UiValue> nodesToShow = data.Arr("knowledge_tiers").Where(tier => tier.Arr("nodes").Count > 0).ToList();
        var column = new UiNode(UiKind.Stack) { Key = "tiers", Vertical = true };
        if (nodesToShow.Count == 0)
            column.With(TextItem("none", "None!"));
        for (int i = 0; i < nodesToShow.Count; i++)
        {
            var row = new UiNode(UiKind.Stack) { Key = "tier" + i, Justify = "center", Align = "center", Wrap = true };
            foreach (UiValue node in nodesToShow[i].Arr("nodes"))
                row.With(KnowledgeNode(c, data, node, node.Str("category")));
            column.With(new UiNode(UiKind.StackItem) { Key = "tier" + i }.With(row, new UiNode(UiKind.Divider) { Key = "rule" + i }));
        }
        return new UiNode(UiKind.Section) { Key = "tree", Title = "Research Tree", Fill = true, Scrollable = true }.With(
            new UiNode(UiKind.Box) { Key = "dawn", TextAlign = "center", FontSize = "32px", Bold = true, Color = "yellow", Text = "DAWN" },
            column);
    }

    // tg: AntagInfoHeretic.tsx:318-345  bulletpointHelper and formatTooltipText, as plain lines
    private static string Plain(string text)
    {
        if (string.IsNullOrEmpty(text))
            return "";
        string lines = Regex.Replace(text, "<br\\s*/?>", "\n", RegexOptions.IgnoreCase).Replace("&bull;", "•");
        return Regex.Replace(lines, "<[^>]+>", "");
    }

    // tg: AntagInfoHeretic.tsx:353  KnowledgeNode
    private static UiNode KnowledgeNode(TguiContext c, UiValue data, UiValue node, string purchaseCategory, bool canBuy = true)
    {
        double charges = data.Num("charges");
        bool done = node.Truthy("done");
        bool disabled = node.Truthy("disabled");
        bool ascension = node.Truthy("ascension");
        double cost = node.Num("cost");
        bool isBuyable = canBuy && !done && !disabled;

        // tg: AntagInfoHeretic.tsx:362  iconState
        string iconState = !canBuy ? node.Str("bgr")
            : done ? "node_finished"
            : charges < cost || disabled ? "node_locked"
            : node.Str("bgr");

        var tooltip = new List<string> { node.Str("name"), "Result: " + Plain(node.Str("desc")) };
        if (!string.IsNullOrEmpty(node.Str("notice")))
            tooltip.Add(Plain(node.Str("notice")));
        if (!string.IsNullOrEmpty(node.Str("info")))
            tooltip.Add("Recipe: " + Plain(node.Str("info")));

        string size = ascension ? "192px" : "64px";
        UiValue iconParams = node.Field("icon_params");
        var picture = new UiNode(UiKind.Overlay) { Key = "picture", Width = size, Height = size }.With(
            new UiNode(UiKind.Box) { Key = "background", DmIcon = KnowledgeIcon, DmIconState = iconState, Width = size, Height = size },
            new UiNode(UiKind.Box) { Key = "icon", DmIcon = iconParams.Str("icon"), DmIconState = iconParams.Str("state"), Width = size, Height = size });
        if (isBuyable)
        {
            // tg: AntagInfoHeretic.tsx:437  the cost badge
            picture.With(new UiNode(UiKind.Box)
            {
                Key = "cost", Color = "white", Bold = true, Width = "16px", TextAlign = "center",
                Text = cost > 0 ? TguiFormat.JsNumber(cost) : "FREE",
            });
        }

        string path = node.Str("path");
        var button = new UiNode(UiKind.Button)
        {
            Key = "node:" + path, Color = "transparent", Tooltip = string.Join("\n", tooltip), Width = size, Height = size, Circular = true,
            OnClick = isBuyable ? () => c.Act("research", ("path", path), ("category", purchaseCategory)) : null,
        }.With(picture);

        var item = new UiNode(UiKind.StackItem) { Key = "node:" + path }.With(button);
        if (ascension)
            item.With(new UiNode(UiKind.Box) { Key = "dusk", TextAlign = "center", FontSize = "32px", Bold = true, Color = "#bd54e0", Text = "DUSK" });
        return item;
    }

    // tg: AntagInfoHeretic.tsx:461  KnowledgeShop
    private static UiNode KnowledgeShop(TguiContext c, UiValue data)
    {
        IReadOnlyList<UiValue> shop = data.Arr("knowledge_shop");
        var column = new UiNode(UiKind.Stack) { Key = "shop", Vertical = true, Fill = true };
        foreach (IGrouping<int, UiValue> tier in shop.GroupBy(knowledge => (int)knowledge.Num("depth")).OrderBy(group => group.Key))
        {
            var row = new UiNode(UiKind.Stack) { Key = "tier" + tier.Key, Wrap = true };
            foreach (UiValue knowledge in tier)
                row.With(KnowledgeNode(c, data, knowledge, knowledge.Str("category")));
            column.With(new UiNode(UiKind.StackItem) { Key = "tier" + tier.Key }.With(
                new UiNode(UiKind.Box) { Key = "label", Text = "Tier " + tier.Key }, row, new UiNode(UiKind.Divider) { Key = "rule" }));
        }
        return new UiNode(UiKind.Section) { Key = "shop", Title = "Knowledge Shop", Fill = true, Scrollable = true }.With(column);
    }

    // tg: AntagInfoHeretic.tsx:502  ResearchInfo
    private static UiNode ResearchInfo(TguiContext c, UiValue data)
    {
        double charges = data.Num("charges");
        var columns = new UiNode(UiKind.Stack) { Key = "research", Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "tree", Grow = 1 }.With(KnowledgeTree(c, data)));
        if (data.Arr("knowledge_shop").Count > 0)
            columns.With(new UiNode(UiKind.StackItem) { Key = "shop", Grow = 1 }.With(KnowledgeShop(c, data)));
        return new UiNode(UiKind.Stack) { Key = "research", Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "points", TextAlign = "center" }.With(new UiNode(UiKind.Html)
            {
                Key = "points", FontSize = "20px", TextValue = "You have <b>" + TguiFormat.JsNumber(charges) + "</b> " + Span(HereticBlue, Points(charges)) + " to spend.",
            }),
            new UiNode(UiKind.StackItem) { Key = "columns", Grow = 1 }.With(columns));
    }

    // tg: AntagInfoHeretic.tsx:534  PathInfo
    private static UiNode PathInfo(TguiContext c, UiValue data, IReadOnlyList<UiValue> paths, UiValue currentPath)
    {
        if (paths.Count == 0)
        {
            return new UiNode(UiKind.Section) { Key = "paths", Title = "Paths", Fill = true }.With(
                new UiNode(UiKind.NoticeBox) { Key = "none", Text = "No path of the Mansus is open yet." });
        }
        int bought = currentPath == null ? -1 : paths.ToList().FindIndex(path => path.Str("route") == currentPath.Str("route"));
        int currentTab = Math.Clamp(c.UseState("path_tab", bought != -1 ? bought : 0), 0, paths.Count - 1);
        var row = new UiNode(UiKind.Stack) { Key = "paths", Fill = true };
        if (currentPath == null)
        {
            var tabs = new UiNode(UiKind.Tabs) { Key = "path_tabs", Vertical = true, Fluid = true };
            for (int i = 0; i < paths.Count; i++)
            {
                int index = i;
                tabs.With(new UiNode(UiKind.Tab)
                {
                    Key = "path:" + i, Icon = "info", Text = paths[i].Str("route"), Selected = currentTab == index,
                    OnClick = () => c.SetState("path_tab", index),
                });
            }
            row.With(new UiNode(UiKind.StackItem) { Key = "path_tabs" }.With(tabs));
        }
        row.With(new UiNode(UiKind.StackItem) { Key = "path_content", Grow = 1 }.With(PathContent(c, data, paths[currentTab], currentPath != null)));
        return row;
    }

    // tg: AntagInfoHeretic.tsx:570  PathProCons
    private static UiNode PathProCons(string key, IReadOnlyList<UiValue> proconlist, string title)
    {
        var column = new UiNode(UiKind.Stack) { Key = key, Vertical = true }.With(
            TextItem("title", title + ":", bold: true));
        for (int i = 0; i < proconlist.Count; i++)
            column.With(TextItem("item" + i, "• " + proconlist[i].AsStr(), align: "left"));
        return column;
    }

    // tg: AntagInfoHeretic.tsx:593  PathContentUnselected
    private static UiNode PathContentUnselected(TguiContext c, UiValue data, UiValue path)
    {
        UiValue passive = path.Field("passive");
        IReadOnlyList<UiValue> passiveLines = passive.Arr("description");
        var abilities = new UiNode(UiKind.Stack) { Key = "abilities", Wrap = true, Justify = "center" };
        foreach (UiValue ability in path.Arr("preview_abilities"))
            abilities.With(KnowledgeNode(c, data, ability, null, canBuy: false));
        var description = new UiNode(UiKind.Stack) { Key = "description", Vertical = true };
        IReadOnlyList<UiValue> lines = path.Arr("description");
        for (int i = 0; i < lines.Count; i++)
            description.With(TextItem("line" + i, lines[i].AsStr()));

        return new UiNode(UiKind.Stack) { Key = "unselected", Vertical = true }.With(
            new UiNode(UiKind.StackItem) { Key = "start", TextAlign = "center" }.With(
                KnowledgeNode(c, data, path.Field("starting_knowledge"), "start"),
                new UiNode(UiKind.Html)
                {
                    Key = "complexity", FontSize = "16px",
                    TextValue = "<b>Complexity: " + Span("color:" + path.Str("complexity_color"), path.Str("complexity")) + "</b>",
                }),
            new UiNode(UiKind.StackItem) { Key = "description" }.With(description),
            new UiNode(UiKind.Divider) { Key = "divider1" },
            new UiNode(UiKind.StackItem) { Key = "passive_row" }.With(new UiNode(UiKind.Stack) { Key = "passive_row" }.With(
                new UiNode(UiKind.StackItem) { Key = "passive", Width = "50%" }.With(new UiNode(UiKind.Stack) { Key = "passive", Vertical = true }.With(
                    TextItem("name", "Passive: " + passive.Str("name"), bold: true),
                    Paragraph("recharge", "<i>" + passive.Str("recharge") + "</i>"),
                    TextItem("level1", passiveLines.Count > 0 ? passiveLines[0].AsStr() : ""))),
                new UiNode(UiKind.StackItem) { Key = "abilities", Width = "50%" }.With(new UiNode(UiKind.Stack) { Key = "abilities_column", Vertical = true }.With(
                    TextItem("title", "Path Abilities:", bold: true),
                    new UiNode(UiKind.StackItem) { Key = "nodes" }.With(abilities))))),
            new UiNode(UiKind.Divider) { Key = "divider2" },
            new UiNode(UiKind.StackItem) { Key = "procons" }.With(new UiNode(UiKind.Stack) { Key = "procons" }.With(
                new UiNode(UiKind.StackItem) { Key = "pros", Width = "50%" }.With(PathProCons("pros", path.Arr("pros"), "Pros")),
                new UiNode(UiKind.StackItem) { Key = "cons", Width = "50%" }.With(PathProCons("cons", path.Arr("cons"), "Cons")))));
    }

    // tg: AntagInfoHeretic.tsx:668  PathContentSelected
    private static UiNode PathContentSelected(UiValue path, double passiveLevel)
    {
        UiValue passive = path.Field("passive");
        var column = new UiNode(UiKind.Stack) { Key = "selected", Vertical = true };
        IReadOnlyList<UiValue> lines = path.Arr("description");
        for (int i = 0; i < lines.Count; i++)
            column.With(TextItem("line" + i, lines[i].AsStr()));
        column.With(
            TextItem("passive", "Passive: " + passive.Str("name") + ", level: " + TguiFormat.JsNumber(passiveLevel), bold: true),
            Paragraph("recharge", "<i>" + passive.Str("recharge") + "</i>"));
        IReadOnlyList<UiValue> levels = passive.Arr("description");
        for (int i = 0; i < levels.Count; i++)
        {
            column.With(TextItem("level" + i, "Level " + (i + 1) + "\n" + levels[i].AsStr(), color: passiveLevel >= i + 1 ? "#62cc67" : "#808080"));
        }
        column.With(TextItem("tips_title", "Tips:", bold: true, align: "left"));
        IReadOnlyList<UiValue> tips = path.Arr("tips");
        for (int i = 0; i < tips.Count; i++)
            column.With(TextItem("tip" + i, "• " + tips[i].AsStr(), align: "left"));
        return column;
    }

    // tg: AntagInfoHeretic.tsx:714  PathContent
    private static UiNode PathContent(TguiContext c, UiValue data, UiValue path, bool isPathSelected) =>
        new UiNode(UiKind.Section) { Key = "path:" + path.Str("route"), Title = path.Str("route"), TextAlign = "center", Fill = true, Scrollable = true }.With(
            isPathSelected ? PathContentSelected(path, data.Num("passive_level")) : PathContentUnselected(c, data, path));
}
