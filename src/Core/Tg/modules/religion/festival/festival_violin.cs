// Translated from tgstation (snapshot 1d99bd7f): code/modules/religion/festival/festival_violin.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_religion_festival_festival_violin;

namespace Anomaly.Core.Tg;

// The whole file: the festival god's violin, which tells its player a song's length against the length a finishing effect needs.
// The var block is generated (D111).

// tg: code/modules/religion/festival/festival_violin.dm:1
public partial class obj_item_instrument_violin_festival : obj_item_instrument_violin
{
    // tg: code/modules/religion/festival/festival_violin.dm:7
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        RegisterSignal(this, COMSIG_INSTRUMENT_START, nameof(on_instrument_start));
        return dot;
    }

    /// signal fired when the festival instrument starts to play.
    // tg: code/modules/religion/festival/festival_violin.dm:12
    [SignalHandler]
    public virtual void on_instrument_start(datum source = null, datum_song starting_song = null, atom player = null)
    {
        if (starting_song == null || !isliving(player))
            return;
        analyze_song(starting_song, player as mob_living);
    }

    ///Reports some relevant information when the song begins playing.
    // tg: code/modules/religion/festival/festival_violin.dm:20
    public virtual void analyze_song(datum_song song = null, mob_living playing_song = null)
    {
        DmList analysis = Dm.list();
        //check tempo and lines
        float song_length = song.lines.len * song.tempo;
        Dm.append(ref analysis, span_revenbignotice(I18n.T(Tx.speaks_to_you, this)));
        Dm.append(ref analysis, span_revennotice(I18n.T(Tx.this_song_has_lines_and_a_tempo, song.lines.len, song.tempo)));
        Dm.append(ref analysis, span_revennotice(I18n.T(Tx.multiplying_these_together_gives_a_song, song_length)));
        Dm.append(ref analysis, span_revennotice(I18n.T(Tx.to_get_a_finishing_effect_from_your, GLOB.deity, FESTIVAL_SONG_LONG_ENOUGH)));

        to_chat(playing_song, analysis.Join("\n"));
    }
}
