// Translated from tgstation (snapshot 1d99bd7f): code/datums/cinematics/narsie_summon.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the two endings of the blood cult's summoning. The var block is generated.

/// A blood cult summoned Nar'sie, and most of the station was harvested or converted!
// tg: code/datums/cinematics/narsie_summon.dm:2
public partial class datum_cinematic_cult_arm : datum_cinematic // Colloquially known as "the arm"
{
    // tg: code/datums/cinematics/narsie_summon.dm:4
    public override async DmTask play_cinematic()
    {
        screen.icon_state = null;
        flick("intro_cult", screen);
        await stoplag(2.5f * SECONDS);
        play_cinematic_sound(Dm.sound("sound/effects/magic/enter_blood.ogg"));
        await stoplag(2.8f * SECONDS);
        play_cinematic_sound(Dm.sound("sound/machines/terminal/terminal_off.ogg"));
        await stoplag(2 * SECONDS);
        flick("station_corrupted", screen);
        play_cinematic_sound(Dm.sound("sound/effects/ghost.ogg"));
        await stoplag(7 * SECONDS);
        if (special_callback != null)
            await special_callback.Invoke();
    }
}

/// A blood cult summoned Nar'sie, but some badass (or admin) managed to destroy Nar'sie themselves.
// tg: code/datums/cinematics/narsie_summon.dm:16
public partial class datum_cinematic_cult_fail : datum_cinematic
{
    // tg: code/datums/cinematics/narsie_summon.dm:18
    public override async DmTask play_cinematic()
    {
        screen.icon_state = "station_intact";
        await stoplag(2 * SECONDS);
        play_cinematic_sound(Dm.sound("sound/music/antag/bloodcult/narsie_rises.ogg"));
        await stoplag(6 * SECONDS);
        play_cinematic_sound(Dm.sound("sound/effects/explosion/explosion_distant.ogg"));
        await stoplag(1 * SECONDS);
        play_cinematic_sound(Dm.sound("sound/effects/magic/demon_dies.ogg"));
        await stoplag(3 * SECONDS);
        if (special_callback != null)
            await special_callback.Invoke();
    }
}
