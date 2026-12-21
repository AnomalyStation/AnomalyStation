// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/heretic/star_gazer.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/mob/living/basic/heretic/star_gazer.dm:2
public partial class mob_living_basic_heretic_summon_star_gazer : mob_living_basic_heretic_summon
{
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:54
    [DmParams("mapload", "master")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        mob_living master = Dm.arg<mob_living>(__extra, 0);
        object dot = base.Initialize(mapload, __extra);
        foreach (Type spell_type in Dm.each<Type>(abilities_to_grant))
        {
            var spell = Dm.@new(spell_type, this) as datum_action;
            Waiting.NoSleep(spell.Grant(this));
        }
        datum_action_cooldown_spell_stargazer_laser laser = null; // locate() in actions
        foreach (datum_action possible_laser in Dm.each<datum_action>(actions))
        {
            if (possible_laser is datum_action_cooldown_spell_stargazer_laser found_laser)
            {
                laser = found_laser;
                break;
            }
        }
        if (master != null)
        {
            summoner = WEAKREF(master) as datum_weakref;
            if (laser != null)
                laser.our_master = WEAKREF(master) as datum_weakref;
        }
        // The see-through component (the mob goes translucent when the camera is behind it) is not ported
        Waiting.NoSleep(AddElement(typeof(datum_element_death_drops), string_list(Dm.list(typeof(obj_effect_temp_visual_cosmic_domain)))));
        Waiting.NoSleep(AddElement(typeof(datum_element_death_drops), typeof(obj_effect_temp_visual_cosmic_domain)));
        Waiting.NoSleep(AddElement(typeof(datum_element_death_explosion), 3, 6, 12));
        Waiting.NoSleep(AddElement(typeof(datum_element_footstep), FOOTSTEP_MOB_SHOE));
        Waiting.NoSleep(AddElement(typeof(datum_element_wall_smasher), ENVIRONMENT_SMASH_RWALLS));
        Waiting.NoSleep(AddElement(typeof(datum_element_simple_flying)));
        Waiting.NoSleep(AddElement(typeof(datum_element_effect_trail_cosmic_field_antiprojectile), typeof(obj_effect_forcefield_cosmic_field_fast)));
        Waiting.NoSleep(AddElement(typeof(datum_element_ai_target_damagesource)));
        Waiting.NoSleep(AddComponent(typeof(datum_component_regenerator), Dm.named("outline_colour", "#b97a5d")));
        ADD_TRAIT(this, TRAIT_SPACEWALK, INNATE_TRAIT);
        ADD_TRAIT(this, TRAIT_LAVA_IMMUNE, INNATE_TRAIT);
        ADD_TRAIT(this, TRAIT_ASHSTORM_IMMUNE, INNATE_TRAIT);
        ADD_TRAIT(this, TRAIT_MARTIAL_ARTS_IMMUNE, MEGAFAUNA_TRAIT);
        ADD_TRAIT(this, TRAIT_NO_FLOATING_ANIM, INNATE_TRAIT);
        ADD_TRAIT(this, TRAIT_MAGICALLY_GIFTED, INNATE_TRAIT);
        Waiting.NoSleep(set_light(4, l_color: "#dcaa5b"));
        Waiting.Detach(beg_for_ghost()); // INVOKE_ASYNC
        RegisterSignal(this, COMSIG_MOB_GHOSTIZED, nameof(beg_for_ghost_signal));
        return dot;
    }

    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:88
    public override object Destroy(float? force = null)
    {
        deltimer(begging_timer);
        return base.Destroy(force);
    }

    /// The ghosted signal calls the begging proc, which sleeps on the poll
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:85
    [SignalHandler]
    public virtual void beg_for_ghost_signal(datum source = null, params object[] __extra)
    {
        Waiting.Detach(beg_for_ghost());
    }

