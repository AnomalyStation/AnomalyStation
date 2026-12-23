// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/smites/immerse.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_admin_smites_immerse;

namespace Anomaly.Core.Tg;

/// "Fully immerses" the player, making them manually breathe and blink
// tg: code/modules/admin/smites/immerse.dm:2
public partial class datum_smite_immerse : datum_smite
{
    // tg: code/modules/admin/smites/immerse.dm:5
    public override async DmTask effect(client user = null, mob_living target = null)
    {
        await base.effect(user, target);
        await immerse_player(target as mob_living_carbon);
        Dm.output_to(target, sound("sound/misc/roleplay.ogg")); // SEND_SOUND (DIRECT_OUTPUT, rules 12)
        to_chat(target, span_boldnotice(I18n.T(Tx.please_roleplay_appropriately_okay)));
    }
}
