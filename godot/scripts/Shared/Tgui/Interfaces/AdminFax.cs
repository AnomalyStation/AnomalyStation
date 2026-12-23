using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AdminFax;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Ported from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AdminFax.tsx, the admin's Fax Panel: the fax machine to answer (with
// Follow), the paper (its name, the name on the fax log, the text and an optional stamp with its place and angle, and Preview), and the
// Send, Save and Create paper buttons.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AdminFax
{
    private static readonly string[] PaperNameOptions = { Tx.nanotrasen_official_report.Text, Tx.syndicate_report.Text };
    private static readonly string[] FromWhoOptions = { Tx.nanotrasen.Text, Tx.syndicate.Text };

    // tg: AdminFax.tsx:241  SourceButtons
    private static UiNode SourceButtons(string key, Action<string> setter, string[] options, string tooltip) => new UiNode(UiKind.Stack) { Key = key, Tooltip = tooltip }.With(
        new UiNode(UiKind.StackItem) { Key = "n", Grow = 1 }.With(new UiNode(UiKind.Button) { Key = key + ":n", Fluid = true, Icon = "n", Text = Tx.nanotrasen.Text, OnClick = () => setter(options[0]) }),
        new UiNode(UiKind.StackItem) { Key = "s", Grow = 1 }.With(new UiNode(UiKind.Button) { Key = key + ":s", Fluid = true, Icon = "s", Text = Tx.syndicate.Text, OnClick = () => setter(options[1]) }));

    // tg: AdminFax.tsx:28
    public static UiNode Render(TguiContext c)
    {
        List<string> faxes = c.Data.Arr("faxes").Select(f => f.AsStr()).ToList();
        List<string> stamps = c.Data.Arr("stamps").Select(s => s.AsStr()).ToList();

        string fax = c.UseState("fax", "");
        bool saved = c.UseState("saved", false);
        string paperName = c.UseState("paperName", "");
        string fromWho = c.UseState("fromWho", "");
        string rawText = c.UseState("rawText", "");
        string stamp = c.UseState("stamp", "");
        double stampX = c.UseState("stampX", 0.0);
        double stampY = c.UseState("stampY", 0.0);
        double stampAngle = c.UseState("stampAngle", 0.0);

        // tg: AdminFax.tsx:46  a chosen stamp adds "None" to the options, to take it back
        if (stamp.Length > 0)
            stamps.Insert(0, Tx.none.Text);

        UiNode stampControls = new UiNode(UiKind.StackItem) { Key = "stamp-controls", TextAlign = "center" };
        if (stamp.Length > 0)
            stampControls.With(
                new UiNode(UiKind.Box) { Key = "x", Bold = true, Text = Tx.x_coordinate.Text }.With(new UiNode(UiKind.NumberInput)
                {
                    Key = "x-input", Step = 1, Width = "45px", MinValue = 0, MaxValue = 300, Value = stampX, OnChange = v => c.SetState("stampX", v),
                }),
                new UiNode(UiKind.Box) { Key = "y", Bold = true, Text = Tx.y_coordinate.Text }.With(new UiNode(UiKind.NumberInput)
                {
                    Key = "y-input", Step = 1, Width = "45px", MinValue = 0, MaxValue = 400, Value = stampY, OnChange = v => c.SetState("stampY", v),
                }),
                new UiNode(UiKind.Box) { Key = "angle", TextAlign = "center" }.With(
                    new UiNode(UiKind.Box) { Key = "angle-title", Bold = true, Text = Tx.rotation_angle.Text },
                    new UiNode(UiKind.Knob) { Key = "angle-knob", Size = 1.5, Value = stampAngle, MinValue = 0, MaxValue = 360, OnChange = v => c.SetState("stampAngle", v) }));

        UiNode faxMenu = new UiNode(UiKind.Section)
        {
            Key = "fax", Title = Tx.fax_menu.Text,
            Buttons = new UiNode(UiKind.Button) { Key = "follow", Icon = "arrow-up", Text = Tx.follow.Text, Disabled = fax.Length == 0, OnClick = () => c.Act("follow", ("faxName", fax)) },
        }.With(new UiNode(UiKind.Dropdown)
        {
            Key = "fax-dropdown", Fluid = true, Options = faxes, TextValue = fax.Length > 0 ? fax : Tx.choose_fax_machine.Text, OnSelected = text => c.SetState("fax", text),
        });

        UiNode paper = new UiNode(UiKind.Section)
        {
            Key = "paper", Title = Tx.paper.Text,
            Buttons = new UiNode(UiKind.Button) { Key = "preview", Icon = "eye", Text = Tx.preview.Text, Disabled = !saved, OnClick = () => c.Act("preview", ("faxName", fax)) },
        }.With(new UiNode(UiKind.Stack) { Key = "paper-stack", Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "name" }.With(new UiNode(UiKind.Input) { Key = "name-input", Fluid = true, Tooltip = Tx.paper_name.Text, TextValue = paperName, OnInput = v => c.SetState("paperName", v) }),
            new UiNode(UiKind.StackItem) { Key = "name-sources" }.With(SourceButtons("name-source", v => c.SetState("paperName", v), PaperNameOptions, Tx.what_is_written_on_the_top_of.Text)),
            new UiNode(UiKind.Divider) { Key = "d1" },
            new UiNode(UiKind.StackItem) { Key = "from" }.With(new UiNode(UiKind.Input) { Key = "from-input", Fluid = true, Tooltip = Tx.from_who.Text, TextValue = fromWho, OnInput = v => c.SetState("fromWho", v) }),
            new UiNode(UiKind.StackItem) { Key = "from-sources" }.With(SourceButtons("from-source", v => c.SetState("fromWho", v), FromWhoOptions, Tx.what_was_written_in_fax_log.Text)),
            new UiNode(UiKind.Divider) { Key = "d2" },
            new UiNode(UiKind.StackItem) { Key = "text" }.With(new UiNode(UiKind.TextArea) { Key = "text-input", Fluid = true, Height = "200px", Wrap = true, Tooltip = Tx.your_message_here.Text, TextValue = rawText, OnInput = v => c.SetState("rawText", v) }),
            new UiNode(UiKind.Divider) { Key = "d3" },
            new UiNode(UiKind.StackItem) { Key = "stamp" }.With(new UiNode(UiKind.Dropdown)
            {
                Key = "stamp-dropdown", Fluid = true, Options = stamps, TextValue = stamp.Length > 0 ? stamp : Tx.choose_stamp_optional.Text,
                OnSelected = v => c.SetState("stamp", v == Tx.none.Text ? "" : v),
            }),
            stampControls));

        UiNode actions = new UiNode(UiKind.Section) { Key = "actions", Title = Tx.actions.Text }.With(
            new UiNode(UiKind.Button) { Key = "send", Icon = "paper-plane", Text = Tx.send.Text, Disabled = !saved || fax.Length == 0, OnClick = () => c.Act("send", ("faxName", fax)) },
            new UiNode(UiKind.Button)
            {
                Key = "save", Icon = "floppy-disk", Color = "green", Text = Tx.save.Text,
                OnClick = () =>
                {
                    c.SetState("saved", true);
                    c.Act("save", ("faxName", fax), ("paperName", paperName), ("rawText", rawText), ("stamp", stamp), ("stampX", stampX), ("stampY", stampY), ("stampAngle", stampAngle), ("fromWho", fromWho));
                },
            },
            new UiNode(UiKind.Button) { Key = "create", Icon = "circle-plus", Text = Tx.create_paper.Text, Disabled = !saved, OnClick = () => c.Act("createPaper", ("faxName", fax)) });

        // the content scrolls in the window's own area (<Window.Content scrollable>)
        return c.Window(400, 675, Tx.admin_fax_panel.Text, faxMenu, paper, actions);
    }
}
