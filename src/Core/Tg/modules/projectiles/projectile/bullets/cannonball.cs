// Translated from tgstation (snapshot 1d99bd7f): code/modules/projectiles/projectile/bullets/cannonball.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_projectiles_projectile_bullets_cannonball;

namespace Anomaly.Core.Tg;

// The whole file: the cannonballs (also the Bulldog's meteor slugs) and the ballista's spear, dragon-slaying spear and prod. The var
// blocks are generated (D111).

// tg: code/modules/projectiles/projectile/bullets/cannonball.dm:1
public partial class obj_projectile_bullet_cannonball : obj_projectile_bullet
{
    // tg: code/modules/projectiles/projectile/bullets/cannonball.dm:25
    public override async DmTask<object> on_hit(atom target = null, float? blocked = null, object pierce_hit = null)
    {
        blocked ??= 0;
        damage -= damage_decrease_on_hit;
        if (Dm.truthy(object_damage_decreases))
            object_damage -= Dm.min(Dm.num(damage), object_damage_decrease_on_hit);
        if (damage < stop_piercing_threshold)
            projectile_piercing = NONE; //so it finishes its rampage
        if (blocked == 100)
            return await base.on_hit(target, blocked, pierce_hit);
        if (isobj(target))
        {
            var hit_object = target as obj;
            await hit_object.take_damage(object_damage, BRUTE, BULLET, FALSE);
        }
        else if (isclosedturf(target))
        {
            damage -= Dm.max(Dm.num(damage) - 30, 10); //lose extra momentum from busting through a wall
            if (!isindestructiblewall(target))
            {
                var hit_turf = target as turf_closed;
                await hit_turf.ScrapeAway();
            }
        }
        return await base.on_hit(target, blocked, pierce_hit);
    }
}

// tg: code/modules/projectiles/projectile/bullets/cannonball.dm:43
public partial class obj_projectile_bullet_cannonball_explosive : obj_projectile_bullet_cannonball
{
    // tg: code/modules/projectiles/projectile/bullets/cannonball.dm:49
    public override async DmTask<object> on_hit(atom target = null, float? blocked = null, object pierce_hit = null)
    {
        await explosion(target, devastation_range: 2, heavy_impact_range: 3, light_impact_range: 4, explosion_cause: this);
        return await base.on_hit(target, blocked, pierce_hit);
    }
}

// tg: code/modules/projectiles/projectile/bullets/cannonball.dm:53
public partial class obj_projectile_bullet_cannonball_emp : obj_projectile_bullet_cannonball
{
    // tg: code/modules/projectiles/projectile/bullets/cannonball.dm:59
    public override async DmTask<object> on_hit(atom target = null, float? blocked = null, object pierce_hit = null)
    {
        await empulse(this, 4, 10, emp_source: this);
        return await base.on_hit(target, blocked, pierce_hit);
    }
}

// tg: code/modules/projectiles/projectile/bullets/cannonball.dm:63
public partial class obj_projectile_bullet_cannonball_biggest_one : obj_projectile_bullet_cannonball
{
    // tg: code/modules/projectiles/projectile/bullets/cannonball.dm:68
    public override async DmTask<object> on_hit(atom target = null, float? blocked = null, object pierce_hit = null)
    {
        if (Dm.eq(projectile_piercing, NONE))
            await explosion(target, devastation_range: GLOB.MAX_EX_DEVESTATION_RANGE, heavy_impact_range: GLOB.MAX_EX_HEAVY_RANGE, light_impact_range: GLOB.MAX_EX_LIGHT_RANGE, flash_range: GLOB.MAX_EX_FLASH_RANGE, explosion_cause: this);
        return await base.on_hit(target, blocked, pierce_hit);
    }
}

/// Mounted ballista projectile, not exactly a cannonball but it's close enough
// tg: code/modules/projectiles/projectile/bullets/cannonball.dm:93
public partial class obj_projectile_bullet_ballista_spear : obj_projectile_bullet
{
    /// Set statistics based on provided spear
    // tg: code/modules/projectiles/projectile/bullets/cannonball.dm:108
    public virtual async DmTask attach_spear(obj_item spear = null)
    {
        damage = Dm.num(spear.throwforce) * 2.5f;
        armour_penetration = Dm.num(spear.armour_penetration) * 2;
        wound_bonus += Dm.num(spear.wound_bonus); // Most spears have a negative wound bonus so this actually goes down
        await AddComponent(typeof(datum_component_projectile_instance_drop), spear);
    }
}

/// An even bigger ballista projectile designed for taking down monsters
// tg: code/modules/projectiles/projectile/bullets/cannonball.dm:115
public partial class obj_projectile_bullet_ballista_spear_dragonator : obj_projectile_bullet_ballista_spear
{
    // tg: code/modules/projectiles/projectile/bullets/cannonball.dm:124
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_bane), Dm.named("affected_biotypes", MOB_MINING), Dm.named("damage_multiplier", 3)));
        return dot;
    }

    // tg: code/modules/projectiles/projectile/bullets/cannonball.dm:128
    public override async DmTask attach_spear(obj_item spear = null)
    {
        await AddComponent(typeof(datum_component_projectile_instance_drop), spear);
    }
}

/// A "spear" that's not sharp but has a different surprise on the end
// tg: code/modules/projectiles/projectile/bullets/cannonball.dm:132
public partial class obj_projectile_bullet_ballista_spear_prod : obj_projectile_bullet_ballista_spear
{
    // tg: code/modules/projectiles/projectile/bullets/cannonball.dm:144
    public override async DmTask attach_spear(obj_item spear = null)
    {
        await AddComponent(typeof(datum_component_projectile_instance_drop), spear);
        if (spear is not obj_item_melee_baton_security_cattleprod prod)
            return; // IDK how you did this but you're going to have a boring projectile
        name = I18n.Kept(Tx.ballistic, Dm.initial(spear, (obj_item p) => p.name));
        held_prod = prod;
        RegisterSignals(held_prod, Dm.list(COMSIG_QDELETING, COMSIG_MOVABLE_MOVED), nameof(on_prod_left));
    }

    // tg: code/modules/projectiles/projectile/bullets/cannonball.dm:153
    public override async DmTask<object> on_hit(atom target = null, float? blocked = null, object pierce_hit = null)
    {
        blocked ??= 0;
        object dot = await base.on_hit(target, blocked, pierce_hit);
        if (Dm.truthy(held_prod?.active) && blocked != 100)
        {
            var prodder = firer as mob_living;
            await held_prod.finalize_baton_attack(target as mob_living, prodder);
        }
        return dot;
    }

    /// If our teleprod teleports out of the bullet then it's not going to prod anyone is it?
    // tg: code/modules/projectiles/projectile/bullets/cannonball.dm:160
    public virtual void on_prod_left(params object[] __extra)
    {
        // QDEL_IN(src, 1), inline (rules 11.1 (f))
        _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), 1 > GC_FILTER_QUEUE ? (object)WEAKREF(this) : this), 1, file: "code/modules/projectiles/projectile/bullets/cannonball.dm", line: 162); // Not instantly because if it dropped on the floor because we hit someone we want to finish doing that first
    }
}
