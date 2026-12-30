// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/hunter_rifle.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The whole file: the Lionhunter's Rifle with its scope, its rounds that take aim at a distant living target (the reticle the
// target's viewers see while the shooter aims) and fire a homing, wall-passing shot that carries a heretic shooter inside it to
// the victim and marks the victim as the mansus grasp would. The internal magazine, the stripper clip and the bullet target visual
// are data only; the var blocks are generated.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_items_hunter_rifle;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/items/hunter_rifle.dm:7
public partial class obj_item_gun_ballistic_rifle_lionhunter : obj_item_gun_ballistic_rifle
{
    // tg: code/modules/antagonists/heretic/items/hunter_rifle.dm:19
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_scope), Dm.named("range_modifier", 3.2f)));
        return dot;
    }
}

// tg: code/modules/antagonists/heretic/items/hunter_rifle.dm:29
public partial class obj_item_ammo_casing_strilka310_lionhunter : obj_item_ammo_casing_strilka310
{
    /// The max range we can zoom in on people from.
    // tg: code/modules/antagonists/heretic/items/hunter_rifle.dm:2  #define MAX_LIONHUNTER_RANGE 30
    public const int MAX_LIONHUNTER_RANGE = 30;

    // tg: code/modules/antagonists/heretic/items/hunter_rifle.dm:38
    public override async DmTask<object> fire_casing(atom target = null, mob_living user = null, object @params = null, object distro = null, object quiet = null, object zone_override = null, object spread = null, atom fired_from = null)
    {
        if (loaded_projectile == null)
            return null;
        if (!Dm.truthy(await check_fire(target, user, @params)))
            return null;

        return await base.fire_casing(target, user, @params, distro, quiet, zone_override, spread, fired_from);
    }

    /// Checks if we can successfully fire our projectile.
    // tg: code/modules/antagonists/heretic/items/hunter_rifle.dm:47
    public virtual async DmTask<object> check_fire(atom target = null, mob_living user = null, object @params = null)
    {
        // In case someone puts this in turrets or something wacky, just fire like normal
        if (!iscarbon(user) || loc is not obj_item_gun_ballistic_rifle_lionhunter)
            return TRUE;

        if (Dm.truthy(currently_aiming))
        {
            user.balloon_alert(user, I18n.T(Tx.already_aiming));
            return FALSE;
        }

        float distance = Dm.num(get_dist(user, target));
        if (distance > MAX_LIONHUNTER_RANGE) // DEVIATION(DV2028): on other levels too
            return ClientSeam.HasAim(params2list(@params) as DmList) ? TRUE : FALSE; // DEVIATION(DV2040): along a camera's aim a round flies on, unaimed at anybody

        float fire_time = min(distance * seconds_per_distance, 10 * SECONDS);

        if (distance <= min_distance || !isliving(target))
            return TRUE;

        user.balloon_alert(user, I18n.T(Tx.taking_aim));
        user.playsound_local(get_turf(user), Dm.resource("sound/items/weapons/gun/general/chunkyrack.ogg"), 100, TRUE);

        image reticle = image(
            icon: Dm.resource("icons/mob/actions/actions_items.dmi"),
            icon_state: "sniper_zoom",
            layer: ABOVE_MOB_LAYER,
            loc: target);
        reticle.alpha = 0;

        DmList viewers = Builtins.viewers(target);
        // The shooter might be out of view, but they should be included
        if (!Dm.@in(user, viewers))
            Dm.append(viewers, user);

        foreach (mob viewer in Dm.each<mob>(viewers))
        {
            if (viewer.client != null && !Dm.@in(reticle, viewer.client.images))
                Dm.append(viewer.client.images, reticle);
        }

        // Animate the fade in
        Dm.animate(reticle, Dm.named("time", fire_time * 0.5f), Dm.named("alpha", 255), Dm.named("transform", Dm.turn(reticle.transform, 180)));
        Dm.animate(reticle, Dm.named("time", fire_time * 0.5f), Dm.named("transform", Dm.turn(reticle.transform, 180)));

        currently_aiming = TRUE;
        object dot = await do_after(user, fire_time, target, IGNORE_TARGET_LOC_CHANGE, extra_checks: Dm.@new<datum_callback>(this, nameof(check_fire_callback), target, user));
        currently_aiming = FALSE;

        Dm.animate(reticle, Dm.named("time", 0.5f * SECONDS), Dm.named("alpha", 0));
        foreach (mob viewer in Dm.each<mob>(viewers))
        {
            if (viewer.client != null)
                Dm.remove(viewer.client.images, reticle);
        }

        if (!Dm.truthy(dot))
            user.balloon_alert(user, I18n.T(Tx.interrupted));

        return dot;
    }

