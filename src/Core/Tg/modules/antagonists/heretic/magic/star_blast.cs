// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/star_blast.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// Star Blast: fires a slow unstoppable disk that spreads the star mark; casting again teleports the caster to the disk and pulls the
// nearby heathens in with cosmic fields.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/star_blast.dm:2
public partial class datum_action_cooldown_spell_pointed_projectile_star_blast : datum_action_cooldown_spell_pointed_projectile
{
    // tg: code/modules/antagonists/heretic/magic/star_blast.dm:27
    public override async DmTask ready_projectile(obj_projectile to_fire = null, atom target = null, mob user = null, object iteration = null)
    {
        await base.ready_projectile(to_fire, target, user, iteration);
        projectile_weakref = WEAKREF(to_fire) as datum_weakref;
        await to_fire.AddElement(cosmic_trail_based_on_passive(user as mob_living), typeof(obj_effect_forcefield_cosmic_field_fast));
    }

    // tg: code/modules/antagonists/heretic/magic/star_blast.dm:32
    public override void apply_button_overlay(atom_movable_screen_movable_action_button current_button = null, float? force = null)
    {
        var active_ball = projectile_weakref?.resolve() as obj_projectile_magic_star_ball;
        if (active_ball == null)
        {
            base.apply_button_overlay(current_button, force);
            return;
        }

        // Means we have a ball active so we'll put a border indicating you can re-cast it
        current_button.cut_overlay(current_button.button_overlay);
        current_button.button_overlay = mutable_appearance(icon: overlay_icon, icon_state: "bg_spell_border_active_green") as mutable_appearance;
        current_button.add_overlay(current_button.button_overlay);
    }

    // tg: code/modules/antagonists/heretic/magic/star_blast.dm:42
    public override async DmTask<object> set_click_ability(mob on_who = null)
    {
        var active_ball = projectile_weakref?.resolve() as obj_projectile_magic_star_ball;
        if (active_ball == null)
        {
            await build_all_button_icons(UPDATE_OVERLAYS);
            return await base.set_click_ability(on_who);
        }

        await pull_victims();
        await do_teleport(owner, active_ball);
        await pull_victims(); // Yes, this is intentional, we want to pull mobs from the place we were, and the place we've teleported to
        QDEL_NULL(ref active_ball);
        await build_all_button_icons(UPDATE_OVERLAYS);
        // Cooldown of the ability itself is only 1 second after shooting, it's 25 seconds after we teleport to our ball
        StartCooldown(25 * SECONDS);
        return null;
    }

    // tg: code/modules/antagonists/heretic/magic/star_blast.dm:58
    public virtual async DmTask pull_victims()
    {
        Dm.@new<obj_effect_temp_visual_circle_wave_star_blast>(get_turf(owner));
        foreach (turf spawn_turf in Dm.each<turf>(range(1, get_turf(owner))))
        {
            if (Dm.truthy(spawn_turf.density))
                continue;
            create_cosmic_field(spawn_turf, owner as mob_living, typeof(obj_effect_forcefield_cosmic_field_star_blast));
        }
        foreach (mob_living nearby_mob in Dm.each<mob_living>(view(2, owner)))
        {
            if (nearby_mob == owner || nearby_mob == summoner?.resolve())
                continue;
            // Don't grab people who are tucked away or something
            if (nearby_mob.loc is not turf)
                continue;
            if (IS_HERETIC_OR_MONSTER(nearby_mob))
                continue;
            if (Dm.truthy(nearby_mob.can_block_magic(antimagic_flags)))
                continue;
            for (int i = 1; i <= 3; i++)
                await nearby_mob.forceMove(get_step_towards(nearby_mob, owner));
            await nearby_mob.apply_status_effect(typeof(datum_status_effect_star_mark));
        }
    }

    // tg: code/modules/antagonists/heretic/magic/star_blast.dm:76
    public override async DmTask after_cast(atom cast_on = null)
    {
        await base.after_cast(cast_on);
        await unset_click_ability(owner); // Unselect because we will re-select it to teleport
    }
}

// tg: code/modules/antagonists/heretic/magic/star_blast.dm:81
public partial class obj_projectile_magic_star_ball : obj_projectile_magic
{
    // tg: code/modules/antagonists/heretic/magic/star_blast.dm:94
    public override async DmTask<object> on_hit(atom target = null, float? blocked = null, object pierce_hit = null)
    {
        object dot = await base.on_hit(target, blocked, pierce_hit);
        var cast_on = firer as mob_living;
        foreach (mob_living nearby_mob in Dm.each<mob_living>(range_through_floors(star_mark_range, target)))
        {
            if (cast_on == nearby_mob || cast_on?.buckled == nearby_mob)
                continue;
            await nearby_mob.apply_status_effect(typeof(datum_status_effect_star_mark), cast_on);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/star_blast.dm:101
    public override object Destroy(float? force = null)
    {
        playsound(get_turf(this), Dm.resource("sound/effects/magic/cosmic_energy.ogg"), 50, FALSE);
        return base.Destroy(force);
    }
}
