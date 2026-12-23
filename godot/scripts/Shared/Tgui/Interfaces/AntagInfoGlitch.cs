using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AntagInfoGlitch;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoGlitch.tsx: the bitrunning glitch's info
// window (the cyber police, the cyber tactical unit, the netguardian prime and the domain's ghost actors), from /datum/antagonist's
// ui_static_data (antag_datum.dm:143), drawn as a terminal listing. Its lines mix inline styled words (tg's span styles), so each is
// the chat's HTML text (UiKind.Html, which reads inline color and font-size). Original copyright and license: tgstation, AGPL-3.0
// (code). See ../tgstation/LICENSE.

public static class AntagInfoGlitch
{
    // tg: AntagInfoGlitch.tsx:12-19  textStyles
    private const string VariableStyle = "color:white";
    private const string DangerStyle = "color:red";

    private static string Span(string style, string text) => "<span style='" + style + "'>" + text + "</span>";

    // The chat's HTML text does not size itself to its lines in a scrolling section: each line takes the height its words wrap to
    // in the 350 px window (about 45 characters a line of 13 px text, 21 px each).
    private static UiNode Line(string key, string html, string fontSize = null, bool bold = false)
    {
        int characters = System.Text.RegularExpressions.Regex.Replace(html, "<[^>]*>", "").Length;
        int lines = Math.Max(1, (characters + 44) / 45);
        return new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Html)
        {
            Key = key,
            TextValue = Span((bold ? "font-weight:bold;" : "") + (fontSize != null ? "font-size:" + fontSize : ""), html),
            Height = (lines * 21 + (fontSize != null ? 8 : 4)) + "px",
        });
    }

    // tg: AntagInfoGlitch.tsx:21
    public static UiNode Render(TguiContext c)
    {
        string antag_name = c.Data.Str("antag_name");
        IReadOnlyList<UiValue> objectives = c.Data.Arr("objectives");
        string explanation = objectives.Count > 0 ? objectives[0].Str("explanation") : "";
        // tg: AntagInfoGlitch.tsx:26  <Window width={350} height={450} theme="ntos_terminal"><Section scrollable fill><Stack fill vertical>
        c.WindowTheme = "ntos_terminal";
        var stack = new UiNode(UiKind.Stack) { Key = "terminal", Vertical = true, Fill = true };
        stack.With(
            Line("fn", Tx.fn_terminate_intruders_ref.Text),
            new UiNode(UiKind.Divider) { Key = "divider1" },
            // tg: AntagInfoGlitch.tsx:32
            Line("init", Span(VariableStyle, Loc.T(Tx.initialize, antag_name)), "16px", bold: true),
            // tg: AntagInfoGlitch.tsx:35
            Line("crime", Loc.T(Tx.is_a_crime_your_mission_organic_intruder, Span(DangerStyle, Tx.bitrunning.Text), Span(VariableStyle, Tx.eliminate.Text))));
        foreach (UiNode node in SpecificInfo(antag_name))
            stack.With(node);
        stack.With(
            new UiNode(UiKind.Divider) { Key = "divider2" },
            // tg: AntagInfoGlitch.tsx:44
            new UiNode(UiKind.StackItem) { Key = "objective" }.With(new UiNode(UiKind.Box) { Key = "objective", Opacity = 0.6, Text = "// " + explanation, Wrap = true }),
            Line("targets", Loc.T(Tx.@const, Span(VariableStyle, Tx.targets.Text))),
            Line("intruders", Span(VariableStyle, "system.") + Span(DangerStyle, Tx.intruders.Text)),
            Line("while", Loc.T(Tx.while_life_dead, Span(VariableStyle, Tx.targets.Text), Span(VariableStyle, "stat."))),
            Line("kill", Span(VariableStyle, "action.") + Span(DangerStyle, Tx.kill.Text)),
            Line("call", "terminate_intruders([0x70cf4020])"));
        return c.Window(350, 450, null,
            new UiNode(UiKind.Section) { Key = "glitch", Scrollable = true, Fill = true }.With(stack));
    }

    // tg: AntagInfoGlitch.tsx:72  SpecificInfo
    private static IEnumerable<UiNode> SpecificInfo(string antag_name)
    {
        switch (antag_name)
        {
            case "Cyber Police":
                yield return Line("specific1", Loc.T(Tx.to_assist_your_task_your_program_has, Span(VariableStyle, Tx.martial_arts.Text)));
                yield return Line("specific2", Loc.T(Tx.ranged_weaponry_is_ballistic_defense_is, Span(DangerStyle, "forbidden")));
                break;
            case "Cyber Tac":
                yield return Line("specific1", Loc.T(Tx.you_are_an_advanced_combat_unit_you, Span(VariableStyle, Tx.lethal_weaponry.Text)));
                yield return Line("specific2", Loc.T(Tx.organic_life_at_any_cost, Span(DangerStyle, Tx.terminate.Text)));
                break;
            case "NetGuardian Prime":
                yield return Line("specific1", Span(DangerStyle + ";font-size:16px", Tx.organic_life_must_be_terminated.Text));
                break;
        }
    }
}
