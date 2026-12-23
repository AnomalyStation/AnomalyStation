// Translated from tgstation (snapshot 1d99bd7f): code/modules/projectiles/guns/ballistic/pistol.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_projectiles_guns_ballistic_pistol;

namespace Anomaly.Core.Tg;

// M7x slice C: the Makarov pistol's contraband (a clown pin in one in ten, unremovable) and suppressed kinds and the contraband Desert
// Eagle; syndicate G4c: the M1911's lore and the CH1M911; syndicate N1: the Ansem's lore (the operatives' sidearm); gaps GU1 (D333): the
// Regal Condor's lore, the stickman's flat gun that slips away, the doohickey (the Liberator: its barrel screwed on and off, the double
// damage up close and at gunpoint, the self-destruction with its shrapnel); the Ansem/SC of the traitor kit, whose right click fires its
// underbarrel SC/FISHER and whose blows and throws disrupt lights as the standalone one's do. The var blocks are generated (D111); the
// automatic base (automatic.dm:1) has no procs.

// tg: code/modules/projectiles/guns/ballistic/pistol.dm:36
public partial class obj_item_gun_ballistic_automatic_pistol_contraband : obj_item_gun_ballistic_automatic_pistol
{
    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:38
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        if (prob(10))
        {
            pin = pick(
                typeof(obj_item_firing_pin_clown),
                typeof(obj_item_firing_pin_clown_ultra),
                typeof(obj_item_firing_pin_clown_ultra_selfdestruct));
        }
        object dot = base.Initialize(mapload, __extra);
        (pin as obj_item_firing_pin).pin_removable = FALSE;
        return dot;
    }
}

// tg: code/modules/projectiles/guns/ballistic/pistol.dm:50
public partial class obj_item_gun_ballistic_automatic_pistol_suppressed : obj_item_gun_ballistic_automatic_pistol
{
    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:50
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        obj_item_suppressor S = Dm.@new<obj_item_suppressor>(this);
        install_suppressor(S);
        return dot;
    }
}

// tg: code/modules/projectiles/guns/ballistic/pistol.dm:55
public partial class obj_item_gun_ballistic_automatic_pistol_clandestine : obj_item_gun_ballistic_automatic_pistol
{
    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:63
    public override async DmTask add_deep_lore()
    {
        await AddElement(typeof(datum_element_examine_lore),
            Dm.named("lore", I18n.T(Tx.manufactured_by_scarborough_arms_the_ans)));
    }
}

// tg: code/modules/projectiles/guns/ballistic/pistol.dm:74
public partial class obj_item_gun_ballistic_automatic_pistol_clandestine_fisher : obj_item_gun_ballistic_automatic_pistol_clandestine
{
    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:85
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        underbarrel = Dm.@new<obj_item_gun_energy_recharge_fisher>(this);
        return dot;
    }

    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:89
    public override async DmTask add_deep_lore()
    {
        await AddElement(typeof(datum_element_examine_lore),
            Dm.named("lore", I18n.T(Tx.the_ansem_sc_is_a_scarborough_arms)));
    }

    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:104
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref underbarrel);
        return base.Destroy(force);
    }

    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:108
    public override async DmTask<object> try_fire_gun(atom target = null, mob_living user = null, object @params = null)
    {
        if (Dm.truthy(LAZYACCESS(params2list(@params), RIGHT_CLICK)))
        {
            await underbarrel.try_fire_gun(target, user, @params);
            return null;
        }
        return await base.try_fire_gun(target, user, @params);
    }

    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:114
    public override async DmTask afterattack(atom target = null, mob user = null, DmList modifiers = null, DmList attack_modifiers = null)
    {
        if (QDELETED(target))
            return;
        obj_projectile_energy_fisher_melee simulated_hit = Dm.@new<obj_projectile_energy_fisher_melee>();
        simulated_hit.firer = user;
        await simulated_hit.on_hit(target);
    }

    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:121
    public override object throw_impact(atom hit_atom = null, datum_thrownthing throwingdatum = null, params object[] __extra)
    {
        object dot = base.throw_impact(hit_atom, throwingdatum, __extra);
        if (Dm.truthy(dot))
            return dot;
        obj_projectile_energy_fisher_melee simulated_hit = Dm.@new<obj_projectile_energy_fisher_melee>();
        simulated_hit.firer = throwingdatum?.get_thrower() as atom_movable;
        Waiting.NoSleep(simulated_hit.on_hit(hit_atom));
        return dot;
    }
}

