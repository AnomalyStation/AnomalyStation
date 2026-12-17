// Translated from tgstation (snapshot 1d99bd7f): code/__DEFINES/ctf.dm (the CTF games list)
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;

namespace Anomaly.Core.Tg;

public partial class datum_controller_global_vars : datum_controller
{
    // tg: code/__DEFINES/ctf.dm:11  GLOBAL_LIST_EMPTY(ctf_games)
    public DmList ctf_games;

    // tg: code/__DEFINES/ctf.dm:11  (GLOBAL_MANAGED(ctf_games, list()), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalctf_games()
    {
        ctf_games = Dm.list();
        Dm.append(ref gvars_datum_init_order, "ctf_games");
    }
}
