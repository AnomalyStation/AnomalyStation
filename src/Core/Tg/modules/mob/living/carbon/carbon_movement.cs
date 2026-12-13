// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/carbon/carbon_movement.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL: slip and the movement-type handlers translated; the carbon's Move (hunger), set_usable_legs and
// set_usable_hands come with their mechanics.

// tg: code/modules/mob/living/carbon/carbon_movement.dm:1
public partial class mob_living_carbon : mob_living
{
    // tg: code/modules/mob/living/carbon/carbon_movement.dm:1
    public override async DmTask<object> slip(object knockdown_amount = null, atom slipped_on = null, object lube_flags = null, object paralyze = null, object daze = null, float? force_drop = null)
    {
        force_drop ??= FALSE;
        if (!Dm.truthy(await loc.handle_slip(this, knockdown_amount, slipped_on, lube_flags, paralyze, daze, force_drop)))
            return FALSE;
        if (!Dm.truthy(Dm.bitand(lube_flags, SLIDE_ICE)))
            log_combat(this, (slipped_on as atom) ?? get_turf(this) as atom, "slipped on the", null, (Dm.truthy(Dm.bitand(lube_flags, SLIDE)) ? "(SLIDING)" : null));

        return await base.slip(knockdown_amount, slipped_on, lube_flags, paralyze, daze, force_drop);
    }

    // Floating or flying lifts the legless floor lock and slowdown (a legless Cerulean stands and swims in zero-g).
    // tg: code/modules/mob/living/carbon/carbon_movement.dm:47
    [SignalHandler]
    public override void on_movement_type_flag_enabled(datum source = null, object flag = null, object old_movement_type = null)
    {
        base.on_movement_type_flag_enabled(source, flag, old_movement_type);
        if (Dm.truthy(Dm.bitand(movement_type, Dm.bitor(FLYING, FLOATING))) && !Dm.truthy(Dm.bitand(old_movement_type, Dm.bitor(FLYING, FLOATING))))
        {
            remove_movespeed_modifier(typeof(datum_movespeed_modifier_limbless));
            remove_traits(Dm.list(TRAIT_FLOORED, TRAIT_IMMOBILIZED), LACKING_LOCOMOTION_APPENDAGES_TRAIT);
        }
    }

    // tg: code/modules/mob/living/carbon/carbon_movement.dm:53
    [SignalHandler]
    public override void on_movement_type_flag_disabled(datum source = null, object flag = null, object old_movement_type = null)
    {
        base.on_movement_type_flag_disabled(source, flag, old_movement_type);
        if (Dm.truthy(Dm.bitand(old_movement_type, Dm.bitor(FLYING, FLOATING))) && !Dm.truthy(Dm.bitand(movement_type, Dm.bitor(FLYING, FLOATING))))
        {
            float limbless_slowdown = 0;
            if (usable_legs < default_num_legs)
            {
                limbless_slowdown += (default_num_legs - usable_legs) * 3;
                if (!Dm.truthy(usable_legs))
                {
                    ADD_TRAIT(this, TRAIT_FLOORED, LACKING_LOCOMOTION_APPENDAGES_TRAIT);
                    if (usable_hands < default_num_hands)
                    {
                        limbless_slowdown += (default_num_hands - usable_hands) * 3;
                        if (!Dm.truthy(usable_hands))
                            ADD_TRAIT(this, TRAIT_IMMOBILIZED, LACKING_LOCOMOTION_APPENDAGES_TRAIT);
                    }
                }
            }
            if (limbless_slowdown != 0)
                Waiting.NoSleep(add_or_update_variable_movespeed_modifier(typeof(datum_movespeed_modifier_limbless), multiplicative_slowdown: limbless_slowdown));
            else
                remove_movespeed_modifier(typeof(datum_movespeed_modifier_limbless));
        }
    }
}
