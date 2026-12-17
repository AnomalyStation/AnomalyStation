using System.Linq;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/Puzzgrid.tsx: the puzzgrid's four-by-four board of
// answers (components/puzzgrid.dm ui_data), the solved groups on top as disabled rows, the lives left and the time left.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class Puzzgrid
{
    // tg: Puzzgrid.tsx:8
    private const int CellsPerGroup = 4;
    private const int CellWidth = 150;
    private const int CellHeight = 100;

    // tg: Puzzgrid.tsx:25
    private static UiNode Cell(string key, string answer, bool selected, bool disabled, Action onClick) =>
        new UiNode(UiKind.StackItem) { Key = key, Width = CellWidth }.With(
            new UiNode(UiKind.Button) { Key = key + ":b", Text = answer, Selected = selected, Disabled = disabled, Fluid = true, Wrap = true, TextAlign = "center", OnClick = onClick });

    // tg: Puzzgrid.tsx:47
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        IReadOnlyList<UiValue> solved = data.Arr("solved_groups");
        var solvedAnswers = new HashSet<string>();
        foreach (UiValue group in solved)
            foreach (UiValue a in group.Arr("answers"))
                solvedAnswers.Add(a.AsStr());
        var answersLeft = data.Arr("answers").Select(a => a.AsStr()).Where(a => !solvedAnswers.Contains(a)).ToList();
        var selectedAnswers = new HashSet<string>(data.Arr("selected_answers").Select(a => a.AsStr()));
        bool cooldown = data.Truthy("wrong_group_select_cooldown");

        var board = new UiNode(UiKind.Stack) { Key = "board", Vertical = true, Fill = true };
        int groupIndex = 0;
        foreach (UiValue group in solved)
        {
            var row = new UiNode(UiKind.Stack) { Key = "solved:" + groupIndex, Fill = true };
            int i = 0;
            foreach (UiValue a in group.Arr("answers"))
                row.With(Cell("solved:" + groupIndex + ":" + i++, a.AsStr(), false, true, null));
            board.With(new UiNode(UiKind.StackItem) { Key = "solved-item:" + groupIndex, Grow = 1 }.With(row));
            groupIndex++;
        }
        for (int r = 0; r < answersLeft.Count / CellsPerGroup; r++)
        {
            var row = new UiNode(UiKind.Stack) { Key = "row:" + r, Fill = true };
            for (int col = 0; col < CellsPerGroup; col++)
            {
                string answer = answersLeft[r * CellsPerGroup + col];
                bool selected = selectedAnswers.Contains(answer);
                row.With(Cell("cell:" + r + ":" + col, answer, selected, cooldown,
                    () => c.Act(selected ? "unselect" : "select", ("answer", UiValue.Of(answer)))));
            }
            board.With(new UiNode(UiKind.StackItem) { Key = "item:" + r, Grow = 1 }.With(row));
        }

        // tg draws the lives and the countdown absolutely at the window's top corners; here they are a strip above the board
        var header = new UiNode(UiKind.Stack) { Key = "header", Justify = "space-between" };
        double lives = data.Num("lives");
        header.With(new UiNode(UiKind.Box) { Key = "lives", Color = "red", FontSize = "30px",
            Text = solved.Count == CellsPerGroup - 2 ? string.Concat(Enumerable.Repeat("\u2665", (int)lives)) : "" });
        double timeLeft = data.Num("time_left");
        header.With(new UiNode(UiKind.Box) { Key = "time", TextAlign = "right", FontSize = "15px",
            Text = timeLeft != 0 ? TguiFormat.JsNumber(Math.Ceiling(timeLeft)) + "s" : "" });

        return c.Window(CellWidth * CellsPerGroup, CellHeight * CellsPerGroup + 40, data.Str("host"), header, board);
    }
}
