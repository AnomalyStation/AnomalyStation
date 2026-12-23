using Anomaly.Core.DmShim;
using Tx = Anomaly.Client.Texts.client_Shared_Play_SettingsGroups;

namespace Anomaly.Client.Shared;

/// <summary>
/// The header text of a foldable group of rows in the Settings window (Hud/OptionsPanel.cs, Group): ▾ and the title when the group is open,
/// ▸ and the title when it is folded, and then how many settings are inside.
/// </summary>
public static class SettingsGroups
{
    public static string Title(string title, bool open) => open ? Loc.T(Tx.text, title) : Loc.T(Tx.text_2, title);

    public static string Count(int settings) => settings == 1 ? Tx.n1_setting.Text : Loc.T(Tx.settings, settings);
}
