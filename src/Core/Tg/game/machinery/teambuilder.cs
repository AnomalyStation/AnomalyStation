// Translated from tgstation (snapshot 1d99bd7f): code/game/machinery/teambuilder.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_machinery_teambuilder;

namespace Anomaly.Core.Tg;

/**
 * Simple admin tool that enables players to be assigned to a VERY SHITTY, very visually distinct team, quickly and affordably.
 */
// tg: code/game/machinery/teambuilder.dm:5
public partial class obj_machinery_teambuilder : obj_machinery
{
    // tg: code/game/machinery/teambuilder.dm:20
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        add_filter("teambuilder", 2, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", team_color), Dm.kv("size", 2)));
        DmList loc_connections = TgState.Current.obj_machinery_teambuilder__Initialize__loc_connections ??= Dm.list(
            Dm.kv(COMSIG_ATOM_ENTERED, nameof(on_entered)));
        Waiting.NoSleep(AddElement(typeof(datum_element_connect_loc), loc_connections));
        return dot;
    }

    // tg: code/game/machinery/teambuilder.dm:28
    public override async DmTask<object> examine_more(mob user = null)
    {
        DmList dot = await base.examine_more(user) as DmList ?? Dm.list();
        Dm.append(ref dot, span_notice(I18n.T(Tx.you_see_a_hastily_written_note_on)));
        return dot;
    }

    // tg: code/game/machinery/teambuilder.dm:32
    [SignalHandler]
    public virtual void on_entered(datum source = null, atom_movable AM = null)
    {
        if (!ishuman(AM) && Dm.truthy(humans_only))
            return;
        if (Dm.truthy(AM.get_filter("teambuilder")))
            return;
        if (isliving(AM) && Dm.truthy(team_color))
            AM.add_filter("teambuilder", 2, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", team_color), Dm.kv("size", 2)));
        if (AM is mob_living_carbon_human human && Dm.truthy(team_radio))
        {
            obj_item_radio Radio = human.ears as obj_item_radio;
            if (Radio == null)
                return;
            Radio.set_frequency(team_radio);
        }
    }
}

public sealed partial class TgState
{
    internal DmList obj_machinery_teambuilder__Initialize__loc_connections;
}