// tg: code/modules/projectiles/guns/ballistic/pistol.dm:183
public partial class obj_item_gun_ballistic_automatic_pistol_deagle_contraband : obj_item_gun_ballistic_automatic_pistol_deagle
{
    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:185
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        if (prob(10))
        {
            pin = pick(
                typeof(obj_item_firing_pin_clown),
                typeof(obj_item_firing_pin_clown_ultra),
                typeof(obj_item_firing_pin_clown_ultra_selfdestruct));
        }
        object dot = base.Initialize(mapload, __extra);
        (pin as obj_item_firing_pin).pin_removable = FALSE;
        return dot;
    }
}

// Syndicate G4c (D316): the M1911's lore and the monkey gun case's CH1M911, which has none.
// tg: code/modules/projectiles/guns/ballistic/pistol.dm:129
public partial class obj_item_gun_ballistic_automatic_pistol_m1911 : obj_item_gun_ballistic_automatic_pistol
{
    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:141
    public override async DmTask add_deep_lore()
    {
        await AddElement(typeof(datum_element_examine_lore),
            Dm.named("lore", I18n.T(Tx.the_colt_m1911_created_by_john_moses)));
    }
}

/**
 * Weak 1911 for syndicate chimps. It comes in a 4 TC kit.
 * 15 damage every.. second? 7 shots to kill. Not fast.
 */
// tg: code/modules/projectiles/guns/ballistic/pistol.dm:157
public partial class obj_item_gun_ballistic_automatic_pistol_m1911_chimpgun : obj_item_gun_ballistic_automatic_pistol_m1911
{
    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:164
    public override async DmTask add_deep_lore()
    {
        return;
    }
}

// tg: code/modules/projectiles/guns/ballistic/pistol.dm:206  (gaps GU1)
public partial class obj_item_gun_ballistic_automatic_pistol_deagle_regal : obj_item_gun_ballistic_automatic_pistol_deagle
{
    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:224
    public override async DmTask add_deep_lore()
    {
        await AddElement(typeof(datum_element_examine_lore),
            Dm.named("lore", I18n.T(Tx.one_of_the_culling_arms_of_the)));
    }
}

// tg: code/modules/projectiles/guns/ballistic/pistol.dm:250  (gaps GU1)
public partial class obj_item_gun_ballistic_automatic_pistol_stickman : obj_item_gun_ballistic_automatic_pistol
{
    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:257
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        to_chat(user, span_notice(I18n.T(Tx.as_you_try_to_manipulate_it_slips, this)));
        if (prob(50))
        {
            to_chat(user, span_notice(I18n.T(Tx.and_vanishes_from_your_vision_where_the)));
            qdel(this);
            await user.update_icons();
        }
        else
        {
            to_chat(user, span_notice(I18n.T(Tx.and_falls_into_view_whew_that_was)));
            await user.dropItemToGround(this);
        }
    }
}