    /// Tries to find a ghost to take control of the mob. If no ghost accepts, ask again in a bit
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:93
    public virtual async DmTask beg_for_ghost()
    {
        if (Dm.truthy(timeleft(begging_timer)) && client == null)
            return;
        begging_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(beg_for_ghost)), 2 * MINUTES, Dm.bitor(TIMER_STOPPABLE, TIMER_UNIQUE), file: "code/modules/mob/living/basic/heretic/star_gazer.dm", line: 95); // Keep begging until someone accepts
        var chosen_ghost = await SSpolling.poll_ghost_candidates(
            I18n.T("Do you want to play as an ascended heretic's stargazer?"),
            check_jobban: ROLE_HERETIC,
            poll_time: 20 * SECONDS,
            ignore_category: POLL_IGNORE_HERETIC_MONSTER,
            alert_pic: mutable_appearance(icon: Dm.resource("icons/effects/eldritch.dmi"), icon_state: "cosmic_diamond"),
            jump_target: this,
            role_name_text: I18n.T("star gazer"),
            amount_to_pick: 1) as mob;
        if (chosen_ghost != null)
        {
            PossessByPlayer(chosen_ghost.key);
            deltimer(begging_timer);
        }
    }

    /// Connects these two mobs by a leash
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:106
    public virtual void leash_to(atom_movable leashed = null, atom_movable leashed_to = null)
    {
        Waiting.NoSleep(leashed.AddComponent(typeof(datum_component_leash),
            Dm.named("owner", leashed_to),
            Dm.named("distance", leash_range),
            Dm.named("force_teleport_out_effect", typeof(obj_effect_temp_visual_guardian_phase_out)),
            Dm.named("force_teleport_in_effect", typeof(obj_effect_temp_visual_guardian_phase))));
    }

    // Star gazer attacks everything around itself applies a spooky mark
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:116
    public override async DmTask<object> melee_attack(atom target = null, DmList modifiers = null, float? ignore_cooldown = null)
    {
        if (target == summoner?.resolve())
            return FALSE;
        object dot = await base.melee_attack(target, modifiers, ignore_cooldown);
        if (!Dm.truthy(dot) || target is not mob_living living_target)
            return dot;

        await living_target.apply_status_effect(typeof(datum_status_effect_star_mark));
        await living_target.apply_damage(damage: 5, damagetype: BURN);
        datum_targeting_strategy target_confirmer = GET_TARGETING_STRATEGY((ai_controller as datum_ai_controller)?.blackboard[BB_TARGETING_STRATEGY]);
        foreach (mob_living nearby_mob in Dm.each<mob_living>(range(1, this)))
        {
            if (target == nearby_mob || target_confirmer == null || !Dm.truthy(await target_confirmer.is_valid_target(this, nearby_mob)))
                continue;
            await nearby_mob.apply_status_effect(typeof(datum_status_effect_star_mark));
            await nearby_mob.apply_damage(damage: 10);
            to_chat(nearby_mob, span_userdanger(I18n.T("[] [] you!", name, attack_verb_continuous)));
            await do_attack_animation(nearby_mob, ATTACK_EFFECT_SLASH);
            log_combat(this, nearby_mob, "slashed");
        }
        return dot;
    }
}

// tg: code/modules/mob/living/basic/heretic/star_gazer.dm:143
public partial class datum_action_cooldown_recall_stargazer : datum_action_cooldown
{
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:153
    public override async DmTask<object> Activate(atom target = null)
    {
        var real_owner = (mob_living_basic_heretic_summon_star_gazer)owner;
        var master = real_owner.summoner?.resolve() as mob_living;
        if (master == null)
            return FALSE;
        await do_teleport(owner, master, no_effects: TRUE, channel: TELEPORT_CHANNEL_MAGIC, forced: TRUE);
        StartCooldown();
        return TRUE;
    }
}