    /// Callback for the do_after within the check_fire proc to see if something will prevent us from firing while aiming
    // tg: code/modules/antagonists/heretic/items/hunter_rifle.dm:101
    public virtual object check_fire_callback(atom target = null, mob_living user = null)
    {
        if (!isturf(target.loc))
            return FALSE;

        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/items/hunter_rifle.dm:107
    public override async DmTask ready_proj(atom target = null, mob_living user = null, object quiet = null, string zone_override = null, atom fired_from = null)
    {
        if (loaded_projectile == null)
            return;

        float distance = Dm.num(get_dist(user, target));
        // If we're close range, or the target's not a living, OR for some reason a non-carbon is firing the gun
        // The projectile is dry-fired, and gains no buffs
        // BUT, if we're at a decent range and the target's a living mob,
        // the projectile's been channel fired. It has full effects and homes in.
        if (distance > min_distance && distance <= MAX_LIONHUNTER_RANGE && isliving(target) && iscarbon(user))
        {
            loaded_projectile.stamina *= 2;
            loaded_projectile.knockdown = 0.5f * SECONDS;
            loaded_projectile.stutter = 6 * SECONDS;
            loaded_projectile.projectile_phasing = PASSTABLE | PASSGLASS | PASSGRILLE | PASSCLOSEDTURF | PASSMACHINE | PASSSTRUCTURE | PASSDOORS;

            loaded_projectile.homing = TRUE;
            loaded_projectile.homing_turn_speed = 150;
            loaded_projectile.set_homing_target(target);
        }

        await base.ready_proj(target, user, quiet, zone_override, fired_from);
    }
}

// tg: code/modules/antagonists/heretic/items/hunter_rifle.dm:127
public partial class obj_projectile_bullet_strilka310_lionhunter : obj_projectile_bullet_strilka310
{
    // tg: code/modules/antagonists/heretic/items/hunter_rifle.dm:138
    public override async DmTask fire(object fire_angle = null, atom direct_target = null)
    {
        await base.fire(fire_angle, direct_target);
        if (QDELETED(this) || !isliving(firer) || !isliving(original))
            return;
        mob_living living_firer = (mob_living)firer;
        if (IS_HERETIC(living_firer))
        {
            await living_firer.forceMove(this);
            stored_mob = living_firer;
        }
    }

    // tg: code/modules/antagonists/heretic/items/hunter_rifle.dm:148
    public override async DmTask<object> Exited(atom_movable gone = null, object direction = null)
    {
        if (gone == stored_mob)
            stored_mob = null;
        return await base.Exited(gone, direction);
    }

    // tg: code/modules/antagonists/heretic/items/hunter_rifle.dm:153
    public override async DmTask on_range()
    {
        if (stored_mob != null)
            await stored_mob.forceMove(loc);
        await base.on_range();
    }

    // tg: code/modules/antagonists/heretic/items/hunter_rifle.dm:157
    public override async DmTask<object> on_hit(atom target = null, float? blocked = null, object pierce_hit = null)
    {
        if (stored_mob != null)
            await stored_mob.forceMove(loc); //Pretty important to get our mob out of the bullet
        await base.on_hit(target, blocked, pierce_hit);
        if (!isliving(target))
            return BULLET_ACT_HIT;
        mob_living victim = (mob_living)target;
        mob firing_mob = firer as mob;
        if (IS_HERETIC_OR_MONSTER(victim) || !IS_HERETIC(firing_mob))
            return BULLET_ACT_HIT;

        if (Dm.truthy(firer._listen_lookup?[COMSIG_LIONHUNTER_ON_HIT]))
            firer._SendSignal(COMSIG_LIONHUNTER_ON_HIT, Dm.list(firer, victim));
        return BULLET_ACT_HIT;
    }

    // tg: code/modules/antagonists/heretic/items/hunter_rifle.dm:170
    public override object Destroy(float? force = null)
    {
        if (stored_mob != null)
        {
            stack_trace("Lionhunter bullet qdel'd with its firer still inside!", "code/modules/antagonists/heretic/items/hunter_rifle.dm", 172);
            Waiting.NoSleep(stored_mob.forceMove(loc));
        }
        return base.Destroy(force);
    }
}
