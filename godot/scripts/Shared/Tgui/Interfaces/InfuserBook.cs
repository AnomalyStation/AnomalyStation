using System.Collections.Generic;
using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_InfuserBook;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/InfuserBook.tsx (gaps P3b, D327): the DNA infusion manual:
// the chapter tabs in rows of three (the restricted tier 3 shown and not clickable), the introduction, an entry's page with its tier
// button, description, threshold, qualities and source, and the page turning (the server plays the page sound). BlockQuote is a
// wrapped Box; the introduction's bold sentence is its own bold Box. Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class InfuserBook
{
    // tg: InfuserBook.tsx:40
    private const double PAGE_HEIGHT = 30;

    private sealed record TierData(string Name, string Desc, string Icon);

    // tg: InfuserBook.tsx:42  TIER2TIERDATA
    private static readonly TierData[] Tier2TierData =
    {
        new(Tx.lesser_mutant.Text, Tx.lesser_mutants_usually_have_a_smaller_li.Text, "circle-o"),
        new(Tx.regular_mutant.Text, Tx.regular_mutants_all_have_bonuses_for_inf.Text, "circle-half-stroke"),
        new(Tx.greater_mutant.Text, Tx.greater_mutants_have_stronger_upsides_an.Text, "circle"),
        new(Tx.abberation.Text, Tx.weve_been_able_to_get_stronger_mutants.Text, "teeth"),
    };

    private static readonly string[] Tabs =
    {
        Tx.introduction.Text,
        Tx.tier_0_lesser_mutants.Text,
        Tx.tier_1_regular_mutants.Text,
        Tx.tier_2_greater_mutants.Text,
        Tx.tier_3_abberations_restricted.Text,
    };

    // tg: InfuserBook.tsx:291  paginateEntries: the introduction's empty chapter, then one chapter per tier up to the highest
    private static List<List<UiValue>> PaginateEntries(IReadOnlyList<UiValue> collection)
    {
        double maxTier = -1;
        foreach (UiValue entry in collection)
            maxTier = System.Math.Max(maxTier, entry.Num("tier"));
        var pages = new List<List<UiValue>>();
        for (double tier = -1; tier <= maxTier; tier++)
        {
            double t = tier;
            pages.Add(collection.Where(entry => entry.Num("tier") == t).ToList());
        }
        return pages;
    }

    // tg: InfuserBook.tsx:85
    public static UiNode Render(TguiContext c)
    {
        IReadOnlyList<UiValue> entries = c.Data.Arr("entries");
        int chapter = c.UseState("chapter", 0);
        int pageInChapter = c.UseState("pageInChapter", 0);
        List<List<UiValue>> paginatedEntries = PaginateEntries(entries);
        UiValue currentEntry = chapter < paginatedEntries.Count && pageInChapter < paginatedEntries[chapter].Count ? paginatedEntries[chapter][pageInChapter] : null;

        void SwitchChapter(int newChapter)
        {
            if (chapter == newChapter)
                return;
            c.SetState("chapter", newChapter);
            c.SetState("pageInChapter", 0);
            c.Act("play_flip_sound"); // just so we can play a sound fx on page turn
        }

        void SetPage(int newPage)
        {
            int newChapter = chapter;
            int newPageInChapter;
            if (newPage < 0)
            {
                if (chapter == 0)
                    return;
                newChapter = chapter - 1;
                newPageInChapter = System.Math.Max(paginatedEntries[chapter - 1].Count - 1, 0);
            }
            else if (newPage > paginatedEntries[chapter].Count - 1)
            {
                if (chapter == 3)
                    return;
                newPageInChapter = 0;
                newChapter = chapter + 1;
            }
            else
                newPageInChapter = newPage;
            c.SetState("chapter", newChapter);
            c.SetState("pageInChapter", newPageInChapter);
            c.Act("play_flip_sound"); // just so we can play a sound fx on page turn
        }

        bool restrictedNext = chapter == 3 && pageInChapter == 0;

        var tabRows = new UiNode(UiKind.StackItem) { Key = "tabs" };
        for (int row = 0; row * 3 < Tabs.Length; row++)
        {
            var tabs = new UiNode(UiKind.Tabs) { Key = "tab-row:" + row, Height = "30px", Fill = true, Fluid = true };
            foreach (string tab in Tabs.Skip(row * 3).Take(3))
            {
                int tabIndex = System.Array.IndexOf(Tabs, tab);
                string tabIcon = tabIndex - 1 >= 0 && tabIndex - 1 < Tier2TierData.Length ? Tier2TierData[tabIndex - 1].Icon : "info";
                tabs.With(new UiNode(UiKind.Tab)
                {
                    Key = "tab:" + tabIndex,
                    Icon = tabIcon,
                    Selected = chapter == tabIndex,
                    OnClick = tabIndex == 4 ? null : () => SwitchChapter(tabIndex),
                }.With(new UiNode(UiKind.Box) { Key = "tab-name", Color = tabIndex == 4 ? "red" : null, Text = tab }));
            }
            tabRows.With(tabs);
        }

        int pages = (chapter < paginatedEntries.Count ? paginatedEntries[chapter].Count : 0) + (chapter == 0 ? 1 : 0);
        var turning = new UiNode(UiKind.StackItem) { Key = "turning", TextAlign = "center" }.With(new UiNode(UiKind.Stack) { FontSize = "18px", Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "last", Grow = 2 }.With(new UiNode(UiKind.Button) { Key = "last-page", Fluid = true, Text = Tx.last_page.Text, OnClick = () => SetPage(pageInChapter - 1) }),
            new UiNode(UiKind.StackItem) { Key = "count", Grow = 1 }.With(new UiNode(UiKind.Section) { Key = "page-count", Fill = true }.With(
                new UiNode(UiKind.Box) { Key = "page", TextAlign = "center", Text = Loc.T(Tx.page, pageInChapter + 1, pages) })),
            new UiNode(UiKind.StackItem) { Key = "next", Grow = 2 }.With(new UiNode(UiKind.Button)
            {
                Key = "next-page",
                Fluid = true,
                Color = restrictedNext ? "black" : null,
                Text = restrictedNext ? Tx.restricted.Text : Tx.next_page.Text,
                OnClick = () => SetPage(pageInChapter + 1),
            })));

        return c.Window(620, 500, Tx.dna_infusion_manual.Text, new UiNode(UiKind.Stack) { Key = "book", Vertical = true }.With(
            tabRows,
            new UiNode(UiKind.StackItem) { Key = "page-body" }.With(chapter == 0 ? Instructions() : currentEntry != null ? Entry(currentEntry) : null),
            turning));
    }

    // tg: InfuserBook.tsx:201  InfuserInstructions
    private static UiNode Instructions() =>
        new UiNode(UiKind.Section) { Key = "instructions", Title = Tx.dna_infusion_guide.Text, Height = PAGE_HEIGHT }.With(new UiNode(UiKind.Stack) { Vertical = true }.With(
            new UiNode(UiKind.StackItem) { Key = "q1", FontSize = "16px", Text = Tx.what_does_it_do.Text },
            new UiNode(UiKind.StackItem) { Key = "a1" }.With(
                new UiNode(UiKind.Box) { Key = "a1-text", Color = "label", Wrap = true, Text = Tx.dna_infusion_is_the_practice_of_integrat.Text },
                new UiNode(UiKind.Box) { Key = "a1-bold", Color = "label", Bold = true, Wrap = true, Text = Tx.above_all_else_you_have_to_understand.Text }),
            new UiNode(UiKind.StackItem) { Key = "q2", FontSize = "16px", Text = Tx.im_sold_how_do_i_do_it.Text },
            new UiNode(UiKind.StackItem) { Key = "a2" }.With(
                new UiNode(UiKind.Box) { Key = "step1", Color = "label", Wrap = true, Text = Tx.n1_load_a_dead_creature_into_the.Text },
                new UiNode(UiKind.Box) { Key = "step2", Color = "label", Text = Tx.n2_enter_the_machine_like_you_would.Text },
                new UiNode(UiKind.Box) { Key = "step3", Color = "label", Text = Tx.n3_have_someone_activate_the_machine_exte.Text },
                new UiNode(UiKind.Box) { Key = "done", Color = "white", Wrap = true, Text = Tx.and_youre_done_note_that_the_infusion.Text })));

    // tg: InfuserBook.tsx:246  InfuserEntry
    private static UiNode Entry(UiValue entry)
    {
        int tier = (int)entry.Num("tier");
        TierData tierData = tier >= 0 && tier < Tier2TierData.Length ? Tier2TierData[tier] : Tier2TierData[0];
        string threshold = entry.Str("threshold_desc", null);
        string name = entry.Str("name");
        var qualities = new UiNode(UiKind.StackItem) { Key = "qualities", Grow = 1 }.With(new UiNode(UiKind.Box) { Key = "qualities-title", Text = Tx.qualities.Text });
        int index = 0;
        foreach (UiValue quality in entry.Arr("qualities"))
            qualities.With(new UiNode(UiKind.Box) { Key = "quality:" + index++, Color = "label", Wrap = true, Text = "- " + quality.AsStr() });
        return new UiNode(UiKind.Section)
        {
            Key = "entry",
            Fill = true,
            Title = Loc.T(Tx.mutant, name),
            Height = PAGE_HEIGHT,
            Buttons = new UiNode(UiKind.Button) { Key = "tier", Tooltip = tierData.Desc, Icon = tierData.Icon, Text = tierData.Name },
        }.With(new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "quote" }.With(new UiNode(UiKind.Box)
            {
                Key = "desc",
                Wrap = true,
                Text = entry.Str("desc") + " " + (!string.IsNullOrEmpty(threshold) ? "If a subject infuses with enough DNA, " + threshold : ""),
            }),
            qualities,
            new UiNode(UiKind.Divider) { Key = "divider" },
            new UiNode(UiKind.StackItem) { Key = "source" }.With(new UiNode(UiKind.Stack).With(
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Box) { Key = "source-pre", Text = Tx.created_from_infusing.Text }),
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Box) { Key = "source-mob", Color = name == "Rejected" ? "red" : "green", Text = entry.Str("infuse_mob_name") }),
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Box) { Key = "source-post", Text = Tx.dna_into_a_subject.Text })))));
    }
}