// tg: code/modules/mob/living/basic/heretic/star_gazer.dm:162
public partial class datum_action_cooldown_spell_stargazer_laser : datum_action_cooldown_spell
{
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:230
    [DmParams("Target", "original")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        sound_loop = Dm.@new<datum_looping_sound_gazer_beam>();
    }

    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:196
    public override async DmTask<object> cast(atom target = null)
    {
        object dot = await base.cast(target);

        cooldown_time = Dm.initial(this, "cooldown_time") is float initial_cd ? initial_cd : 300;
        if (damage_timer != null)
            stop_beaming();

        turf check_turf = get_step(owner, owner.dir);
        var targets_left = Dm.list();
        Dm.append(targets_left, get_step(check_turf, turn(owner.dir, 90)));
        var targets_right = Dm.list();
        Dm.append(targets_right, get_step(check_turf, turn(owner.dir, -90)));
        targets ??= Dm.list();
        while (check_turf != null && Dm.length(targets) < 20)
        {
            Dm.append(targets, check_turf);
            check_turf = get_step(check_turf, owner.dir);
            Dm.append(targets_left, get_step(check_turf, turn(owner.dir, 90)));
            Dm.append(targets_right, get_step(check_turf, turn(owner.dir, -90)));
        }
        if (Dm.length(targets) == 0)
            return dot;

        RegisterSignals(owner, Dm.list(COMSIG_MOVABLE_MOVED, COMSIG_ATOM_DIR_CHANGE), nameof(stop_beaming));
        beam_fillings = Dm.list();
        cycle_tracker = 0;
        orb_visual = Dm.@new<obj_effect_abstract_gazer_orb>(get_step(owner, owner.dir));
        object beam_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(open_laser), owner, targets), 2.2f * SECONDS, TIMER_STOPPABLE, file: "code/modules/mob/living/basic/heretic/star_gazer.dm", line: 214);
        playsound(owner, Dm.resource("sound/mobs/non-humanoids/stargazer/beam_open.ogg"), 50, FALSE);
        if (!Dm.truthy(await do_after(owner, 3 * SECONDS, owner)))
        {
            cooldown_time = 1 * SECONDS;
            deltimer(beam_timer);
            QDEL_NULL(ref orb_visual);
            QDEL_NULL(ref beam_visual);
            QDEL_NULL(ref end_visual);
            foreach (atom to_delete in Dm.each<atom>(beam_fillings))
                qdel(to_delete);
            targets = null;
            return dot;
        }

        sound_loop.start(owner);
        QDEL_NULL(ref orb_visual);
        beam_visual.icon_state = "gazer_beam_active";
        beam_visual.update_appearance(UPDATE_ICON);
        end_visual.icon_state = "gazer_beam_end";
        end_visual.update_appearance(UPDATE_ICON);
        Dm.append(targets, targets_left);
        Dm.append(targets, targets_right);
        await process_beam();
        return dot;
    }

    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:226
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref sound_loop);
        return base.Destroy(force);
    }

    /// Spawns the beginning of the laser, uses `targets` to determine the rotation
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:236
    public virtual void open_laser(mob beam_owner = null, DmList beam_targets = null)
    {
        var last_turf = beam_targets[Dm.length(beam_targets)] as turf;
        beam_visual = Dm.@new<obj_effect_abstract_gazer_beam>(get_step(get_step(beam_owner, beam_owner.dir), beam_owner.dir), last_turf);
        end_visual = Dm.@new<obj_effect_abstract_gazer_beamend>(last_turf, beam_owner);
        foreach (turf to_fill in Dm.each<turf>(get_line(beam_targets[4] as atom, beam_targets[Dm.length(beam_targets) - 2] as atom)))
        {
            var new_filling = Dm.@new<obj_effect_abstract_gazer_beam_filling>(to_fill, beam_owner.dir);
            Dm.append(beam_fillings, new_filling);
        }
    }

    /// Recursive proc which affects whatever is caught within the beam
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:344
    public virtual async DmTask process_beam()
    {
        if (cycle_tracker > 33)
            stop_beaming();
        foreach (obj_effect_abstract_gazer_beam_filling fillings in Dm.each<obj_effect_abstract_gazer_beam_filling>(beam_fillings))
        {
            if (prob(98))
                continue;
            // 2% chance to pull you towards the beam
            await fillings.pull_victims();
        }
        foreach (turf target in Dm.each<turf>(targets))
        {
            if (iswallturf(target))
            {
                await ((turf_closed_wall)target).dismantle_wall(devastated: TRUE);
                continue;
            }
            if (isfloorturf(target))
                ((turf_open_floor)target).burn_tile();
            foreach (object victim in Dm.each<object>(target.contents))
            {
                if (victim is obj to_obliterate)
                {
                    if (Dm.truthy(Dm.bitand(to_obliterate.resistance_flags, INDESTRUCTIBLE)))
                        continue;
                    await to_obliterate.atom_destruction(FIRE);
                }
                if (victim is mob_living living_victim)
                {
                    if (victim == our_master?.resolve())
                        continue;
                    if (Dm.num(living_victim.stat) != STABLE)
                    {
                        playsound(living_victim, Dm.resource("sound/effects/supermatter.ogg"), 80, TRUE);
                        living_victim.visible_message(
                            span_danger(I18n.T("You see [] engulfed in the scorching wrath of the cosmos. For a moment, you see their silhouette flail in agony before fading to mere atoms.", living_victim)),
                            span_boldbig(span_hypnophrase(I18n.T("THE POWER OF THE COSMOS ITSELF POURS OUT OVER YOUR FORM. WAVES OF HEAT LATCH ONTO YOUR BODY, PULLING IT APART AT THE SEAMS. YOUR TOTAL ANNIHILATION TAKES ONLY A MOMENT BEFORE YOU ARE REDUCED BACK TO WHAT YOU ALWAYS WERE. MOTES OF MERE DUST..."))));
                        await living_victim.dust();
                    }
                    await living_victim.emote("scream");
                    await living_victim.apply_status_effect(typeof(datum_status_effect_star_mark));
                    await living_victim.apply_damage(damage: 30, damagetype: BURN, spread_damage: TRUE);
                }
            }
        }
        cycle_tracker++;
        damage_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(process_beam)), 0.3f * SECONDS, TIMER_STOPPABLE, file: "code/modules/mob/living/basic/heretic/star_gazer.dm", line: 391);
    }

    /// Stops the beam after we cancel it
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:394
    [SignalHandler]
    public virtual void stop_beaming()
    {
        sound_loop.stop();
        UnregisterSignal(owner, Dm.list(COMSIG_MOVABLE_MOVED, COMSIG_ATOM_DIR_CHANGE));
        QDEL_NULL(ref giga_laser);
        QDEL_NULL(ref beam_visual);
        QDEL_NULL(ref end_visual);
        QDEL_LIST(beam_fillings);
        deltimer(damage_timer);
        damage_timer = null;
        targets = null;
    }
}

