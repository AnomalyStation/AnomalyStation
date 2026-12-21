// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/cult/cult_items.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The cult's items: the ritual dagger and the eldritch longsword, the bola, the whetstone and the flask, the shuttle curse, the summoning orb,
// the veil shifter, the mirror shield, the blood halberd, barrage and beam. The haunted blade is the summoning's. The var block is generated.

// tg: code/modules/antagonists/cult/cult_items.dm:568
public partial class obj_item_sharpener_cult : obj_item_sharpener
{
    // tg: code/modules/antagonists/cult/cult_items.dm:577
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        icon_state = Dm.text("cult_sharpener[]", uses == 0 ? "_used" : "");
        return await base.update_icon_state(__extra);
    }
}

// tg: code/modules/antagonists/cult/cult_items.dm:87
public partial class obj_item_melee_cultblade : obj_item_melee
{
    // tg: code/modules/antagonists/cult/cult_items.dm:116
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_butchering),
            Dm.named("speed", 4 * SECONDS),
            Dm.named("effectiveness", 100)));
        alt_continuous = string_list(alt_continuous) as DmList;
        alt_simple = string_list(alt_simple) as DmList;
        Waiting.NoSleep(AddComponent(typeof(datum_component_alternative_sharpness), SHARP_POINTY, alt_continuous, alt_simple, -5));
        ADD_TRAIT(this, TRAIT_CONTRABAND, INNATE_TRAIT);
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:127
    public override async DmTask<object> hit_reaction(mob_living_carbon_human owner = null, atom_movable hitby = null, string attack_text = null, float? final_block_chance = null, float? damage = null, float? attack_type = null, string damage_type = null)
    {
        if (attack_type == OVERWHELMING_ATTACK)
            return FALSE;

        if (Dm.truthy(IS_CULTIST(owner)) && prob(final_block_chance ?? 0))
        {
            Dm.@new<obj_effect_temp_visual_cult_sparks>(get_turf(owner));
            owner.visible_message(span_danger(I18n.T("[] parries [] with []!", owner, attack_text, this)));
            return TRUE;
        }
        return FALSE;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:138
    public override async DmTask<object> attack__proc(mob_living target = null, mob_living user = null, DmList modifiers = null, object attack_modifiers = null, params object[] __extra)
    {
        if (!Dm.truthy(IS_CULTIST(user)) && !Dm.truthy(free_use))
        {
            await user.Paralyze(100);
            await user.dropItemToGround(this, TRUE);
            user.visible_message(span_warning(I18n.T("A powerful force shoves [] away from []!", user, target)),
                span_cult_large(I18n.T("\"You shouldn't play with sharp things. You'll poke someone's eye out.\"")));
            if (ishuman(user))
            {
                mob_living_carbon_human miscreant = user as mob_living_carbon_human;
                await miscreant.apply_damage(rand(force / 2, force), BRUTE, pick(GLOB.arm_zones));
            }
            else
                await user.adjust_brute_loss(rand(force / 2, force));
            return null;
        }
        return await base.attack__proc(target, user, modifiers, attack_modifiers, __extra);
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:513
    public override async DmTask<object> pickup(mob user = null)
    {
        await base.pickup(user);
        if (!Dm.truthy(IS_CULTIST(user)) && !Dm.truthy(free_use))
            to_chat(user, span_cult_large(I18n.T("\"I wouldn't advise that.\"")));
        return null;
    }
}

// tg: code/modules/antagonists/cult/cult_items.dm:11
public partial class obj_item_melee_cultblade_dagger : obj_item_melee_cultblade
{
    // tg: code/modules/antagonists/cult/cult_items.dm:35
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        RegisterSignal(this, COMSIG_MOVABLE_IMPACT_ZONE, nameof(on_impact_zone));
        image silicon_image = image(icon: Dm.resource("icons/effects/blood.dmi"), icon_state: null, loc: this);
        silicon_image.@override = TRUE;
        add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_silicons), "cult_dagger", silicon_image);

        string examine_text = I18n.T("Allows the scribing of blood runes of the cult of Nar'Sie.\nHitting a cult structure will unanchor or reanchor it. Cult Girders will be destroyed in a single blow.\nCan be used to scrape blood runes away, removing any trace of them.\nStriking another cultist with it will purge all holy water from them and transform it into unholy water.\nStriking a noncultist, however, will tear their flesh.");

        Waiting.NoSleep(AddComponent(typeof(datum_component_cult_ritual_item), span_cult(examine_text)));
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:50
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref boomerang_component);
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:54
    public override async DmTask<object> hit_reaction(mob_living_carbon_human owner = null, atom_movable hitby = null, string attack_text = null, float? final_block_chance = null, float? damage = null, float? attack_type = null, string damage_type = null)
    {
        string block_message = Dm.text("[] parries [] with []", owner, attack_text, this);
        if (owner.get_active_held_item() != this)
            block_message = Dm.text("[] parries [] with [] in their offhand", owner, attack_text, this);

        // The projectile clause is always true in tg (a != x || a != y), so it never blocks anything alone.
        if (Dm.truthy(IS_CULTIST(owner)) && prob(final_block_chance ?? 0) && (attack_type != PROJECTILE_ATTACK || attack_type != OVERWHELMING_ATTACK))
        {
            Dm.@new<obj_effect_temp_visual_cult_sparks>(get_turf(owner));
            owner.visible_message(span_danger(block_message));
            return TRUE;
        }
        return FALSE;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:66
    public override async DmTask<object> on_thrown(mob_living_carbon user = null, atom target = null)
    {
        object dot = await base.on_thrown(user, target);
        if (!Dm.truthy(dot))
            return dot;
        if (Dm.truthy(IS_CULTIST(user)))
        {
            if (boomerang_component != null)
            {
                REMOVE_TRAIT(this, TRAIT_UNCATCHABLE, HELD_ITEM_TRAIT);
                QDEL_NULL(ref boomerang_component);
            }
        }
        else if (boomerang_component == null)
        {
            ADD_TRAIT(this, TRAIT_UNCATCHABLE, HELD_ITEM_TRAIT);
            boomerang_component = await AddComponent(typeof(datum_component_boomerang), throw_range) as datum_component_boomerang;
        }
        return dot;
    }

    // Called when the dagger is impacting someone: it cancels if the person hit isn't the thrower, while boomeranging.
    // tg: code/modules/antagonists/cult/cult_items.dm:79
    [SignalHandler]
    public virtual object on_impact_zone(atom source = null, mob_living hitby = null, object zone = null, object blocked = null, datum_thrownthing throwingdatum = null)
    {
        mob_living thrower = throwingdatum?.get_thrower() as mob_living;
        if (boomerang_component != null && hitby != thrower)
            return MOVABLE_IMPACT_ZONE_OVERRIDE;
        return null;
    }
}

