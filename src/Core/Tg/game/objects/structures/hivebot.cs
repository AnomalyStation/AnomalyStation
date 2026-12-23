// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/structures/hivebot.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_structures_hivebot;

namespace Anomaly.Core.Tg;

// tg: code/game/objects/structures/hivebot.dm:2
public partial class obj_structure_hivebot_beacon : obj_structure
{
    // tg: code/game/objects/structures/hivebot.dm:11
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.Detach(do_smoke(2, this, loc));
        visible_message(span_bolddanger(I18n.T(Tx.warps_in, this)));
        playsound(loc, Dm.resource("sound/effects/empulse.ogg"), 25, TRUE);
        _addtimer(Dm.@new<datum_callback>(this, nameof(warpbots)), rand(1 * SECONDS, 1 * MINUTES), file: "code/game/objects/structures/hivebot.dm", line: 16);
        return dot;
    }

    // tg: code/game/objects/structures/hivebot.dm:18
    public virtual async DmTask warpbots()
    {
        icon_state = "def_radar";
        visible_message(span_danger(I18n.T(Tx.turns_on, this)));
        while (bot_amt > 0)
        {
            bot_amt--;
            switch (Dm.str(bot_type))
            {
                case "norm":
                    await Dm.new_async<mob_living_basic_hivebot>(get_turf(this));
                    break;
                case "range":
                    await Dm.new_async<mob_living_basic_hivebot_range>(get_turf(this));
                    break;
                case "rapid":
                    await Dm.new_async<mob_living_basic_hivebot_rapid>(get_turf(this));
                    break;
            }
        }
        await sleep(10 * SECONDS);
        visible_message(span_bolddanger(I18n.T(Tx.warps_out, this)));
        playsound(loc, Dm.resource("sound/effects/empulse.ogg"), 25, TRUE);
        qdel(this);
    }
}
