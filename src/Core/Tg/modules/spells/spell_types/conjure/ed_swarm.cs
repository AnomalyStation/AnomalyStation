// Translated from tgstation (snapshot 1d99bd7f): code/modules/spells/spell_types/conjure/ed_swarm.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_spells_spell_types_conjure_ed_swarm;

namespace Anomaly.Core.Tg;

// tg: code/modules/spells/spell_types/conjure/ed_swarm.dm:3
public partial class datum_action_cooldown_spell_conjure_summon_ed_swarm : datum_action_cooldown_spell_conjure
{
    // tg: code/modules/spells/spell_types/conjure/ed_swarm.dm:10
    public override async DmTask post_summon(atom summoned_object = null, atom cast_on = null)
    {
        await DmTask.CompletedTask;
        if (summoned_object is not mob_living_basic_bot_secbot_ed209 summoned_bot)
            return;

        summoned_bot.name = I18n.T(Tx.wizards_justicebot);

        summoned_bot.security_mode_flags = Dm.bitnot(SECBOT_DECLARE_ARRESTS);
        summoned_bot.bot_mode_flags = (int)summoned_bot.bot_mode_flags & ~BOT_MODE_REMOTE_ENABLED;
        summoned_bot.bot_mode_flags = (int)summoned_bot.bot_mode_flags | BOT_COVER_EMAGGED;

        summoned_bot.projectile_type = typeof(obj_projectile_beam_laser);
        summoned_bot.projectile_sound = Dm.resource("sound/items/weapons/laser.ogg");
    }
}