// tg: code/modules/antagonists/cult/cult_items.dm:518
public partial class datum_action_innate_dash_cult : datum_action_innate_dash
{
    // tg: code/modules/antagonists/cult/cult_items.dm:529
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (Dm.truthy(IS_CULTIST(owner)) && Dm.truthy(current_charges))
            return TRUE;
        return FALSE;
    }
}

// tg: code/modules/antagonists/cult/cult_items.dm:535
public partial class obj_item_restraints_legcuffs_bola_cult : obj_item_restraints_legcuffs_bola
{
    private const float CULT_BOLA_PICKUP_STUN = 6 * SECONDS;

    // tg: code/modules/antagonists/cult/cult_items.dm:544
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_hand(user, modifiers, __extra);

        if (Dm.truthy(IS_CULTIST(user)) || !(user is mob_living_carbon carbon_user))
            return dot;
        if (carbon_user.num_legs < 2 || carbon_user.legcuffed != null) //if they can't be ensnared, stun for the same time as it takes to breakout of bola
        {
            to_chat(user, span_cult_large(I18n.T("\"I wouldn't advise that.\"")));
            await carbon_user.dropItemToGround(this, TRUE);
            await carbon_user.Paralyze(CULT_BOLA_PICKUP_STUN);
        }
        else
        {
            to_chat(user, span_warning(I18n.T("The bola seems to take on a life of its own!")));
            await ensnare(carbon_user);
            await carbon_user.update_held_items();
        }
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:561
    public override object throw_impact(atom hit_atom = null, datum_thrownthing throwingdatum = null, params object[] __extra)
    {
        if (hit_atom is mob hit_mob && Dm.truthy(IS_CULTIST(hit_mob)))
            return null;
        return base.throw_impact(hit_atom, throwingdatum, __extra);
    }
}

// tg: code/modules/antagonists/cult/cult_items.dm:581
public partial class obj_item_reagent_containers_cup_beaker_unholywater : obj_item_reagent_containers_cup_beaker
{
    // tg: code/modules/antagonists/cult/cult_items.dm:592
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_CONTRABAND, INNATE_TRAIT);
        return dot;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/cult/cult_items.dm:606-609  the shuttle curse's static vars
    internal float obj_item_shuttle_curse__totalcurses;
    internal float obj_item_shuttle_curse__first_curse_time;
    internal DmList obj_item_shuttle_curse__remaining_curses;
}

// tg: code/modules/antagonists/cult/cult_items.dm:599
public partial class obj_item_shuttle_curse : obj_item
{
    ///if the max number of shuttle curses are used within this duration, the entire cult gets an achievement
    private const float SHUTTLE_CURSE_OMFG_TIMESPAN = 10 * SECONDS;

