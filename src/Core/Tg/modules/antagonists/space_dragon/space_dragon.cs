// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/space_dragon/space_dragon.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the space dragon's antagonist datum (its rift timer, the rifts' loss and its victory) and its objective to summon
// three rifts. It has no ui_name of its own, so its info window is the base's AntagInfoGeneric. The var blocks are generated.

// tg: code/modules/antagonists/space_dragon/space_dragon.dm:1
public partial class datum_antagonist_space_dragon : datum_antagonist
{
    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:34
    public override async DmTask greet()
    {
        await base.greet();
        to_chat(owner, I18n.T("<b>Through endless time and space we have moved. We do not remember from where we came, we do not know where we will go.  All of space belongs to us.\nIt is an empty void, of which our kind was the apex predator, and there was little to rival our claim to this title.\nBut now, we find intruders spread out amongst our claim, willing to fight our teeth with magics unimaginable, their dens like lights flickering in the depths of space.\nToday, we will snuff out one of those lights.</b>"));
        to_chat(owner, span_boldwarning(I18n.T("You have five minutes to find a safe location to place down the first rift.  If you take longer than five minutes to place a rift, you will be returned from whence you came.")));
        await owner.announce_objectives();
        owner.current.playsound_local(get_turf(owner.current) as atom, Dm.resource("sound/effects/magic/demon_attack1.ogg"), 80);
    }

    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:44
    public override async DmTask forge_objectives(params object[] __extra)
    {
        // Areas that will prove a challeng for the dragon and are provocative to the crew.
        DmList allowed_areas = TgState.Current.datum_antagonist_space_dragon__allowed_areas ??= (DmList)typecacheof(Dm.list(
            typeof(area_station_command),
            typeof(area_station_engineering),
            typeof(area_station_science),
            typeof(area_station_security)));

        DmList possible_areas = typecache_filter_list(get_sorted_areas() as DmList, allowed_areas) as DmList;
        foreach (area possible_area in Dm.each<area>(possible_areas))
        {
            if (Dm.truthy(Dm.initial(possible_area, (area a) => a.outdoors)) || !Dm.truthy(Dm.bitand(possible_area.area_flags, VALID_TERRITORY)))
                Dm.remove(possible_areas, possible_area);
        }

        for (int i = 1; i <= 5; i++)
            Dm.append(ref chosen_rift_areas, pick_n_take(possible_areas));

        datum_objective_summon_carp summon = await Dm.new_async<datum_objective_summon_carp>();
        Dm.append(ref objectives, summon);
        summon.owner = owner;
        summon.update_explanation_text();
    }

    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:68
    public override async DmTask on_gain()
    {
        await forge_objectives();
        rift_ability = Dm.@new<datum_action_innate_summon_rift>();
        locate_rift_ability = Dm.@new<datum_action_innate_locate_rift>();
        owner.set_assigned_role(SSjob.get_job_type(typeof(datum_job_space_dragon)) as datum_job);
        await base.on_gain();
    }

    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:75
    public override async DmTask on_removal()
    {
        owner.set_assigned_role(SSjob.get_job_type(typeof(datum_job_unassigned)) as datum_job);
        await base.on_removal();
    }

    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:79
    public override async DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        mob_living antag = mob_override ?? owner.current as mob_living;
        RegisterSignal(antag, COMSIG_LIVING_LIFE, nameof(rift_checks));
        RegisterSignal(antag, COMSIG_LIVING_DEATH, nameof(destroy_rifts));
        antag.add_faction(FACTION_CARP);
        // Give the ability over if we have one
        if (rift_ability != null)
            await rift_ability.Grant(antag);
        if (locate_rift_ability != null)
            await locate_rift_ability.Grant(antag);
        wavespeak = await antag.AddComponent(
            typeof(datum_component_mind_linker),
            Dm.named("network_name", "Wavespeak"),
            Dm.named("chat_color", "#635BAF"),
            Dm.named("signals_which_destroy_us", Dm.list(COMSIG_LIVING_DEATH)),
            Dm.named("speech_action_icon", Dm.resource("icons/mob/actions/actions_space_dragon.dmi")),
            Dm.named("speech_action_icon_state", "wavespeak")) as datum_component_mind_linker;
        RegisterSignal(wavespeak, COMSIG_QDELETING, nameof(clear_wavespeak));
        return null;
    }

    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:97
    public override async DmTask remove_innate_effects(mob_living mob_override = null)
    {
        mob_living antag = mob_override ?? owner.current as mob_living;
        UnregisterSignal(antag, COMSIG_LIVING_LIFE);
        UnregisterSignal(antag, COMSIG_LIVING_DEATH);
        antag.remove_faction(FACTION_CARP);
        if (rift_ability != null)
            await rift_ability.Remove(antag);
        if (locate_rift_ability != null)
            await locate_rift_ability.Remove(antag);
        QDEL_NULL(ref wavespeak);
    }

    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:106
    public override object Destroy(float? force = null)
    {
        rift_list = null;
        carp = null;
        QDEL_NULL(ref rift_ability);
        QDEL_NULL(ref locate_rift_ability);
        QDEL_NULL(ref wavespeak);
        chosen_rift_areas.Cut();
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:115
    public override async DmTask<object> get_preview_icon()
    {
        // uni_icon: the port's icons are BYOND's
        icon icon = Dm.icon(Dm.resource("icons/mob/nonhuman-player/spacedragon.dmi"), "spacedragon");

        icon.Blend(COLOR_STRONG_VIOLET, ICON_MULTIPLY); // blend_color
        icon.Blend(Dm.icon(Dm.resource("icons/mob/nonhuman-player/spacedragon.dmi"), "spacedragon_overlay_base"), ICON_OVERLAY); // blend_icon

        icon.Crop(10, 9, 54, 53);
        icon.Scale(ANTAGONIST_PREVIEW_ICON_SIZE, ANTAGONIST_PREVIEW_ICON_SIZE);

        return icon;
    }

    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:126
    [SignalHandler]
    public virtual void clear_wavespeak()
    {
        wavespeak = null;
    }

    /**
     * Checks to see if we need to do anything with the current state of the dragon's rifts.
     *
     * A simple update check which sees if we need to do anything based on the current state of the dragon's rifts.
     */
    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:136
    public virtual async DmTask rift_checks()
    {
        if ((rifts_charged == 3 || (Dm.eq(SSshuttle?.emergency?.mode, SHUTTLE_DOCKED) && rifts_charged > 0)) && !Dm.truthy(objective_complete))
        {
            await victory();
            return;
        }
        if (riftTimer == -1)
            return;
        riftTimer = Math.Min(riftTimer + 1, maxRiftTimer + 1);
        if (riftTimer == (maxRiftTimer - 60))
        {
            to_chat(owner.current, span_boldwarning(I18n.T("You have a minute left to summon the rift! Get to it!")));
            return;
        }
        if (riftTimer >= maxRiftTimer)
        {
            to_chat(owner.current, span_boldwarning(I18n.T("You've failed to summon the rift in a timely manner! You're being pulled back from whence you came!")));
            await destroy_rifts();
            Dm.output_to(owner.current, sound(Dm.resource("sound/effects/magic/demon_dies.ogg"))); // SEND_SOUND (DIRECT_OUTPUT, rules 12)
            await ((mob_living)owner.current).death(/* gibbed = */ TRUE);
            QDEL_NULL(ref owner.current);
        }
    }

    /**
     * Destroys all of Space Dragon's current rifts.
     *
     * QDeletes all the current rifts after removing their references to other objects.
     * Currently, the only reference they have is to the Dragon which created them, so we clear that before deleting them.
     * Currently used when Space Dragon dies or one of his rifts is destroyed.
     */
    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:160
    public virtual async DmTask destroy_rifts()
    {
        if (Dm.truthy(objective_complete))
            return;
        rifts_charged = 0;
        ADD_TRAIT(owner.current, TRAIT_RIFT_FAILURE, REF(this));
        await owner.current.add_movespeed_modifier(typeof(datum_movespeed_modifier_dragon_depression));
        riftTimer = -1;
        Dm.output_to(owner.current, sound(Dm.resource("sound/vehicles/rocketlaunch.ogg"))); // SEND_SOUND (DIRECT_OUTPUT, rules 12)
        foreach (obj_structure_carp_rift rift in Dm.each<obj_structure_carp_rift>(rift_list))
        {
            rift.dragon = null;
            Dm.remove(rift_list, rift);
            if (!QDELETED(rift))
                qdel(rift); // QDEL_NULL(rift): the loop's own variable
        }
    }

    /**
     * Sets up Space Dragon's victory for completing the objectives.
     *
     * Triggers when Space Dragon completes his objective.
     * Calls the shuttle with a coefficient of 3, making it impossible to recall.
     * Sets all of his rifts to allow for infinite sentient carp spawns
     * Also plays appropriate sounds and CENTCOM messages.
     */
    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:182
    public virtual async DmTask victory()
    {
        objective_complete = TRUE;
        await permanant_empower();
        datum_objective_summon_carp main_objective = Dm.locate<datum_objective_summon_carp>(objectives);
        if (main_objective != null)
            main_objective.completed = TRUE;
        priority_announce(I18n.T("A large amount of lifeforms have been detected approaching [] at extreme speeds. Remaining crew are advised to evacuate as soon as possible.", station_name()), I18n.T("[] Wildlife Observations", command_name()), has_important_message: TRUE);
        sound_to_playing_players(Dm.resource("sound/mobs/non-humanoids/space_dragon/space_dragon_roar.ogg"), volume: 75);
        foreach (obj_structure_carp_rift rift in Dm.each<obj_structure_carp_rift>(rift_list))
        {
            rift.carp_stored = 999999;
            rift.time_charged = rift.max_charge;
        }
    }

    /**
     * Gives Space Dragon their the rift speed buff permanently and fully heals the user.
     *
     * Gives Space Dragon the enraged speed buff from charging rifts permanently.
     * Only happens in circumstances where Space Dragon completes their objective.
     * Also gives them a full heal.
     */
    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:201
    public virtual async DmTask permanant_empower()
    {
        mob_living current = (mob_living)owner.current;
        await current.fully_heal();
        current.add_filter("anger_glow", 3, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", COLOR_CARP_RIFT_RED), Dm.kv("size", 5)));
        await current.add_movespeed_modifier(typeof(datum_movespeed_modifier_dragon_rage));
    }

    /**
     * Handles Space Dragon's temporary empowerment after boosting a rift.
     *
     * Empowers and depowers Space Dragon after a successful rift charge.
     * Empowered, Space Dragon regains all his health and becomes temporarily faster for 30 seconds, along with being tinted red.
     */
    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:212
    public virtual async DmTask rift_empower()
    {
        mob_living current = (mob_living)owner.current;
        await current.fully_heal();
        current.add_filter("anger_glow", 3, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", COLOR_CARP_RIFT_RED), Dm.kv("size", 5)));
        await current.add_movespeed_modifier(typeof(datum_movespeed_modifier_dragon_rage));
        _addtimer(Dm.@new<datum_callback>(this, nameof(rift_depower)), 30 * SECONDS, file: "code/modules/antagonists/space_dragon/space_dragon.dm", line: 216);
    }

    /**
     * Removes Space Dragon's rift speed buff.
     *
     * Removes Space Dragon's speed buff from charging a rift.  This is only called
     * in rift_empower, which uses a timer to call this after 30 seconds.  Also
     * removes the red glow from Space Dragon which is synonymous with the speed buff.
     */
    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:225
    public virtual void rift_depower()
    {
        owner.current.remove_filter("anger_glow");
        owner.current.remove_movespeed_modifier(typeof(datum_movespeed_modifier_dragon_rage));
    }

    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:244
    public override object roundend_report()
    {
        DmList parts = Dm.list();
        datum_objective_summon_carp S = Dm.locate<datum_objective_summon_carp>(objectives);
        if (Dm.truthy(S.check_completion()))
            Dm.append(parts, I18n.T("<span class='redtext big'>The [] has succeeded! Station space has been reclaimed by the space carp!</span>", name));
        Dm.append(parts, printplayer(owner));
        bool objectives_complete = true;
        if (Dm.truthy(objectives.len))
        {
            Dm.append(parts, printobjectives(objectives));
            foreach (datum_objective objective in Dm.each<datum_objective>(objectives))
            {
                if (!Dm.truthy(objective.check_completion()))
                {
                    objectives_complete = false;
                    break;
                }
            }
        }
        if (objectives_complete)
            Dm.append(parts, I18n.T("<span class='greentext big'>The [] was successful!</span>", name));
        else
            Dm.append(parts, I18n.T("<span class='redtext big'>The [] has failed!</span>", name));

        if (Dm.truthy(Dm.length(carp)))
        {
            Dm.append(parts, span_header(I18n.T("<br>The [] was assisted by:", name)));
            Dm.append(parts, "<ul class='playerlist'>");
            DmList players_to_carp_taken = Dm.list();
            foreach (datum_mind carpy in Dm.each<datum_mind>(carp))
                players_to_carp_taken[carpy.key] = Dm.num(players_to_carp_taken[carpy.key]) + 1;
            string list = "";
            foreach (object carp_user in Dm.each(players_to_carp_taken))
                list += I18n.T("<li><b>[]</b>, who played <b>[]</b> space carps.</li>", carp_user, players_to_carp_taken[carp_user]);
            Dm.append(parts, list);
            Dm.append(parts, "</ul>");
        }

        return Dm.text("<div class='panel redborder'>[]</div>", parts.Join("<br>"));
    }
}

// tg: code/modules/antagonists/space_dragon/space_dragon.dm:229
public partial class datum_objective_summon_carp : datum_objective
{
    // tg: code/modules/antagonists/space_dragon/space_dragon.dm:232
    public override void update_explanation_text()
    {
        datum_antagonist_space_dragon dragon_owner = owner.has_antag_datum(typeof(datum_antagonist_space_dragon)) as datum_antagonist_space_dragon;
        if (dragon_owner == null)
            return;

        DmList converted_names = Dm.list();
        foreach (area possible_area in Dm.each<area>(dragon_owner.chosen_rift_areas))
            Dm.append(ref converted_names, possible_area.get_original_area_name());

        explanation_text = Dm.initial(this, (datum_objective_summon_carp p) => p.explanation_text);
        explanation_text = Dm.text("[][]", explanation_text, I18n.T(" Your possible rift locations are: []", english_list(converted_names)));
    }
}

public sealed partial class TgState
{
    internal DmList datum_antagonist_space_dragon__allowed_areas;
}
