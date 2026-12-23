using System;
using System.Collections.Generic;
using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AntagInfoChangeling;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoChangeling.tsx (gaps K1, D327): the
// changeling's info window, from /datum/antagonist/changeling's ui_data (changeling.dm:1017) and the antagonist's ui_static_data: the
// intro with the absorbed DNA count and the objectives (with the button that evolves new directives), the abilities' guide, the
// betrayal warning, the stolen memories with their dropdown and the stolen antagonist information. The guide's paragraphs mix inline
// styled words (tg's span styles), so each is the chat's HTML text (UiKind.Html, which reads inline color and font-weight); tg's
// Dimmer is the box it covers. Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoChangeling
{
    // tg: AntagInfoChangeling.tsx:21-54  hivestyle, absorbstyle, revivestyle, transformstyle, storestyle, hivemindstyle, fallenstyle
    private const string HiveStyle = "font-weight:bold;color:yellow";
    private const string AbsorbStyle = "color:red;font-weight:bold";
    private const string ReviveStyle = "color:lightblue;font-weight:bold";
    private const string TransformStyle = "color:orange;font-weight:bold";
    private const string StoreStyle = "color:lightgreen;font-weight:bold";
    private const string HivemindStyle = "color:violet;font-weight:bold";
    private const string FallenStyle = "color:black;font-weight:bold";

    private static string Span(string style, string text) => "<span style='" + style + "'>" + text + "</span>";

    // tg: AntagInfoChangeling.tsx:71
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        // tg: AntagInfoChangeling.tsx:73  <Window width={720} height={750}>
        return c.Window(720, 750, null,
            new UiNode(UiKind.Stack) { Key = "changeling", Vertical = true, Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "intro", Height = 16 }.With(IntroductionSection(c, data)),
                new UiNode(UiKind.StackItem) { Key = "abilities", Grow = 4 }.With(AbilitiesSection(data)),
                BetrayalWarning(),
                new UiNode(UiKind.StackItem) { Key = "stolen", Grow = 3 }.With(
                    new UiNode(UiKind.Stack) { Key = "stolen", Fill = true }.With(
                        new UiNode(UiKind.StackItem) { Key = "memories", Grow = 1 }.With(MemoriesSection(c, data)),
                        new UiNode(UiKind.StackItem) { Key = "patterns", Grow = 1 }.With(VictimPatternsSection(data))))));
    }

    // tg: AntagInfoChangeling.tsx:105  IntroductionSection
    private static UiNode IntroductionSection(TguiContext c, UiValue data)
    {
        string true_name = data.Str("true_name");
        string hive_name = data.Str("hive_name");
        var dna = new UiNode(UiKind.Button)
        {
            Key = "dna", Icon = "dna", Tooltip = Tx.absorbed_dna.Text, Color = "purple", Text = TguiFormat.JsNumber(data.Num("absorbed_dna")),
        };
        return new UiNode(UiKind.Section) { Key = "intro", Title = Tx.intro.Text, Fill = true, Scrollable = true, Buttons = dna }.With(
            new UiNode(UiKind.Stack) { Key = "intro", Vertical = true, Fill = true }.With(
                // tg: AntagInfoChangeling.tsx:133  You are {true_name} from the <span style={hivestyle}> {hive_name}</span>.
                new UiNode(UiKind.StackItem) { Key = "name" }.With(new UiNode(UiKind.Stack) { Key = "name" }.With(
                    new UiNode(UiKind.Box) { Key = "you", FontSize = "25px", Text = Loc.T(Tx.you_are_from_the, true_name) },
                    new UiNode(UiKind.Box) { Key = "hive", FontSize = "25px", Bold = true, Color = "yellow", Text = " " + hive_name },
                    new UiNode(UiKind.Box) { Key = "dot", FontSize = "25px", Text = "." })),
                // tg: AntagInfoChangeling.tsx:137  <ObjectivePrintout objectives={objectives} objectiveFollowup={<ReplaceObjectivesButton .../>} />
                new UiNode(UiKind.StackItem) { Key = "objectives" }.With(Objectives.ObjectivePrintout(data.Arr("objectives"),
                    objectiveFollowup: Objectives.ReplaceObjectivesButton(c, data.Truthy("can_change_objective"), Tx.evolve_new_directives.Text, "green")))));
    }

    private static UiNode Paragraph(string key, string html) =>
        new UiNode(UiKind.StackItem) { Key = key, Grow = 1 }.With(new UiNode(UiKind.Html) { Key = key, TextValue = Span("color:#a0a0a0", html) });

    // tg: AntagInfoChangeling.tsx:153  AbilitiesSection
    private static UiNode AbilitiesSection(UiValue data)
    {
        string true_name = data.Str("true_name");
        return new UiNode(UiKind.Section) { Key = "abilities", Title = Tx.abilities.Text, Fill = true }.With(
            new UiNode(UiKind.Stack) { Key = "abilities", Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "column1", Grow = 1 }.With(new UiNode(UiKind.Stack) { Key = "column1", Fill = true, Vertical = true }.With(
                    // tg: AntagInfoChangeling.tsx:161
                    Paragraph("absorb", Loc.T(Tx.your_ability_allows_you_to_steal_the, Span(AbsorbStyle, Tx.absorb_dna.Text), Span(AbsorbStyle, Tx.extract_dna_sting.Text))),
                    new UiNode(UiKind.Divider) { Key = "divider1" },
                    // tg: AntagInfoChangeling.tsx:169
                    Paragraph("revive", Loc.T(Tx.your_ability_allows_you_to_revive_it, Span(ReviveStyle, Tx.reviving_stasis.Text))))),
                new UiNode(UiKind.Divider) { Key = "divider2" },
                new UiNode(UiKind.StackItem) { Key = "column2", Grow = 1 }.With(new UiNode(UiKind.Stack) { Key = "column2", Fill = true, Vertical = true }.With(
                    // tg: AntagInfoChangeling.tsx:182
                    Paragraph("transform", Loc.T(Tx.your_ability_allows_you_to_change_into, Span(TransformStyle, Tx.transform.Text))),
                    new UiNode(UiKind.Divider) { Key = "divider3" },
                    // tg: AntagInfoChangeling.tsx:190
                    Paragraph("store", Loc.T(Tx.the_is_where_you_purchase_more_abilities, Span(StoreStyle, Tx.cellular_emporium.Text))))),
                new UiNode(UiKind.Divider) { Key = "divider4" },
                new UiNode(UiKind.StackItem) { Key = "column3", Grow = 1 }.With(new UiNode(UiKind.Stack) { Key = "column3", Fill = true, Vertical = true }.With(
                    // tg: AntagInfoChangeling.tsx:203
                    Paragraph("chemicals", Loc.T(Tx.all_abilities_require_using_you_can_see, Span(HivemindStyle, "chemicals"), Span(AbsorbStyle, Tx.absorbing.Text))),
                    new UiNode(UiKind.Divider) { Key = "divider5" },
                    // tg: AntagInfoChangeling.tsx:213
                    Paragraph("hivemind", Loc.T(Tx.all_changelings_regardless_of_origin_are, Span(HivemindStyle, "hivemind"), Span(HivemindStyle, true_name), Span(HivemindStyle, ":g")))))));
    }

    // tg: AntagInfoChangeling.tsx:229  BetrayalWarning
    private static UiNode BetrayalWarning()
    {
        return new UiNode(UiKind.NoticeBox) { Key = "betrayal", Color = "danger" }.With(new UiNode(UiKind.Html)
        {
            Key = "betrayal",
            TextValue = Loc.T(Tx.other_changelings_are_strong_allies_but, Span(FallenStyle, Tx.fallen_changeling.Text)),
        });
    }

    // tg: AntagInfoChangeling.tsx:241  MemoriesSection
    private static UiNode MemoriesSection(TguiContext c, UiValue data)
    {
        IReadOnlyList<UiValue> memories = data.Arr("memories");
        // tg: AntagInfoChangeling.tsx:244  const [selectedMemory, setSelectedMemory] = useState((!!memories && memories[0]) || null)
        string selectedName = c.UseState<string>("selectedMemory", memories.Count > 0 ? memories[0].Str("name") : null);
        UiValue selectedMemory = memories.FirstOrDefault(m => m.Str("name") == selectedName);
        var info = new UiNode(UiKind.Button)
        {
            Key = "info", Icon = "info",
            Tooltip = Tx.absorbing_targets_allows_you_to_collect.Text,
        };
        var section = new UiNode(UiKind.Section) { Key = "memories", Title = Tx.stolen_memories.Text, Fill = true, Scrollable = memories.Count > 0, Buttons = info };
        // tg: AntagInfoChangeling.tsx:271  (!!memories && !memories.length && <Dimmer fontSize="20px">Absorb a victim first!</Dimmer>) || ...
        if (memories.Count == 0)
            return section.With(new UiNode(UiKind.Box) { Key = "dimmer", FontSize = "20px", TextAlign = "center", Text = Tx.absorb_a_victim_first.Text });
        return section.With(new UiNode(UiKind.Stack) { Key = "memories", Vertical = true }.With(
            new UiNode(UiKind.StackItem) { Key = "dropdown" }.With(new UiNode(UiKind.Dropdown)
            {
                Key = "memory", Width = "100%",
                Options = memories.Select(m => m.Str("name")).ToArray(),
                TextValue = selectedMemory?.Str("name"),
                OnSelected = name => c.SetState("selectedMemory", name),
            }),
            new UiNode(UiKind.StackItem) { Key = "story" }.With(new UiNode(UiKind.Box) { Key = "story", Wrap = true, Text = selectedMemory?.Str("story") ?? "" })));
    }

    // tg: AntagInfoChangeling.tsx:285  VictimPatternsSection
    private static UiNode VictimPatternsSection(UiValue data)
    {
        string stolen_antag_info = data.Str("stolen_antag_info", null);
        var section = new UiNode(UiKind.Section) { Key = "patterns", Title = Tx.additional_stolen_information.Text, Fill = true, Scrollable = !string.IsNullOrEmpty(stolen_antag_info) };
        if (string.IsNullOrEmpty(stolen_antag_info))
            return section.With(new UiNode(UiKind.Box) { Key = "dimmer", FontSize = "20px", TextAlign = "center", Text = Tx.absorb_a_victim_first.Text });
        return section.With(new UiNode(UiKind.Box) { Key = "info", Wrap = true, Text = stolen_antag_info });
    }
}
