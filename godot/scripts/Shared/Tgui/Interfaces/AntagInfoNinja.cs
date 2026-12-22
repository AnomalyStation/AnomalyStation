using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoNinja.tsx: the space ninja's info window, from
// the antagonist base's ui_static_data (the objectives and whether they can be replaced); the motto is not italic, the nodes have no italic. Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoNinja
{
    // tg: AntagInfoNinja.tsx:14
    public static UiNode Render(TguiContext c)
    {
        // tg: AntagInfoNinja.tsx:18  <Window width={550} height={450} theme="hackerman">
        c.WindowTheme = "hackerman";
        return c.Window(550, 450, null,
            new UiNode(UiKind.Box) { Key = "content", Fill = true }.With(
                // tg: AntagInfoNinja.tsx:20  <Icon size={30} name="spider" color="#003300" position="absolute" top="10%" left="10%" />
                new UiNode(UiKind.Icon) { Key = "spider", Icon = "spider", Color = "#003300", Size = 30, Backdrop = true, AnchorX = 0.1, AnchorY = 0.1 },
                new UiNode(UiKind.Section) { Key = "section", Fill = true, Scrollable = true }.With(
                    new UiNode(UiKind.Stack) { Key = "stack", Vertical = true, Color = "green" }.With(
                        new UiNode(UiKind.StackItem) { Key = "title", TextAlign = "center", FontSize = "20px" }.With(
                            new UiNode(UiKind.Box) { Key = "line1", Text = "I am an elite mercenary of the Spider Clan." },
                            new UiNode(UiKind.Box) { Key = "line2", Text = "A SPACE NINJA!" }),
                        new UiNode(UiKind.StackItem) { Key = "motto", TextAlign = "center",
                            Text = "Surprise is my weapon. Shadows are my armor. Without them, I am nothing." },
                        new UiNode(UiKind.StackItem) { Key = "suit" }.With(
                            new UiNode(UiKind.Section) { Key = "suit", Fill = true }.With(
                                new UiNode(UiKind.Box) { Key = "a", Wrap = true, Text = "Your advanced ninja suit contains many powerful modules." },
                                new UiNode(UiKind.Box) { Key = "b", Wrap = true, Text = "It can be recharged by right clicking on station APCs or other power sources, in order to drain their battery." },
                                new UiNode(UiKind.Box) { Key = "c", Wrap = true, Text = "Right clicking on some kinds of machines or items wearing your suit will hack them, to varying effect. Experiment and find out what you can do!" })),
                        // tg: AntagInfoNinja.tsx:41  <ObjectivePrintout objectives={objectives} objectiveFollowup={<ReplaceObjectivesButton .../>}>
                        new UiNode(UiKind.StackItem) { Key = "printout" }.With(
                            Objectives.ObjectivePrintout(c.Data.Arr("objectives"),
                                objectiveFollowup: Objectives.ReplaceObjectivesButton(c, c.Data.Truthy("can_change_objective"), "Adapt Mission Parameters", "green")))))));
    }
}