// Visual effect at the start of the beam, has an opening/active/closing state
// tg: code/modules/mob/living/basic/heretic/star_gazer.dm:267
public partial class obj_effect_abstract_gazer_beam : obj_effect_abstract
{
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:272
    [DmParams("mapload", "target")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        turf target = Dm.arg<turf>(__extra, 0);
        object dot = base.Initialize(mapload, __extra);
        if (target == null)
            return INITIALIZE_HINT_QDEL;
        float Angle = Dm.num(get_angle_raw(x, y, pixel_x, pixel_y, target.x, target.y, target.pixel_x, target.pixel_y));
        var transform_matrix = Dm.matrix();
        Angle = round(Angle, 45);
        transform_matrix.Turn(Angle - 90);
        transform_matrix.Scale(2, 2);
        transform = transform_matrix;
        flick("gazer_beam_start", this);
        return dot;
    }
}

// Visual effect of the middle of the beam, has an opening/active/closing state
// tg: code/modules/mob/living/basic/heretic/star_gazer.dm:284
public partial class obj_effect_abstract_gazer_beam_filling : obj_effect_abstract
{
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:288
    [DmParams("mapload", "direction")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object direction = Dm.arg(__extra, 0);
        object dot = base.Initialize(mapload, __extra);
        if (!Dm.truthy(direction))
            return INITIALIZE_HINT_QDEL;
        float Angle = Dm.num(dir2angle(direction));
        var transform_matrix = Dm.matrix();
        transform_matrix.Turn(Angle);
        transform_matrix.Scale(2, 2);
        transform = transform_matrix;
        flick("gazer_beam_end_opening", this);
        return dot;
    }

    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:298
    public virtual async DmTask pull_victims()
    {
        foreach (atom_movable movable_atom in Dm.each<atom_movable>(orange(5, this)))
        {
            if (Dm.truthy(movable_atom.anchored) || Dm.num(movable_atom.move_resist) >= MOVE_FORCE_EXTREMELY_STRONG)
                continue;
            if (movable_atom is mob pulled_mob)
            {
                if (Dm.truthy(pulled_mob.mob_negates_gravity()))
                    continue;
            }
            await step_towards(movable_atom, this);
        }
    }
}

// Visual effect at the end of the beam, has an opening/active/closing state
// tg: code/modules/mob/living/basic/heretic/star_gazer.dm:310
public partial class obj_effect_abstract_gazer_beamend : obj_effect_abstract
{
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:313
    [DmParams("mapload", "origin")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        atom origin = Dm.arg<atom>(__extra, 0);
        object dot = base.Initialize(mapload, __extra);
        if (origin == null)
            return INITIALIZE_HINT_QDEL;
        float Angle = Dm.num(get_angle_raw(origin.x, origin.y, origin.pixel_x, origin.pixel_y, x, y, pixel_x, pixel_y));
        var transform_matrix = Dm.matrix();
        Angle = round(Angle, 45);
        transform_matrix.Turn(Angle);
        transform_matrix.Scale(2, 2);
        transform = transform_matrix;
        flick("gazer_beam_end_opening", this);
        return dot;
    }
}

// tg: code/modules/mob/living/basic/heretic/star_gazer.dm:330 Beam subtype that has a "windup" phase
public partial class obj_effect_ebeam_phase_in : obj_effect_ebeam
{
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:333
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        animate(this, Dm.named("time", 2 * SECONDS), Dm.named("alpha", 255), Dm.named("transform", Dm.matrix(3, 1, MATRIX_SCALE)));
        return dot;
    }
}

// tg: code/modules/mob/living/basic/heretic/star_gazer.dm:336 phased in, fully powered laser
public partial class obj_effect_ebeam_phased_in : obj_effect_ebeam
{
    // tg: code/modules/mob/living/basic/heretic/star_gazer.dm:337
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        transform = Dm.matrix(2, 2, MATRIX_SCALE);
        return dot;
    }
}
