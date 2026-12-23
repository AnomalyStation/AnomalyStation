using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AchievementsAdminPanel;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Ported from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AchievementsAdminPanel.tsx, the admin's achievement metadata
// cleanup: the keys the database holds that no award in code has, to archive or clean up, and the archived ones, to clean up.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AchievementsAdminPanel
{
    // tg: AchievementsAdminPanel.tsx:12
    public static UiNode Render(TguiContext c)
    {
        UiValue d = c.Data;
        var orphaned = new UiNode(UiKind.LabeledList) { Key = "orphaned-list" };
        foreach (string key in d.Arr("orphaned_keys").Select(k => k.Text ?? ""))
            orphaned.With(new UiNode(UiKind.LabeledItem)
            {
                Key = "orphan:" + key, Label = "", Text = key,
                Buttons = new UiNode(UiKind.Box).With(
                    c.ButtonConfirm("archive:" + key, new UiNode(UiKind.Button) { Text = Tx.archive.Text, OnClick = () => c.Act("archive", ("key", key)) }),
                    c.ButtonConfirm("cleanup:" + key, new UiNode(UiKind.Button) { Text = Tx.cleanup.Text, OnClick = () => c.Act("cleanup_orphan", ("key", key)) })),
            });

        var archived = new UiNode(UiKind.LabeledList) { Key = "archived-list" };
        foreach (string key in d.Arr("archived_keys").Select(k => k.Text ?? ""))
            archived.With(new UiNode(UiKind.LabeledItem)
            {
                Key = "archived:" + key, Label = "", Text = key,
                Buttons = c.ButtonConfirm("archived-cleanup:" + key, new UiNode(UiKind.Button) { Text = Tx.cleanup.Text, OnClick = () => c.Act("cleanup_orphan", ("key", key)) }),
            });

        return c.Window(540, 680, Tx.achievements_admin_panel.Text, new UiNode(UiKind.Box) { Key = "content", Scrollable = true }.With(
            new UiNode(UiKind.Section) { Key = "orphaned", Title = Tx.orphaned_achievements.Text }.With(
                new UiNode(UiKind.NoticeBox)
                {
                    Key = "orphaned-notice",
                    Text = Tx.these_achievements_are_present_in_the_da.Text,
                },
                orphaned),
            new UiNode(UiKind.Section) { Key = "archived", Title = Tx.archived_achievements.Text }.With(
                new UiNode(UiKind.NoticeBox) { Key = "archived-notice", Text = Tx.archived_achievements_in_the_database.Text },
                archived)));
    }
}