    // tg: code/modules/antagonists/cult/cult_items.dm:605
    public static float totalcurses
    {
        get => TgState.Current.obj_item_shuttle_curse__totalcurses;
        set => TgState.Current.obj_item_shuttle_curse__totalcurses = value;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:607
    public static float first_curse_time
    {
        get => TgState.Current.obj_item_shuttle_curse__first_curse_time;
        set => TgState.Current.obj_item_shuttle_curse__first_curse_time = value;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:609
    public static DmList remaining_curses
    {
        get => TgState.Current.obj_item_shuttle_curse__remaining_curses;
        set => TgState.Current.obj_item_shuttle_curse__remaining_curses = value;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:611
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        var living = user as mob_living;
        if (!Dm.truthy(IS_CULTIST(user)))
        {
            await living.dropItemToGround(this, TRUE);
            await living.Paralyze(100);
            to_chat(user, span_warning(I18n.T("A powerful force shoves you away from []!", this)));
            return null;
        }
        if (totalcurses >= MAX_SHUTTLE_CURSES)
        {
            to_chat(user, span_warning(I18n.T("You try to shatter the orb, but it remains as solid as a rock!")));
            to_chat(user, span_danger(span_big(I18n.T("It seems that the blood cult has exhausted its ability to curse the emergency escape shuttle. It would be unwise to create more cursed orbs or to continue to try to shatter this one."))));
            return null;
        }
        if (Dm.truthy(locate<obj_narsie>(SSpoints_of_interest.narsies)))
        {
            to_chat(user, span_warning(I18n.T("Nar'Sie is already on this plane, there is no delaying the end of all things.")));
            return null;
        }

        if (Dm.eq(SSshuttle.emergency.mode, SHUTTLE_CALL))
        {
            float cursetime = 3 * MINUTES;
            float timer = Dm.num(SSshuttle.emergency.timeLeft(1)) + cursetime;
            float security_num = Dm.num(SSsecurity_level.get_current_level_as_number());
            float set_coefficient = 1;

            if (totalcurses == 0)
                first_curse_time = world.time;

            if (security_num == SEC_LEVEL_GREEN)
                set_coefficient = 2;
            else if (security_num == SEC_LEVEL_BLUE)
                set_coefficient = 1;
            else
                set_coefficient = 0.5f;
            float surplus = timer - (Dm.num(SSshuttle.emergency_call_time) * set_coefficient);
            SSshuttle.emergency.setTimer(timer);
            if (surplus > 0)
                SSshuttle.block_recall(surplus);
            totalcurses++;
            to_chat(user, span_danger(I18n.T("You shatter the orb! A dark essence spirals into the air, then disappears.")));
            playsound(user.loc, Dm.resource("sound/effects/glass/glassbr1.ogg"), 50, TRUE);

            if (remaining_curses == null)
                remaining_curses = strings(CULT_SHUTTLE_CURSE, "curse_announce") as DmList;

            string curse_message = Dm.str(pick_n_take(remaining_curses)) ?? "Something has gone horrendously wrong...";
            if (curse_message.Length == 0)
                curse_message = "Something has gone horrendously wrong...";

            curse_message += " The shuttle will be delayed by three minutes.";
            priority_announce(Dm.text("[]", curse_message), "System Failure", Dm.resource("sound/announcer/notice/notice1.ogg"));
            if (MAX_SHUTTLE_CURSES - totalcurses <= 0)
                to_chat(user, span_danger(span_big(I18n.T("You sense that the emergency escape shuttle can no longer be cursed. It would be unwise to create more cursed orbs."))));
            else if (MAX_SHUTTLE_CURSES - totalcurses == 1)
                to_chat(user, span_danger(span_big(I18n.T("You sense that the emergency escape shuttle can only be cursed one more time."))));
            else
                to_chat(user, span_danger(span_big(I18n.T("You sense that the emergency escape shuttle can only be cursed [] more times.", MAX_SHUTTLE_CURSES - totalcurses))));

            if (totalcurses >= MAX_SHUTTLE_CURSES && (world.time < first_curse_time + SHUTTLE_CURSE_OMFG_TIMESPAN))
            {
                object omfg_message = pick_list(CULT_SHUTTLE_CURSE, "omfg_announce") ?? "LEAVE US ALONE!";
                _addtimer(Dm.@new<datum_callback>(null, "priority_announce", omfg_message, "Priority Alert", Dm.resource("sound/announcer/announcement/announce_syndi.ogg"), null, "Nanotrasen Department of Transportation: Central Command"), rand(2 * SECONDS, 6 * SECONDS), file: "code/modules/antagonists/cult/cult_items.dm", line: 663);
                foreach (mob iter_player in Dm.each<mob>(GLOB.player_list))
                {
                    if (Dm.truthy(IS_CULTIST(iter_player)))
                        iter_player.client?.give_award(typeof(datum_award_achievement_misc_cult_shuttle_omfg), iter_player);
                }
            }

            qdel(this);
        }
        return null;
    }
}

// tg: code/modules/antagonists/cult/cult_items.dm:674
public partial class obj_item_proteon_orb : obj_item
{
    private const float GATEWAY_TURF_SCAN_RANGE = 40;

    // tg: code/modules/antagonists/cult/cult_items.dm:682
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        var lines = dot as DmList ?? Dm.list();
        if (!Dm.truthy(IS_CULTIST(user)) && user is mob_living living_user)
        {
            await living_user.adjust_organ_loss(ORGAN_SLOT_BRAIN, 5);
            Dm.append(ref lines, span_danger(I18n.T("It hurts just to look at it. Better keep away.")));
        }
        else
            Dm.append(ref lines, span_cult(I18n.T("It can be used to create a gateway to Nar'Sie's domain, which will summon weak, sentient constructs over time.")));
        return lines;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:691
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        DmList turfs_to_scan = await detect_room(get_turf(user), max_size: GATEWAY_TURF_SCAN_RANGE) as DmList;

        if (!Dm.truthy(IS_CULTIST(user)))
        {
            to_chat(user, span_cult_large(I18n.T("\"You want to enter my domain? Go ahead.\"")));
            turfs_to_scan = null; // narsie wants to have some fun and the veil wont stop her
        }

        foreach (turf hole_candidate in Dm.each<turf>(turfs_to_scan))
        {
            if (Dm.truthy(locate<obj_structure_spawner_sentient_proteon_spawner>(hole_candidate)))
            {
                to_chat(user, span_cult_bold(I18n.T("There's a gateway too close nearby. The veil is not yet weak enough to allow such close rips in its fabric.")));
                return null;
            }
        }
        to_chat(user, span_cult_bold_italic(I18n.T("You focus on [] and direct it into the ground. It rumbles...", this)));

        var hole_spot = get_turf(user) as turf_open;
        if (hole_spot == null || Dm.truthy(isgroundlessturf(hole_spot)))
        {
            to_chat(user, span_notice(I18n.T("This is not a suitable spot.")));
            return null;
        }

        Waiting.Detach(hole_spot.quake_gateway(user as mob_living));
        qdel(this);
        return null;
    }
}

public partial class turf_open
{
    /**
     * Bespoke proc that happens when a proteon orb is activated, creating a gateway.
     * If activated by a non-cultist, they get an unusual game over.
    */
    // tg: code/modules/antagonists/cult/cult_items.dm:717
    public virtual async DmTask quake_gateway(mob_living user = null)
    {
        Shake(2, 2, 5 * SECONDS);
        await narsie_act(TRUE, TRUE, 100);
        bool fucked = false;
        if (!Dm.truthy(IS_CULTIST(user)))
        {
            fucked = true;
            ADD_TRAIT(user, TRAIT_NO_TRANSFORM, REF(this)); // keep em in place
            await user.add_atom_colour(COLOR_CULT_RED, TEMPORARY_COLOUR_PRIORITY);
            user.visible_message(span_cult_bold(I18n.T("Dark tendrils appear from the ground and root [] in place!", user)));
        }
        await Dm.sleep(5 * SECONDS);
        Dm.@new<obj_structure_spawner_sentient_proteon_spawner>(this);
        visible_message(span_cult_bold(I18n.T("A mysterious hole appears out of nowhere!")));
        if (!fucked || Dm.truthy(QDELETED(user)))
            return;
        if (get_turf(user) != this) // they get away. for now
        {
            REMOVE_TRAIT(user, TRAIT_NO_TRANSFORM, REF(this));
            return;
        }
        user.visible_message(span_cult_bold(I18n.T("[] is pulled into the portal through an infinitesmally minuscule hole, shredding []!", user, user.p_their())));
        await Dm.sleep(5 * SECONDS);
        user.visible_message(span_cult_italic(I18n.T("An unusually large construct appears through the portal!")));
        await user.gib(); // total destruction
        var remnant = Dm.@new<mob_living_basic_construct_proteon_hostile>(get_step_rand(this));
        remnant.name = Dm.text("[]", user);
        remnant.transform = Dm.matrix(remnant.transform).Scale(1.5f); // *= 1.5
    }
}

// tg: code/modules/antagonists/cult/cult_items.dm:744
public partial class obj_item_cult_shift : obj_item
{
    // tg: code/modules/antagonists/cult/cult_items.dm:752
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        var lines = dot as DmList ?? Dm.list();
        if (Dm.truthy(uses))
            Dm.append(ref lines, span_cult(I18n.T("It has [] use\\s remaining.", uses)));
        else
            Dm.append(ref lines, span_cult(I18n.T("It seems drained.")));
        return lines;
    }

