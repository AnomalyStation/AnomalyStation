// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/pets/pet_cult/pet_cult_ai.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file (the pet_cult_abilities.dm spell and the draw rune command are var-only and generated). The var blocks are generated.

// tg: code/modules/mob/living/basic/pets/pet_cult/pet_cult_ai.dm:1
public partial class datum_ai_controller_basic_controller_pet_cult : datum_ai_controller_basic_controller
{
    ///if target gets pulled away, unset him
    // tg: code/modules/mob/living/basic/pets/pet_cult/pet_cult_ai.dm:12
    public virtual void delete_pull_target(datum source = null, atom_movable was_pulling = null)
    {
        UnregisterSignal(this, COMSIG_ATOM_NO_LONGER_PULLING);

        if (was_pulling == blackboard[BB_DEAD_CULTIST])
            clear_blackboard_key(BB_DEAD_CULTIST);
    }
}

///targeting strat to attack non cultists
// tg: code/modules/mob/living/basic/pets/pet_cult/pet_cult_ai.dm:21
public partial class datum_targeting_strategy_basic_cultist : datum_targeting_strategy_basic
{
    // tg: code/modules/mob/living/basic/pets/pet_cult/pet_cult_ai.dm:24
    public override object faction_check(datum_ai_controller controller = null, mob_living living_mob = null, mob_living the_target = null)
    {
        return IS_CULTIST_OR_CULTIST_MOB(the_target);
    }
}

///command ability to draw runes
// tg: code/modules/mob/living/basic/pets/pet_cult/pet_cult_ai.dm:28
public partial class datum_pet_command_untargeted_ability_draw_rune : datum_pet_command_untargeted_ability
{
    // tg: code/modules/mob/living/basic/pets/pet_cult/pet_cult_ai.dm:36
    public override object retrieve_command_text(atom living_pet = null, atom target = null)
    {
        return Dm.text("signals [] to draw a rune!", living_pet);
    }
}
