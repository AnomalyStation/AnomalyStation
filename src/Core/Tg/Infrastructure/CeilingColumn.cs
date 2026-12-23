using Tx = Anomaly.Core.Tg.Texts.Infrastructure_CeilingColumn;

using Anomaly.Core.DmShim;

namespace Anomaly.Core.Tg;

/// <summary>A full-cell structural support using the existing wall construction, damage and dismantling rules.</summary>
// No [DmPath]: tg has no such type, and the type registry lists only tg's generated TypeOrder (DV183).
public sealed class turf_closed_wall_ceiling_column : turf_closed_wall
{
    public turf_closed_wall_ceiling_column()
    {
        name = I18n.T(Tx.ceiling_support_column);
        desc = I18n.T(Tx.a_full_height_structural_column_anchorin);
    }
}