    ///Handles teleporting the atom we're pulling along with us when using the shifter
    // tg: code/modules/antagonists/cult/cult_items.dm:760
    public virtual async DmTask<object> handle_teleport_grab(turf target_turf = null, mob user = null)
    {
        var pulling_user = user as mob_living_carbon;
        if (pulling_user.pulling != null)
        {
            atom_movable pulled = pulling_user.pulling;
            await do_teleport(pulled, target_turf, channel: TELEPORT_CHANNEL_CULT);
            return pulled;
        }
        return null;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:767
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        if (!Dm.truthy(uses) || !(user is mob_living_carbon user_cultist))
        {
            to_chat(user, span_warning(I18n.T("The [] is dull and unmoving in your hands.", this)));
            return null;
        }
        if (!Dm.truthy(IS_CULTIST(user)))
        {
            await user_cultist.dropItemToGround(this, TRUE);
            await step(this, Dm.num(pick(GLOB.alldirs)));
            to_chat(user, span_warning(I18n.T("The [] flickers out of your hands, your connection to this dimension is too strong!", this)));
            return null;
        }

        //Initial teleport location
        turf mobloc = get_turf(user_cultist);
        //Teleport target turf, with some error to spice it up
        var destination = get_teleport_loc(location: mobloc, target: user_cultist, distance: 9, density_check: TRUE, errorx: 3, errory: 1, eoffsety: 1) as turf;
        //The atom the user was pulling when using the shifter; we handle it here before teleporting the user as to not lose their 'pulling' var
        var pulled = await handle_teleport_grab(destination, user_cultist) as atom_movable;

        if (destination == null || !Dm.truthy(await do_teleport(user_cultist, destination, channel: TELEPORT_CHANNEL_CULT)))
        {
            playsound(this, Dm.resource("sound/items/haunted/ghostitemattack.ogg"), 100, TRUE);
            balloon_alert(user, I18n.T("teleport failed!"));
            return null;
        }

        uses--;
        if (uses <= 0)
            icon_state = "shifter_drained";

        if (pulled != null)
            await user_cultist.start_pulling(pulled); //forcemove (teleporting) resets pulls, so we need to re-pull

        Dm.@new<obj_effect_temp_visual_dir_setting_cult_phase_out>(mobloc, user_cultist.dir);
        Dm.@new<obj_effect_temp_visual_dir_setting_cult_phase>(destination, user_cultist.dir);
        return null;
    }
}

