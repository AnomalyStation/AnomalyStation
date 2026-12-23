// Translated from tgstation (snapshot 1d99bd7f): code/modules/projectiles/guns/magic/wands/wand_prank.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_projectiles_guns_magic_wands_wand_prank_self;

namespace Anomaly.Core.Tg;

// tg: code/modules/projectiles/guns/magic/wands/wand_prank.dm:4
public partial class obj_item_gun_magic_wand_prank : obj_item_gun_magic_wand
{
    // tg: code/modules/projectiles/guns/magic/wands/wand_prank.dm:14
    public override async DmTask zap_self(mob_living user = null, float? suicide = null)
    {
        await base.zap_self(user, suicide);
        await Dm.@new<obj_item_food_pie_cream_magical>(this).stun_and_blur(user);
        charges--;
    }

    // tg: code/modules/projectiles/guns/magic/wands/wand_prank.dm:20
    public override async DmTask<object> do_suicide(mob_living user = null)
    {
        charges--;
        playsound(user, fire_sound, 50, TRUE);
        user.visible_message(I18n.T(Tx.covers_with_magical_lube, user, user.p_themselves()));
        var lube = Dm.@new<datum_reagents>(40);
        await lube.add_reagent(typeof(datum_reagent_lube), 40);
        lube.my_atom = get_turf(user);
        await lube.create_foam(typeof(datum_effect_system_fluid_spread_foam), 40);
        await user.slip(5 * SECONDS);
        await user.apply_status_effect(typeof(datum_status_effect_slippery_death));
        return MANUAL_SUICIDE;
    }
}

/// Used by the wand suicide, keep slipping until you hit a wall and explode
// tg: code/modules/projectiles/guns/magic/wands/wand_prank.dm:60
public partial class datum_status_effect_slippery_death : datum_status_effect
{
    // tg: code/modules/projectiles/guns/magic/wands/wand_prank.dm:67
    [DmParams("new_owner", "set_duration")]
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        object dot = await base.on_creation(new_owner, __extra);
        direction = pick(GLOB.cardinals);
        await new_owner.setDir(direction);
        await new_owner.Stun(INFINITY, ignore_canstun: TRUE);
        ADD_TRAIT(new_owner, TRAIT_IMMOBILIZED, REF(this));
        RegisterSignals(new_owner, Dm.list(COMSIG_MOVABLE_Z_CHANGED, COMSIG_LIVING_DEATH, COMSIG_LIVING_MOB_BUMP, COMSIG_LIVING_MOB_BUMPED), nameof(die));
        return dot;
    }

    // tg: code/modules/projectiles/guns/magic/wands/wand_prank.dm:75
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        turf turf = get_step(owner, Dm.num(direction)) as turf;
        if (turf == null || Dm.truthy(await turf.is_blocked_turf()))
        {
            die();
            return null;
        }
        await owner.Move(turf);
        return null;
    }

    /// When we hit anything, die, or change z level we burst
    // tg: code/modules/projectiles/guns/magic/wands/wand_prank.dm:83
    [SignalHandler]
    public virtual void die()
    {
        // gibbing sends the death signal this proc also listens to: the effect goes first, so the body bursts once
        mob_living victim = owner;
        if (QDELETED(this) || victim == null)
            return;
        qdel(this);
        Waiting.Detach(victim.gib(DROP_ALL_REMAINS));
    }
}