// tg: code/modules/projectiles/guns/ballistic/pistol.dm:271  (gaps GU1)
public partial class obj_item_gun_ballistic_automatic_pistol_doohickey : obj_item_gun_ballistic_automatic_pistol
{
    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:268  #define DOORHICKEY_GUN_MIN_DAMAGE 70 (file-local)
    private const float DOORHICKEY_GUN_MIN_DAMAGE = 70;
    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:269  #define DOORHICKEY_GUN_MAX_DAMAGE 140 (file-local)
    private const float DOORHICKEY_GUN_MAX_DAMAGE = 140;

    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:288
    public override async DmTask unload_ammo(mob_living user = null, float? forced = null)
    {
        forced ??= FALSE;
        if (Dm.truthy(forced))
        {
            await base.unload_ammo(user, forced);
            return;
        }

        balloon_alert(user, I18n.T(Tx.unscrewing_the_barrel));
        playsound(user, Dm.resource("sound/items/tools/screwdriver_operating.ogg"), 75, FALSE, MEDIUM_RANGE_SOUND_EXTRARANGE);
        if (!Dm.truthy(await do_after(user, 2 * SECONDS, this)))
        {
            balloon_alert(user, I18n.T(Tx.interrupted));
            return;
        }
        await base.unload_ammo(user, forced);
    }

    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:299
    public override async DmTask<object> load_gun(obj_item ammo = null, mob_living user = null)
    {
        object dot = await base.load_gun(ammo, user);
        if (!Dm.truthy(dot))
            return dot;

        balloon_alert(user, I18n.T(Tx.screwing_the_barrel_on));
        playsound(user, Dm.resource("sound/items/tools/screwdriver_operating.ogg"), 75, FALSE, MEDIUM_RANGE_SOUND_EXTRARANGE);
        if (Dm.truthy(await do_after(user, 2 * SECONDS, this)))
            return TRUE;

        balloon_alert(user, I18n.T(Tx.interrupted));
        await unload_ammo(user, forced: TRUE);
        return FALSE;
    }

    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:313
    public override async DmTask<object> process_fire(atom target = null, mob_living user = null, float? message = null, object @params = null, string zone_override = null, float? bonus_spread = null)
    {
        float dmg_multiplier = 1;

        if (get_dist(target, user) <= 1)
            dmg_multiplier *= 2;

        if (isliving(target))
        {
            mob_living victim = (mob_living)target;
            datum_status_effect_grouped_heldup gunpoint = victim.has_status_effect(typeof(datum_status_effect_grouped_heldup)) as datum_status_effect_grouped_heldup;
            if (gunpoint != null)
            {
                foreach (datum_weakref pointer_ref in Dm.each_cast<datum_weakref>(gunpoint.sources))
                {
                    if (Dm.eq(pointer_ref.resolve(), user))
                    {
                        dmg_multiplier *= 1.5f; // Caps at 60 damage
                        break;
                    }
                }
            }
        }

        projectile_damage_multiplier *= dmg_multiplier;
        object dot = await base.process_fire(target, user, message, @params, zone_override, bonus_spread);
        projectile_damage_multiplier /= dmg_multiplier;
        return dot;
    }

    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:332
    public override async DmTask<object> shoot_live_shot(mob_living user = null, float? pointblank = null, atom pbtarget = null, float? message = null)
    {
        pointblank ??= FALSE;
        message ??= TRUE;
        object dot = await base.shoot_live_shot(user, pointblank, pbtarget, message);
        if (!Dm.truthy(dot))
            return dot;

        float damage_to_take = rand(DOORHICKEY_GUN_MIN_DAMAGE, DOORHICKEY_GUN_MAX_DAMAGE);
        if (Dm.num(atom_integrity) > damage_to_take)
        {
            await take_damage(damage_to_take);
            return dot;
        }

        playsound(loc, SFX_SHATTER, 75, TRUE);
        if (loc != user)
        {
            await take_damage(damage_to_take);
            return dot;
        }

        float shrapnel_bomb = FALSE;
        obj_item_bodypart_arm poor_sod = user.get_active_hand() as obj_item_bodypart_arm;
        if (prob(damage_to_take - Dm.num(atom_integrity)) && poor_sod != null)
            shrapnel_bomb = TRUE;

        user.visible_message(span_danger(I18n.T(Tx.explodes_into_small_pieces, this, Dm.truthy(shrapnel_bomb) ? I18n.T(Tx.chunk_of_it_embedding_in_s, user, user.parse_zone_with_bodypart(poor_sod.body_zone)) : "")),
            span_userdanger(I18n.T(Tx.explodes_into_small_pieces, this, Dm.truthy(shrapnel_bomb) ? I18n.T(Tx.chunk_of_it_embedding_in_your, poor_sod) : "")),
            span_hear(I18n.T(Tx.you_can_hear_sound_of_plastic_shattering)));

        if (poor_sod != null)
            await poor_sod.receive_damage((damage_to_take - Dm.num(atom_integrity)) * 0.5f, wound_bonus: -10, exposed_wound_bonus: 20, sharpness: SHARP_EDGED, damage_source: this);
        else
            await user.take_bodypart_damage((damage_to_take - Dm.num(atom_integrity)) * 0.5f, wound_bonus: -10, exposed_wound_bonus: 20, sharpness: SHARP_EDGED);

        if (Dm.truthy(shrapnel_bomb))
        {
            obj_item_shrapnel_plastic shrapnel = Dm.@new<obj_item_shrapnel_plastic>(user.loc);
            if (!Dm.truthy(await shrapnel.force_embed(user as mob_living_carbon, poor_sod)))
                qdel(shrapnel);
            else if (!HAS_TRAIT(user, TRAIT_ANALGESIA))
                await user.emote("scream");
        }

        Dm.@new<obj_effect_decal_cleanable_plastic>(get_turf(this));
        await take_damage(damage_to_take);
        return dot;
    }

    // tg: code/modules/projectiles/guns/ballistic/pistol.dm:371
    public override async DmTask add_deep_lore()
    {
        await AddElement(typeof(datum_element_examine_lore),
            Dm.named("lore", I18n.T(Tx.the_liberator_pattern_according_to_digit)));
    }
}