// tg: code/modules/antagonists/cult/cult_items.dm:1086
public partial class obj_item_shield_mirror : obj_item_shield
{
    // tg: code/modules/antagonists/cult/cult_items.dm:1105
    public override async DmTask<object> hit_reaction(mob_living_carbon_human owner = null, atom_movable hitby = null, string attack_text = null, float? final_block_chance = null, float? damage = null, float? attack_type = null, string damage_type = null)
    {
        if (!Dm.truthy(IS_CULTIST(owner)))
        {
            if (prob(50))
            {
                var bizarro = Dm.@new<mob_living_basic_illusion>(owner.loc);
                await bizarro.full_setup(owner, target_mob: owner, faction_override: Dm.list(FACTION_CULT), life: 10 * SECONDS, damage: 20, replicate: 5);

                to_chat(owner, span_bolddanger(I18n.T("You're betrayed by \"yourself\"!")));
            }
            return FALSE;
        }

        if (attack_type == PROJECTILE_ATTACK)
        {
            if (damage_type == BRUTE || damage_type == BURN)
            {
                if (damage >= 30)
                {
                    turf T = get_turf(owner);
                    T.visible_message(span_warning(I18n.T("The sheer force from [] shatters the mirror shield!", hitby)));
                    Dm.@new<obj_effect_temp_visual_cult_sparks>(T);
                    playsound(T, Dm.resource("sound/effects/glass/glassbr3.ogg"), 100);
                    await owner.Paralyze(25);
                    qdel(this);
                    return FALSE;
                }
            }
            var projectile = hitby as obj_projectile;
            if (Dm.truthy(projectile.reflectable))
                return FALSE; //To avoid reflection chance double-dipping with block chance
        }

        object dot = await base.hit_reaction(owner, hitby, attack_text, final_block_chance, damage, attack_type, damage_type);
        if (!Dm.truthy(dot))
            return FALSE;

        if (illusions > 0)
        {
            illusions--;
            _addtimer(Dm.@new<datum_callback>(this, nameof(readd)), 45 * SECONDS, file: "code/modules/antagonists/cult/cult_items.dm", line: 1134);
            if (prob(60)) // make a potentially slower, but replicable apparation
            {
                var apparation = Dm.@new<mob_living_basic_illusion>(owner.loc);
                await apparation.full_setup(owner, target_mob: null, faction_override: Dm.list(FACTION_CULT), life: 7 * SECONDS, damage: 10, replicate: 5);
                apparation.cached_multiplicative_slowdown = owner.cached_multiplicative_slowdown;
            }
            else // normal apparation designed to escape
            {
                var decoy = Dm.@new<mob_living_basic_illusion_escape>(owner.loc);
                await decoy.full_setup(owner, target_mob: owner, faction_override: Dm.list(FACTION_CULT), life: 7 * SECONDS, damage: 10); // Damage for retaliation
            }
        }
        return TRUE;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:1145
    public virtual void readd()
    {
        illusions++;
        if (illusions == Dm.initial(this, (obj_item_shield_mirror p) => p.illusions) && loc is mob_living holder)
            to_chat(holder, span_cult_italic(I18n.T("The shield's illusions are back at full strength!")));
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:1151
    public override async DmTask<object> IsReflect(object def_zone = null)
    {
        if (prob(block_chance))
            return TRUE;
        return FALSE;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:1156
    public override object throw_impact(atom hit_atom = null, datum_thrownthing throwingdatum = null, params object[] __extra)
    {
        if (hit_atom is mob_living target)
        {
            if (Dm.truthy(target.can_block_magic()) || Dm.truthy(IS_CULTIST(target)))
            {
                target.visible_message(span_warning(I18n.T("[] bounces off of [], as if repelled by an unseen force!", this, target)));
                return null;
            }
            if (Dm.truthy(IS_CULTIST(target)) && Dm.truthy(Waiting.NoSleep(target.put_in_active_hand(this))))
            {
                playsound(this, Dm.resource("sound/items/weapons/throwtap.ogg"), 50);
                target.visible_message(span_warning(I18n.T("[] catches [] out of the air!", target, this)));
                return null;
            }
            object dot = base.throw_impact(hit_atom, throwingdatum, __extra);
            if (!Dm.truthy(dot))
            {
                Waiting.Detach(target.Paralyze(30));
                Dm.@new<obj_effect_temp_visual_cult_sparks>(target);
                playsound(target, Dm.resource("sound/effects/glass/glassbr3.ogg"), 100);
                qdel(this);
            }
            return dot;
        }
        return base.throw_impact(hit_atom, throwingdatum, __extra);
    }
}

// tg: code/modules/antagonists/cult/cult_items.dm:805
public partial class obj_item_melee_cultblade_halberd : obj_item_melee_cultblade
{
    // tg: code/modules/antagonists/cult/cult_items.dm:827
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_butchering),
            Dm.named("speed", 10 * SECONDS),
            Dm.named("effectiveness", 90)));
        Waiting.NoSleep(AddComponent(typeof(datum_component_two_handed),
            Dm.named("force_unwielded", 17),
            Dm.named("force_wielded", 24)));
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:838
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        icon_state = HAS_TRAIT(this, TRAIT_WIELDED) ? Dm.text("[]1", base_icon_state) : Dm.text("[]0", base_icon_state);
        inhand_icon_state = HAS_TRAIT(this, TRAIT_WIELDED) ? Dm.text("[]1", base_icon_state) : Dm.text("[]0", base_icon_state);
        return await base.update_icon_state(__extra);
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:843
    public override object Destroy(float? force = null)
    {
        if (halberd_act != null)
            QDEL_NULL(ref halberd_act);
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:848
    public override object throw_impact(atom hit_atom = null, datum_thrownthing throwingdatum = null, params object[] __extra)
    {
        turf T = get_turf(hit_atom);
        if (hit_atom is mob_living target)
        {
            if (Dm.truthy(IS_CULTIST(target)) && Dm.truthy(Waiting.NoSleep(target.put_in_active_hand(this))))
            {
                playsound(this, Dm.resource("sound/items/weapons/throwtap.ogg"), 50);
                target.visible_message(span_warning(I18n.T("[] catches [] out of the air!", target, this)));
                return null;
            }
            if (Dm.truthy(target.can_block_magic()) || Dm.truthy(IS_CULTIST(target)))
            {
                target.visible_message(span_warning(I18n.T("[] bounces off of [], as if repelled by an unseen force!", this, target)));
                return null;
            }
            object dot = base.throw_impact(hit_atom, throwingdatum, __extra);
            if (!Dm.truthy(dot))
            {
                Waiting.Detach(target.Paralyze(50));
                break_halberd(T);
            }
            return dot;
        }
        return base.throw_impact(hit_atom, throwingdatum, __extra);
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:866
    public virtual void break_halberd(turf T = null)
    {
        if (T == null)
            T = get_turf(this);
        if (T != null)
        {
            T.visible_message(span_warning(I18n.T("[] shatters and melts back into blood!", this)));
            Dm.@new<obj_effect_temp_visual_cult_sparks>(T);
            Dm.@new<obj_effect_decal_cleanable_blood_splatter>(T);
            playsound(T, Dm.resource("sound/effects/glass/glassbr3.ogg"), 100);
        }
        qdel(this);
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:877
    public override async DmTask<object> hit_reaction(mob_living_carbon_human owner = null, atom_movable hitby = null, string attack_text = null, float? final_block_chance = null, float? damage = null, float? attack_type = null, string damage_type = null)
    {
        if (attack_type == OVERWHELMING_ATTACK)
            return FALSE;
        if (HAS_TRAIT(this, TRAIT_WIELDED))
            final_block_chance *= 2;
        if (Dm.truthy(IS_CULTIST(owner)) && prob(final_block_chance ?? 0))
        {
            owner.visible_message(span_danger(I18n.T("[] parries [] with []!", owner, attack_text, this)));
            Dm.@new<obj_effect_temp_visual_cult_sparks>(get_turf(owner));
            return TRUE;
        }
        return FALSE;
    }
}

// tg: code/modules/antagonists/cult/cult_items.dm:889
public partial class datum_action_innate_cult_halberd : datum_action_innate_cult
{
    // tg: code/modules/antagonists/cult/cult_items.dm:900
    public override async DmTask<object> Grant(mob user = null, params object[] __extra)
    {
        object dot = await base.Grant(user, __extra);
        halberd = Dm.arg(__extra, 0) as obj_item_melee_cultblade_halberd;
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:904
    public override async DmTask<object> Activate()
    {
        if (owner == halberd.loc || cooldown > world.time)
            return null;
        turf halberd_location = get_turf(halberd);
        turf owner_location = get_turf(owner);
        if (get_dist(owner_location, halberd_location) > 10)
            to_chat(owner, span_cult(I18n.T("The halberd is too far away!")));
        else
        {
            cooldown = world.time + 20;
            if (halberd.loc is mob_living current_owner)
            {
                await current_owner.dropItemToGround(halberd);
                current_owner.visible_message(span_warning(I18n.T("An unseen force pulls the bloody halberd from []'s hands!", current_owner)));
            }
            await halberd.throw_at(owner, 10, 2, owner);
        }
        return null;
    }
}

// tg: code/modules/antagonists/cult/cult_items.dm:938
public partial class obj_projectile_magic_arcane_barrage_blood : obj_projectile_magic_arcane_barrage
{
    // tg: code/modules/antagonists/cult/cult_items.dm:938
    public override async DmTask<object> Bump(atom target = null)
    {
        object dot = await base.Bump(target);
        turf our_turf = get_turf(target);
        playsound(our_turf, Dm.resource("sound/effects/splat.ogg"), 50, TRUE);
        Dm.@new<obj_effect_temp_visual_cult_sparks>(our_turf);
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:944
    public override async DmTask<object> prehit_pierce(atom target = null)
    {
        object dot = await base.prehit_pierce(target);
        if (!(target is mob))
            return PROJECTILE_PIERCE_NONE;

        var our_target = target as mob_living;
        if (!Dm.truthy(IS_CULTIST(our_target)))
            return PROJECTILE_PIERCE_NONE;

        if (our_target is mob_living_carbon carbon_cultist && our_target.stat != DEAD)
            await (carbon_cultist.reagents as datum_reagents).add_reagent(typeof(datum_reagent_fuel_unholywater), 4);
        if (isshade(our_target) || isconstruct(our_target))
        {
            var undead_abomination = our_target as mob_living_basic;
            if (undead_abomination.health + 5 < undead_abomination.maxHealth)
                await undead_abomination.adjust_brute_loss(-5);
        }
        return PROJECTILE_DELETE_WITHOUT_HITTING;
    }
}

// tg: code/modules/antagonists/cult/cult_items.dm:962
public partial class obj_item_blood_beam : obj_item
{
    // tg: code/modules/antagonists/cult/cult_items.dm:979
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_NODROP, CULT_TRAIT);
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:983
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        return await ranged_interact_with_atom(interacting_with, user, modifiers);
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:986
    public override async DmTask<object> ranged_interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (Dm.truthy(firing) || Dm.truthy(charging))
            return ITEM_INTERACT_BLOCKING;
        if (!ishuman(user))
            return ITEM_INTERACT_BLOCKING;
        angle = get_angle(user, interacting_with);
        charging = TRUE;
        Waiting.Detach(charge(user));
        if (Dm.truthy(await do_after(user, 9 * SECONDS, target: user)))
        {
            firing = TRUE;
            ADD_TRAIT(user, TRAIT_IMMOBILIZED, CULT_TRAIT);
            object @params = list2params(modifiers);
            Waiting.Detach(pewpew(user, @params));
            var N = Dm.@new<obj_structure_emergency_shield_cult_weak>(user.loc);
            if (Dm.truthy(await do_after(user, 9 * SECONDS, target: user)))
            {
                await user.Paralyze(40);
                to_chat(user, span_cult_italic(I18n.T("You have exhausted the power of this spell!")));
            }
            REMOVE_TRAIT(user, TRAIT_IMMOBILIZED, CULT_TRAIT);
            firing = FALSE;
            if (N != null)
                qdel(N);
            qdel(this);
        }
        charging = FALSE;
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:1011
    public virtual async DmTask charge(mob user = null)
    {
        obj O = null;
        playsound(this, Dm.resource("sound/effects/magic/lightning_chargeup.ogg"), 100, TRUE);
        for (int i = 1; i <= 12; i++)
        {
            if (!Dm.truthy(charging))
                break;
            if (i > 1)
                await Dm.sleep(1.5f * SECONDS);
            if (i < 4)
                O = Dm.@new<obj_effect_temp_visual_cult_rune_spawn_rune1_inner>(user.loc, 30, "#ff0000");
            else
            {
                O = Dm.@new<obj_effect_temp_visual_cult_rune_spawn_rune5>(user.loc, 30, "#ff0000");
                Dm.@new<obj_effect_temp_visual_dir_setting_cult_phase_out>(user.loc, user.dir);
            }
        }
        if (O != null)
            qdel(O);
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:1027
    public virtual async DmTask pewpew(mob user = null, object proximity_flag = null)
    {
        turf targets_from = get_turf(this);
        float spread = 40;
        bool second = false;
        float set_angle = Dm.num(angle);
        for (int i = 1; i <= 12; i++)
        {
            if (second)
            {
                set_angle = Dm.num(angle) - spread;
                spread -= 8;
            }
            else
            {
                await Dm.sleep(1.5f * SECONDS);
                set_angle = Dm.num(angle) + spread;
            }
            second = !second; //Handles beam firing in pairs
            if (!Dm.truthy(firing))
                break;
            playsound(this, Dm.resource("sound/effects/magic/exit_blood.ogg"), 75, TRUE);
            Dm.@new<obj_effect_temp_visual_dir_setting_cult_phase>(user.loc, user.dir);
            var temp_target = get_turf_in_angle(set_angle, targets_from, 40) as turf;
            foreach (turf target_turf in Dm.each<turf>(get_line(targets_from, temp_target)))
            {
                if (HAS_TRAIT(target_turf, TRAIT_TURF_BLESSED))
                {
                    temp_target = target_turf;
                    playsound(target_turf, Dm.resource("sound/effects/parry.ogg"), 50, TRUE);
                    Dm.@new<obj_effect_temp_visual_at_shield>(target_turf, target_turf);
                    break;
                }

                await target_turf.narsie_act(TRUE, TRUE);
                foreach (mob_living target in Dm.each<mob_living>(target_turf.contents))
                {
                    if (!Dm.truthy(IS_CULTIST(target)))
                    {
                        mob_living victim = target;
                        if (!Dm.truthy(victim.density))
                            continue;
                        await victim.Paralyze(20);
                        await victim.adjust_brute_loss(45);
                        playsound(victim, Dm.resource("sound/effects/hallucinations/wail.ogg"), 50, TRUE);
                        await victim.emote("scream");
                        continue;
                    }

                    Dm.@new<obj_effect_temp_visual_cult_sparks>(target_turf);
                    if (ishuman(target))
                    {
                        var cultie = target as mob_living_carbon_human;
                        if (cultie.stat != DEAD)
                            await (cultie.reagents as datum_reagents).add_reagent(typeof(datum_reagent_fuel_unholywater), 7);
                        continue;
                    }

                    if (!isshade(target) && !isconstruct(target))
                        continue;

                    var healed_guy = target as mob_living_basic;
                    if (healed_guy.health + 15 < healed_guy.maxHealth)
                        await healed_guy.adjust_brute_loss(-15);
                    else
                        healed_guy.health = healed_guy.maxHealth;
                }
            }

            user.Beam(temp_target, icon_state: "blood_beam", time: 7, beam_type: typeof(obj_effect_ebeam_blood));
        }
    }
}
