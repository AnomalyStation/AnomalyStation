using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AvatarHelp;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AvatarHelp.tsx (gaps BR1, D339): the avatar's domain
// information, the domain's help text and the six rules of bitrunning. A box's icon is drawn at the right of its title row (the kit's
// Section title is text).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AvatarHelp
{
    private const string DefaultHelp = "No information available! Ask for assistance if needed.";

    private static readonly (string Color, string Text, string Icon, string Title)[] BoxHelpEntries =
    {
        ("purple", Tx.study_the_area_and_do_what_needs.Text, "search-location", Tx.search.Text),
        ("green", Tx.bring_the_crate_to_the_designated_sendin.Text, "boxes", Tx.recover.Text),
        ("blue", Tx.the_ladder_represents_the_safest_way_to.Text, "plug", Tx.disconnect.Text),
        ("yellow", Tx.while_connected_you_are_somewhat_safe_fr.Text, "id-badge", Tx.security.Text),
        ("gold", Tx.generating_avatars_costs_tremendous_band.Text, "coins", Tx.limited_attempts.Text),
        ("red", Tx.remember_that_you_are_physically_linked.Text, "skull-crossbones", Tx.realized_danger.Text),
    };

    // tg: AvatarHelp.tsx:52
    public static UiNode Render(TguiContext c)
    {
        UiValue field = c.Data.Field("help_text");
        string helpText = field == null ? DefaultHelp : field.AsStr();

        UiNode Row(int first) => new UiNode(UiKind.StackItem) { Key = "row" + first, Grow = 1 }.With(
            new UiNode(UiKind.Stack) { Key = "row", Fill = true }.With(BoxHelp(first), BoxHelp(first + 1)));

        return c.Window(600, 600, Tx.domain_information.Text,
            new UiNode(UiKind.Stack) { Key = "view", Fill = true, Vertical = true }.With(
                new UiNode(UiKind.StackItem) { Key = "help", Grow = 1 }.With(
                    new UiNode(UiKind.Section) { Key = "help", Color = "good", Fill = true, Scrollable = true, Title = Tx.welcome_to_the_virtual_domain.Text }.With(
                        new UiNode(UiKind.Box) { Key = "text", Wrap = true, Text = helpText })),
                new UiNode(UiKind.StackItem) { Key = "boxes", Grow = 4 }.With(
                    new UiNode(UiKind.Stack) { Key = "boxes", Fill = true, Vertical = true }.With(Row(0), Row(2), Row(4)))));
    }

    // tg: AvatarHelp.tsx:101
    private static UiNode BoxHelp(int index)
    {
        (string color, string text, string icon, string title) = BoxHelpEntries[index];
        return new UiNode(UiKind.StackItem) { Key = "box" + index, Grow = 1 }.With(
            new UiNode(UiKind.Section)
            {
                Key = "box",
                Color = "label",
                Fill = true,
                Title = title,
                Buttons = new UiNode(UiKind.Icon) { Key = "icon", Color = color, Icon = icon },
            }.With(new UiNode(UiKind.Box) { Key = "text", Wrap = true, Text = text }));
    }
}
