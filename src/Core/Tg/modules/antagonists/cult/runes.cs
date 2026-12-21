// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/cult/runes.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// This file contains runes. Runes are used by the cult to cause many different effects and are paramount to their success.
// They are drawn with a ritual dagger in blood, and are distinguishable to cultists and normal crew by examining.
// Fake runes can be drawn in crayon to fool people. Runes can either be invoked by one's self or with many different cultists.
// Each rune has a specific incantation that the cultists will say when invoking it. The var blocks are generated.

public partial class datum_controller_global_vars
{
    /// List of all teleport runes
    // tg: code/modules/antagonists/cult/runes.dm:2  GLOBAL_LIST(teleport_runes)
    public DmList teleport_runes;

    // tg: code/modules/antagonists/cult/runes.dm:2  (GLOBAL_UNMANAGED(teleport_runes), __DEFINES/__globals.dm)
    public virtual void InitGlobalteleport_runes()
    {
        Dm.append(ref gvars_datum_init_order, "teleport_runes");
    }

    /// Assoc list of every rune that can be drawn by ritual daggers. [rune_name] = [typepath]
    // tg: code/modules/antagonists/cult/runes.dm:4  GLOBAL_LIST_INIT(rune_types, generate_cult_rune_types())
    public DmList rune_types;

    // tg: code/modules/antagonists/cult/runes.dm:4  (GLOBAL_MANAGED(rune_types, ...), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalrune_types()
    {
        rune_types = generate_cult_rune_types();
        Dm.append(ref gvars_datum_init_order, "rune_types");
    }

    // tg: code/modules/antagonists/cult/runes.dm:611  GLOBAL_VAR_INIT(narsie_effect_last_modified, 0)
    public float narsie_effect_last_modified;

    public virtual void InitGlobalnarsie_effect_last_modified()
    {
        narsie_effect_last_modified = 0;
        Dm.append(ref gvars_datum_init_order, "narsie_effect_last_modified");
    }

    // tg: code/modules/antagonists/cult/runes.dm:612  GLOBAL_VAR_INIT(narsie_summon_count, 0)
    public float narsie_summon_count;

    public virtual void InitGlobalnarsie_summon_count()
    {
        narsie_summon_count = 0;
        Dm.append(ref gvars_datum_init_order, "narsie_summon_count");
    }

    ///how many sacrifices we have used, cultists get 1 free revive at the start
    // tg: code/__DEFINES/cult.dm:45  GLOBAL_VAR_INIT(sacrifices_used, -SOULS_TO_REVIVE)
    public float sacrifices_used;

    public virtual void InitGlobalsacrifices_used()
    {
        sacrifices_used = -SOULS_TO_REVIVE;
        Dm.append(ref gvars_datum_init_order, "sacrifices_used");
    }

    /// list of weakrefs to mobs OR minds that have been sacrificed
    // tg: code/__DEFINES/cult.dm:48  GLOBAL_LIST(sacrificed)
    public DmList sacrificed;

    public virtual void InitGlobalsacrificed()
    {
        Dm.append(ref gvars_datum_init_order, "sacrificed");
    }
}

public static partial class GlobalProcs
{
    /// Returns an associated list of rune types. [rune.cultist_name] = [typepath]
    // tg: code/modules/antagonists/cult/runes.dm:7
    public static DmList generate_cult_rune_types()
    {
        DmList runes = Dm.list();
        foreach (Type rune in Dm.each<Type>(subtypesof(typeof(obj_effect_rune))))
        {
            if (!Dm.truthy(Dm.initial(rune, (obj_effect_rune p) => p.can_be_scribed)))
                continue;
            runes[Dm.initial(rune, (obj_effect_rune p) => p.cultist_name)] = rune; // Uses the cultist name for displaying purposes
        }
        return runes;
    }

    // tg: code/modules/antagonists/cult/runes.dm:613
    public static void set_narsie_count(float new_count = 0)
    {
        GLOB.narsie_summon_count = new_count;
        // SEND_GLOBAL_SIGNAL(COMSIG_NARSIE_SUMMON_UPDATE, ...) (__DEFINES/dcs/helpers.dm:7), expanded inline
        if (Dm.truthy(SSdcs._listen_lookup?[COMSIG_NARSIE_SUMMON_UPDATE]))
            SSdcs._SendSignal(COMSIG_NARSIE_SUMMON_UPDATE, Dm.list(SSdcs, GLOB.narsie_summon_count));
    }

    // hsv_gradient(index, 1, c1, 3, c2, 6, c3, 9, c4) (__DEFINES/gradient.dm:4): the stops of the narsie fade are linear in HSV
    private static object narsie_gradient(float index, string c1, string mid, string end)
    {
        if (index <= 3)
            return BlendHSV(c1, mid, (index - 1) / 2);
        if (index <= 6)
            return mid;
        return BlendHSV(mid, end, (index - 6) / 3);
    }

    /// When narsie begins to be summoned, slowly dim the saturation of parallax and starlight
    // tg: code/modules/antagonists/cult/runes.dm:618
    public static async DmTask started_narsie_summon()
    {
        set_narsie_count(GLOB.narsie_summon_count + 1);
        if (GLOB.narsie_summon_count > 1)
            return;

        float started = world.time;
        GLOB.narsie_effect_last_modified = started;

        string starting_color = Dm.str(GLOB.starlight_color);
        DmList target_color = rgb2hsv(starting_color);
        target_color[2] = Dm.num(target_color[2]) * 0.4f;
        target_color[3] = Dm.num(target_color[3]) * 0.5f;
        string mid_color = hsv2rgb(target_color);
        string end_color = "#c21d57";
        for (int i = 1; i <= 9; i++)
        {
            if (GLOB.narsie_effect_last_modified > started)
                return;
            await set_starlight(narsie_gradient(i, starting_color, mid_color, end_color));
            await Dm.sleep(8 * SECONDS);
        }
    }

    /// Summon failed, time to work backwards
    // tg: code/modules/antagonists/cult/runes.dm:642
    public static async DmTask failed_narsie_summon()
    {
        set_narsie_count(GLOB.narsie_summon_count - 1);

        if (GLOB.narsie_summon_count > 1)
            return;
        float started = world.time;
        GLOB.narsie_effect_last_modified = started;
        object starting_color = GLOB.starlight_color;
        object end_color = GLOB.base_starlight_color;
        // We get 4 steps to fade in
        for (int i = 1; i <= 4; i++)
        {
            if (GLOB.narsie_effect_last_modified > started)
                return;
            await set_starlight(BlendHSV(starting_color, end_color, i / 4f));
            await Dm.sleep(8 * SECONDS);
        }
    }
}

// tg: code/modules/antagonists/cult/runes.dm:31
public partial class obj_effect_rune : obj_effect
{
    // tg: code/modules/antagonists/cult/runes.dm:78
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        object set_keyword = Dm.arg(__extra, 0);
        if (Dm.truthy(set_keyword))
            keyword = set_keyword;
        var I = Dm.image(Dm.resource("icons/effects/blood.dmi"), this, null) as image;
        I.@override = TRUE;
        add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_silicons), "cult_runes", I);
        ADD_TRAIT(this, TRAIT_MOPABLE, INNATE_TRAIT);
        return dot;
    }

    // tg: code/modules/antagonists/cult/runes.dm:87
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        DmList dot = await base.examine(user, __extra) as DmList;
        if (Dm.truthy(IS_CULTIST(user)) || Dm.eq(user.stat, DEAD)) //If they're a cultist or a ghost, tell them the effects
        {
            Dm.append(ref dot, Dm.text("<b>Name:</b> []\n<b>Effects:</b> []\n<b>Required Acolytes:</b> []", cultist_name, capitalize(cultist_desc), Dm.truthy(req_cultists_text) ? Dm.text("[]", req_cultists_text) : Dm.text("[]", req_cultists)));
            if (Dm.truthy(req_keyword) && Dm.truthy(keyword))
                Dm.append(ref dot, Dm.text("<b>Keyword:</b> []", keyword));
        }
        return dot;
    }

    // tg: code/modules/antagonists/cult/runes.dm:97
    public override async DmTask<object> attack_paw(mob user = null, DmList modifiers = null)
    {
        return await attack_hand(user, modifiers);
    }

    // tg: code/modules/antagonists/cult/runes.dm:100
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_hand(user, modifiers);
        if (Dm.truthy(dot))
            return dot;
        if (!Dm.truthy(IS_CULTIST_OR_CULTIST_MOB(user)))
        {
            to_chat(user, span_warning(I18n.T("You aren't able to understand the words of [].", this)));
            return null;
        }
        DmList invokers = can_invoke(user as mob_living);
        if (invokers.len >= req_cultists)
        {
            await invoke(invokers);
            SSblackbox?.record_feedback("tally", "cult_rune_invoke", 1, Dm.text("[]", name));
        }
        else
        {
            to_chat(user, span_danger(I18n.T("You need [] more adjacent cultists to use this rune in such a manner.", req_cultists - invokers.len)));
            await fail_invoke();
        }
        return null;
    }

    // tg: code/modules/antagonists/cult/runes.dm:114
    public override async DmTask<object> attack_animal(mob user = null, DmList modifiers = null)
    {
        if (!isshade(user) && !isconstruct(user))
            return null;
        if (HAS_TRAIT(user, TRAIT_ANGELIC))
        {
            to_chat(user, span_warning(I18n.T("You purge the rune!")));
            qdel(this);
        }
        else if (Dm.truthy(construct_invoke) || !Dm.truthy(IS_CULTIST(user))) //if you're not a cult construct we want the normal fail message
            await attack_hand(user);
        else
            to_chat(user, span_warning(I18n.T("You are unable to invoke the rune!")));
        return null;
    }

    // for talisman of revealing/hiding
    // tg: code/modules/antagonists/cult/runes.dm:125
    public virtual void conceal()
    {
        visible_message(span_danger(I18n.T("[] fades away.", this)));
        SetInvisibility(INVISIBILITY_OBSERVER, id: GetType());
        alpha = 100; //To help ghosts distinguish hidden runes
    }

    // for talisman of revealing/hiding
    // tg: code/modules/antagonists/cult/runes.dm:131
    public virtual void reveal()
    {
        RemoveInvisibility(GetType());
        visible_message(span_danger(I18n.T("[] suddenly appears!", this)));
        alpha = Dm.initial(GetType(), (obj_effect_rune p) => p.alpha);
    }

    // can_invoke() is called when a cultist activates the rune with an empty hand. If there are multiple cultists, this rune determines
    // if the required amount is nearby.
    // tg: code/modules/antagonists/cult/runes.dm:147
    public virtual DmList can_invoke(mob_living user = null)
    {
        //This proc determines if the rune can be invoked at the time. If there are multiple required cultists, it will find all nearby cultists.
        DmList invokers = Dm.list(); //people eligible to invoke the rune
        if (user != null)
            Dm.append(ref invokers, user);
        if (req_cultists > 1 || this is obj_effect_rune_convert)
        {
            foreach (mob_living cultist in Dm.each<mob_living>(range(1, this)))
            {
                if (!Dm.truthy(IS_CULTIST(cultist)))
                    continue;
                var cultist_datum = Dm.locate_type(typeof(datum_antagonist_cult), cultist.mind.antag_datums) as datum_antagonist_cult;
                if (!Dm.truthy(cultist_datum.check_invoke_validity())) //We can assume there's a datum here since we can't get past the previous check otherwise.
                    continue;
                if (cultist == user)
                    continue;
                if (!Dm.truthy(cultist.can_speak__proc(allow_mimes: TRUE)))
                    continue;
                if (IS_UNCONSCIOUS_OR_CRIT(cultist))
                    continue;
                Dm.append(ref invokers, cultist);
            }
        }

        return invokers;
    }

    // invoke() is the rune's actual effects.
    // tg: code/modules/antagonists/cult/runes.dm:168
    public virtual async DmTask invoke(DmList invokers = null)
    {
        //This proc contains the effects of the rune as well as things that happen afterwards. If you want it to spawn an object and then delete itself, have both here.
        foreach (atom invoker in Dm.each<atom>(invokers))
        {
            if (invoker is obj_item_toy_plush_narplush)
            {
                invoker.visible_message(span_cult_italic(I18n.T("[] squeaks_loudly!", this)));
                continue;
            }
            if (!isliving(invoker))
                continue;
            var living_invoker = invoker as mob_living;
            if (Dm.truthy(invocation))
                await living_invoker.say(invocation, language: typeof(datum_language_common), ignore_spam: TRUE, forced: "cult invocation");
            if (Dm.truthy(invoke_damage))
            {
                await living_invoker.apply_damage(invoke_damage, BRUTE);
                to_chat(living_invoker, span_cult_italic(I18n.T("[] saps your strength!", this)));
            }
        }

        Waiting.Detach(do_invoke_glow());
    }

    // tg: code/modules/antagonists/cult/runes.dm:184
    public virtual async DmTask do_invoke_glow()
    {
        animate(this, Dm.named("transform", Dm.mul(Dm.matrix(), 2)), Dm.named("alpha", 0), Dm.named("time", 5), Dm.named("flags", ANIMATION_END_NOW)); //fade out
        await Dm.sleep(0.5f * SECONDS);
        animate(this, Dm.named("transform", Dm.matrix()), Dm.named("alpha", 255), Dm.named("time", 0), Dm.named("flags", ANIMATION_END_NOW));
    }

    // fail_invoke() is called when the rune fails, via not enough people around or otherwise. Typically this just has a generic 'fizzle' effect.
    // tg: code/modules/antagonists/cult/runes.dm:190
    public virtual async DmTask fail_invoke()
    {
        //This proc contains the effects of a rune if it is not invoked correctly, through either invalid wording or not enough cultists. By default, it's just a basic fizzle.
        visible_message(span_warning(I18n.T("The markings pulse with a small flash of red light, then fall dark.")));
        object oldcolor = color;
        color = rgb(255, 0, 0);
        animate(this, Dm.named("color", oldcolor), Dm.named("time", 5));
        _addtimer(Dm.@new<datum_callback>(this, nameof(update_atom_colour)), 0.5f * SECONDS, file: "code/modules/antagonists/cult/runes.dm", line: 195);
        await DmTask.CompletedTask;
    }
}

//Malformed Rune: This forms if a rune is not drawn correctly. Invoking it does nothing but hurt the user.
// tg: code/modules/antagonists/cult/runes.dm:200
public partial class obj_effect_rune_malformed : obj_effect_rune
{
    // tg: code/modules/antagonists/cult/runes.dm:207
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (!Dm.truthy(randomized))
            return dot;
        icon_state = Dm.text("[]", rand(1, 7));
        color = rgb(rand(0, 255), rand(0, 255), rand(0, 255));
        return dot;
    }

    // tg: code/modules/antagonists/cult/runes.dm:214
    public override async DmTask invoke(DmList invokers = null)
    {
        await base.invoke(invokers);
        qdel(this);
    }
}

// tg: code/modules/antagonists/cult/runes.dm:219
public partial class obj_effect_rune_malformed_norandom : obj_effect_rune_malformed { }

//Rite of Offering: Converts or sacrifices a target.
// tg: code/modules/antagonists/cult/runes.dm:223
public partial class obj_effect_rune_convert : obj_effect_rune
{
    // tg: code/modules/antagonists/cult/runes.dm:234
    public override async DmTask do_invoke_glow()
    {
        await DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/cult/runes.dm:237
    public override async DmTask invoke(DmList invokers = null)
    {
        if (Dm.truthy(rune_in_use))
            return;

        DmList myriad_targets = Dm.list();
        foreach (mob_living non_cultist in Dm.each<mob_living>(loc.contents))
        {
            if (!Dm.truthy(IS_CULTIST(non_cultist)))
                Dm.append(ref myriad_targets, non_cultist);
        }

        if (myriad_targets.len == 0 && !Dm.truthy(await try_sacrifice_item()))
        {
            await fail_invoke();
            return;
        }

        rune_in_use = TRUE;
        visible_message(span_warning(I18n.T("[] pulses blood red!", this)));
        color = RUNE_COLOR_DARKRED;

        if (myriad_targets.len > 0)
        {
            var new_convertee = pick(myriad_targets) as mob_living;
            var first_invoker = invokers[1] as mob_living;
            var first_invoker_datum = first_invoker.mind.has_antag_datum(typeof(datum_antagonist_cult)) as datum_antagonist_cult;
            var cult_team = first_invoker_datum.get_team() as datum_team_cult;

            object is_convertable = is_convertable_to_cult(new_convertee, cult_team);
            if (!Dm.eq(new_convertee.stat, DEAD) && Dm.truthy(is_convertable))
            {
                invocation = "Mah'weyh pleggh at e'ntrath!";
                await base.invoke(invokers);
                await do_convert(new_convertee, invokers, cult_team);
            }
            else
            {
                invocation = "Barhah hra zar'garis!";
                await base.invoke(invokers);
                await do_sacrifice(new_convertee, invokers, cult_team);
            }

            await cult_team.check_size(); // Triggers the eye glow or aura effects if the cult has grown large enough relative to the crew
        }
        else
            Waiting.Detach(do_invoke_glow());

        animate(this, Dm.named("color", Dm.initial(GetType(), (obj_effect_rune_convert p) => p.color)), Dm.named("time", 0.5f * SECONDS));
        _addtimer(Dm.@new<datum_callback>(this, nameof(update_atom_colour)), 0.5f * SECONDS, file: "code/modules/antagonists/cult/runes.dm", line: 282);
        rune_in_use = FALSE;
        await base.invoke(invokers);
    }

    // tg: code/modules/antagonists/cult/runes.dm:286
    public virtual async DmTask<object> do_convert(mob_living convertee = null, DmList invokers = null, datum_team_cult cult_team = null)
    {
        if (convertee.mind == null)
            throw Dm.CRASH(assertion_message("code/modules/antagonists/cult/runes.dm", 287, "convertee.mind"), "code/modules/antagonists/cult/runes.dm", 287);

        if (invokers.len < 2)
        {
            foreach (object invoker in Dm.each(invokers))
                to_chat(invoker, span_warning(I18n.T("You need at least two invokers to convert []!", convertee)));
            return FALSE;
        }

        if (Dm.truthy(convertee.can_block_magic(MAGIC_RESISTANCE | MAGIC_RESISTANCE_HOLY, charge_cost: 0))) //No charge_cost because it can be spammed
        {
            foreach (object invoker in Dm.each(invokers))
                to_chat(invoker, span_warning(I18n.T("Something is shielding []'s mind!", convertee)));
            return FALSE;
        }

        float brutedamage = Dm.num(convertee.get_brute_loss());
        float burndamage = Dm.num(convertee.get_fire_loss());
        if (brutedamage != 0 || burndamage != 0)
        {
            await convertee.adjust_brute_loss(-(brutedamage * 0.75f));
            await convertee.adjust_fire_loss(-(burndamage * 0.75f));
        }

        convertee.visible_message(
            span_warning(Dm.text("[] writhes in pain []!", convertee, (brutedamage != 0 || burndamage != 0)
                ? Dm.text("even as [] wounds heal and close", convertee.p_their())
                : Dm.text("as the markings below [] glow a bloody red", convertee.p_them()))),
            span_cult_large("<i>AAAAAAAAAAAAAA-</i>"));

        // We're not guaranteed to be a human but we'll cast here since we use it in a few branches
        var human_convertee = convertee as mob_living_carbon_human;

        if (human_convertee != null) //remove the slurring/stuttering/silence before the april fools punch line reference
        {
            await human_convertee.uncuff();
            human_convertee.remove_status_effect(typeof(datum_status_effect_silenced));
            human_convertee.remove_status_effect(typeof(datum_status_effect_speech_slurring_cult));
            human_convertee.remove_status_effect(typeof(datum_status_effect_speech_stutter));
        }

        if (Dm.truthy(check_holidays(APRIL_FOOLS)) && prob(10))
        {
            await convertee.Paralyze(10 * SECONDS);
            await convertee.say("You son of a bitch! I'm in.", forced: "That son of a bitch! They're in. (April Fools)");
        }
        else
        {
            await convertee.Unconscious(10 * SECONDS);
        }

        Dm.@new<obj_item_melee_cultblade_dagger>(get_turf(this));
        await convertee.mind.add_antag_datum(typeof(datum_antagonist_cult), cult_team);

        to_chat(convertee, span_cult_bold_italic(I18n.T("Your blood pulses. Your head throbs. The world goes red. All at once you are aware of a horrible, horrible, truth. The veil of reality has been ripped away and something evil takes root.")));
        to_chat(convertee, span_cult_bold_italic(I18n.T("Assist your new compatriots in their dark dealings. Your goal is theirs, and theirs is yours. You serve the Geometer above all else. Bring it back.")));

        if (isshade(convertee))
        {
            convertee.icon_state = "shade_cult";
            convertee.name = Dm.str(convertee.real_name);
        }
        return TRUE;
    }

    // tg: code/modules/antagonists/cult/runes.dm:334
    public virtual async DmTask<object> do_sacrifice(mob_living sacrificial = null, DmList invokers = null, datum_team_cult cult_team = null)
    {
        bool target_sac = false;
        if (((((ishuman(sacrificial) || iscyborg(sacrificial)) && !Dm.eq(sacrificial.stat, DEAD)) || Dm.truthy(cult_team.is_sacrifice_target(sacrificial.mind))) && invokers.len < 3))
        {
            foreach (object invoker in Dm.each(invokers))
                to_chat(invoker, span_cult_italic(I18n.T("[] is too greatly linked to the world! You need three acolytes!", sacrificial)));
            return FALSE;
        }

        if (sacrificial.mind != null)
        {
            LAZYADD(ref GLOB.sacrificed, WEAKREF(sacrificial.mind));
            foreach (datum_objective_sacrifice sac_objective in Dm.each<datum_objective_sacrifice>(cult_team.objectives))
            {
                if (sac_objective.target == sacrificial.mind)
                {
                    sac_objective.sacced = TRUE;
                    sac_objective.clear_sacrifice();
                    sac_objective.update_explanation_text();
                    target_sac = true;
                }
            }
        }
        else
            LAZYADD(ref GLOB.sacrificed, WEAKREF(sacrificial));

        Dm.@new<obj_effect_temp_visual_cult_sac>(loc);

        float signal_result = Dm.num(SEND_SIGNAL(sacrificial, Dm.list(sacrificial, COMSIG_LIVING_CULT_SACRIFICED, invokers, cult_team)));

        bool do_message = true;
        if (Dm.truthy(Dm.bitand(signal_result, SILENCE_SACRIFICE_MESSAGE)))
            do_message = false;
        if (Dm.truthy(Dm.bitand(signal_result, SILENCE_NONTARGET_SACRIFICE_MESSAGE)) && !target_sac)
            do_message = false;

        if (do_message)
        {
            foreach (object invoker in Dm.each(invokers))
            {
                if (target_sac)
                {
                    to_chat(invoker, span_cult_large(I18n.T("\"Yes! This is the one I desire! You have done well.\"")));
                    continue;
                }
                if (ishuman(sacrificial) || iscyborg(sacrificial))
                    to_chat(invoker, span_cult_large(I18n.T("\"I accept this sacrifice.\"")));
                else
                    to_chat(invoker, span_cult_large(I18n.T("\"I accept this meager sacrifice.\"")));
            }
        }

        // post-message
        if (Dm.truthy(Dm.bitand(signal_result, STOP_SACRIFICE)))
            return FALSE;

        if (iscyborg(sacrificial))
        {
            object construct_class = await show_radial_menu(invokers[1] as mob, sacrificial, GLOB.construct_radial_images, require_near: TRUE, tooltips: TRUE);
            if (QDELETED(sacrificial) || !Dm.truthy(construct_class))
                return FALSE;
            sacrificial.grab_ghost();
            await make_new_construct_from_class(construct_class, THEME_CULT, sacrificial, invokers[1] as mob);
            var sacriborg = sacrificial as mob_living_silicon_robot;
            sacrificial.log_message("was sacrificed as a cyborg.", LOG_GAME);
            sacriborg.mmi = null;
            qdel(sacrificial);
            return TRUE;
        }
        if (sacrificial != null && Dm.truthy(Dm.bitand(signal_result, DUST_SACRIFICE))) // No soulstone when dusted
        {
            playsound(sacrificial, "sound/effects/magic/teleport_diss.ogg", 100, TRUE);
            sacrificial.investigate_log("has been sacrificially dusted by the cult.", INVESTIGATE_DEATHS);
            await sacrificial.dust(TRUE, FALSE, TRUE);
        }
        else if (sacrificial != null)
        {
            var stone = Dm.@new<obj_item_soulstone>(loc);
            if (sacrificial.mind != null && !HAS_TRAIT(sacrificial, TRAIT_SUICIDED))
                await stone.capture_soul(sacrificial, invokers[1] as mob, forced: TRUE);
            playsound(sacrificial, "sound/effects/magic/disintegrate.ogg", 100, TRUE);
            sacrificial.investigate_log("has been sacrificially gibbed by the cult.", INVESTIGATE_DEATHS);
            await sacrificial.gib(DROP_ALL_REMAINS);
        }

        await try_sacrifice_item(); // after sharding and gibbing, which potentially dropped a sacrificable item

        return TRUE;
    }

    /// Tries to convert a valid item over the rune to something else
    // tg: code/modules/antagonists/cult/runes.dm:380
    public virtual async DmTask<object> try_sacrifice_item()
    {
        foreach (obj_item checked_item in Dm.each<obj_item>(loc.contents))
        {
            if (Dm.truthy(checked_item.anchored) || Dm.truthy(Dm.bitand(checked_item.resistance_flags, INDESTRUCTIBLE)))
                continue;

            if (Dm.truthy(Dm.bitand(SEND_SIGNAL(checked_item, Dm.list(checked_item, COMSIG_ITEM_CULT_SACRIFICE, this)), COMPONENT_SACRIFICE_SUCCESSFUL)))
                return TRUE;
        }

        await DmTask.CompletedTask;
        return FALSE;
    }

    /// Does an animation of a sacrificable item transforming into something else
    // tg: code/modules/antagonists/cult/runes.dm:390
    public virtual void animate_convert_item(obj_item old_item = null, Type new_movable_typepath = null)
    {
        playsound(this, "sound/effects/magic.ogg", 33, vary: TRUE, extrarange: SILENCED_SOUND_EXTRARANGE, frequency: 0.66f);
        old_item.anchored = TRUE;
        old_item.Shake();
        animate(old_item, Dm.named("alpha", 0), Dm.named("transform", (Dm.matrix(old_item.transform)).Scale(0.01f, 0.01f)), Dm.named("time", 2 * SECONDS), Dm.named("easing", BOUNCE_EASING), Dm.named("flags", ANIMATION_PARALLEL));
        _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), old_item), 2 * SECONDS, file: "code/modules/antagonists/cult/runes.dm", line: 396); // QDEL_IN

        var new_movable = Dm.@new(new_movable_typepath, loc) as atom_movable;
        var matrix_on_spawn = Dm.matrix(new_movable.transform);
        new_movable.name = Dm.text("converted []", new_movable.name);
        new_movable.anchored = TRUE;
        new_movable.alpha = 0;
        new_movable.transform = (Dm.matrix(new_movable.transform)).Scale(0.01f, 0.01f);
        new_movable.Shake();
        animate(new_movable, Dm.named("alpha", 255), Dm.named("transform", matrix_on_spawn), Dm.named("time", 2 * SECONDS), Dm.named("easing", BOUNCE_EASING), Dm.named("flags", ANIMATION_PARALLEL));
        _addtimer(Dm.@new<datum_callback>(new_movable, nameof(atom_movable.set_anchored), FALSE), 2 * SECONDS, file: "code/modules/antagonists/cult/runes.dm", line: 406); // VARSET_CALLBACK(new_movable, anchored, FALSE)
    }
}

// tg: code/modules/antagonists/cult/runes.dm:408
public partial class obj_effect_rune_empower : obj_effect_rune
{
    // tg: code/modules/antagonists/cult/runes.dm:417
    public override async DmTask invoke(DmList invokers = null)
    {
        await base.invoke(invokers);
        var user = invokers[1] as mob_living; //the first invoker is always the user
        foreach (datum_action_innate_cult_blood_magic BM in Dm.each<datum_action_innate_cult_blood_magic>(user.actions))
            await BM.Activate();
    }
}

// tg: code/modules/antagonists/cult/runes.dm:423
public partial class obj_effect_rune_teleport : obj_effect_rune
{
    // tg: code/modules/antagonists/cult/runes.dm:439
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        object set_keyword = Dm.arg(__extra, 0);
        var A = get_area(this);
        string locname = Dm.initial(A.GetType(), (area p) => p.name) as string;
        listkey = Dm.truthy(set_keyword) ? Dm.text("[] []", set_keyword, locname) : Dm.text("[]", locname);
        LAZYADD(ref GLOB.teleport_runes, this);
        return dot;
    }

    // tg: code/modules/antagonists/cult/runes.dm:447
    public override object Destroy(float? force = null)
    {
        LAZYREMOVE(ref GLOB.teleport_runes, this);
        if (inner_portal != null)
        {
            qdel(inner_portal);
            inner_portal = null;
        }
        if (outer_portal != null)
        {
            qdel(outer_portal);
            outer_portal = null;
        }
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/cult/runes.dm:456
    public override async DmTask invoke(DmList invokers = null)
    {
        var user = invokers[1] as mob_living; //the first invoker is always the user
        DmList potential_runes = Dm.list();
        DmList teleportnames = Dm.list();
        foreach (obj_effect_rune_teleport teleport_rune in Dm.each<obj_effect_rune_teleport>(GLOB.teleport_runes))
        {
            if (teleport_rune != this && !Dm.truthy(is_away_level(teleport_rune.z)))
                potential_runes[avoid_assoc_duplicate_keys(teleport_rune.listkey, teleportnames)] = teleport_rune;
        }

        if (potential_runes.len == 0)
        {
            to_chat(user, span_warning(I18n.T("There are no valid runes to teleport to!")));
            log_game(Dm.text("Teleport rune activated by [] at [] failed - no other teleport runes.", user, COORD(this)));
            await fail_invoke();
            return;
        }

        var T = get_turf(this);
        if (Dm.truthy(is_away_level(T.z)))
        {
            to_chat(user, span_cult_italic(I18n.T("You are not in the right dimension!")));
            log_game(Dm.text("Teleport rune activated by [] at [] failed - [] is in away mission.", user, COORD(this), user));
            await fail_invoke();
            return;
        }

        object input_rune_key = await tgui_input_list(user, "Rune to teleport to", "Teleportation Target", potential_runes); //we know what key they picked
        if (input_rune_key == null)
            return;
        if (potential_runes[input_rune_key] == null)
        {
            await fail_invoke();
            return;
        }
        var actual_selected_rune = potential_runes[input_rune_key] as obj_effect_rune_teleport; //what rune does that key correspond to?
        if (!Dm.truthy(await Adjacent(user)) || QDELETED(this) || Dm.truthy(user.incapacitated) || actual_selected_rune == null)
        {
            await fail_invoke();
            return;
        }

        var target = get_turf(actual_selected_rune);
        if (Dm.truthy(await target.is_blocked_turf(TRUE)))
        {
            to_chat(user, span_warning(I18n.T("The target rune is blocked. Attempting to teleport to it would be massively unwise.")));
            log_game(Dm.text("Teleport rune activated by [] at [] failed - destination blocked.", user, COORD(this)));
            await fail_invoke();
            return;
        }
        bool movedsomething = false;
        bool moveuserlater = false;
        bool movesuccess = false;
        foreach (atom_movable A in Dm.each<atom_movable>(T.contents))
        {
            if (A is obj_effect_dummy_phased_mob)
                continue;
            if (ismob(A))
            {
                if (!isliving(A)) //Let's not teleport ghosts and AI eyes.
                    continue;
                if (ishuman(A))
                {
                    Dm.@new<obj_effect_temp_visual_dir_setting_cult_phase_out>(T, A.dir);
                    Dm.@new<obj_effect_temp_visual_dir_setting_cult_phase>(target, A.dir);
                }
            }
            if (A == user)
            {
                moveuserlater = true;
                movedsomething = true;
                continue;
            }
            if (!Dm.truthy(A.anchored))
            {
                movedsomething = true;
                if (Dm.truthy(await do_teleport(A, target, channel: TELEPORT_CHANNEL_CULT)))
                    movesuccess = true;
            }
        }
        if (movedsomething)
        {
            await base.invoke(invokers);
            playsound(this, SFX_PORTAL_ENTER, 50, TRUE);
            playsound(target, SFX_PORTAL_ENTER, 50, TRUE);
            if (moveuserlater)
            {
                if (Dm.truthy(await do_teleport(user, target, channel: TELEPORT_CHANNEL_CULT)))
                    movesuccess = true;
            }
            if (movesuccess)
            {
                visible_message(span_warning(I18n.T("There is a sharp crack of inrushing air, and everything above the rune disappears!")), null, "<i>You hear a sharp crack.</i>");
                to_chat(user, span_cult(Dm.text("You[].", moveuserlater ? "r vision blurs, and you suddenly appear somewhere else" : " send everything above the rune away")));
            }
            else
                to_chat(user, span_cult(Dm.text("You[].", moveuserlater ? "r vision blurs briefly, but nothing happens" : " try send everything above the rune away, but the teleportation fails")));
            if (Dm.truthy(is_mining_level(z)) && !Dm.truthy(is_mining_level(target.z))) //No effect if you stay on lavaland
                await actual_selected_rune.handle_portal("lava");
            else
            {
                var A = get_area(T);
                if (Dm.eq(Dm.initial(A.GetType(), (area p) => p.name), "Space"))
                    await actual_selected_rune.handle_portal("space", T);
            }
            if (movesuccess)
                target.visible_message(span_warning(I18n.T("There is a boom of outrushing air as something appears above the rune!")), null, "<i>You hear a boom.</i>");
        }
        else
            await fail_invoke();
    }

    // tg: code/modules/antagonists/cult/runes.dm:540
    public virtual async DmTask handle_portal(object portal_type = null, turf origin = null)
    {
        var T = get_turf(this);
        close_portal(); // To avoid stacking descriptions/animations
        playsound(T, SFX_PORTAL_CREATED, 100, TRUE, 14);
        inner_portal = Dm.@new<obj_effect_temp_visual_cult_portal>(T);
        if (Dm.eq(portal_type, "space"))
        {
            set_light_color(color);
            desc += Dm.text("<br><b>A tear in reality reveals a black void interspersed with dots of light... something recently teleported here from space.<br><u>The void feels like it's trying to pull you to the []!</u></b>", dir2text(get_dir(T, origin)));
        }
        else
        {
            inner_portal.icon_state = "lava";
            set_light_color(LIGHT_COLOR_FIRE);
            desc += "<br><b>A tear in reality reveals a coursing river of lava... something recently teleported here from the Lavaland Mines!</b>";
        }
        outer_portal = Dm.@new<obj_effect_temp_visual_cult_rune_spawn_rune2>(T, 600, color);
        set_light_range(4);
        update_light();
        _addtimer(Dm.@new<datum_callback>(this, nameof(close_portal)), 600, TIMER_UNIQUE, file: "code/modules/antagonists/cult/runes.dm", line: 556);
    }

    // tg: code/modules/antagonists/cult/runes.dm:558
    public virtual void close_portal()
    {
        if (inner_portal != null)
        {
            qdel(inner_portal);
            inner_portal = null;
        }
        if (outer_portal != null)
        {
            qdel(outer_portal);
            outer_portal = null;
        }
        desc = Dm.initial(GetType(), (obj_effect_rune_teleport p) => p.desc) as string;
        set_light_range(0);
        update_light();
    }
}

//Ritual of Dimensional Rending: Calls forth the avatar of Nar'Sie upon the station.
// tg: code/modules/antagonists/cult/runes.dm:568
public partial class obj_effect_rune_narsie : obj_effect_rune
{
    // tg: code/modules/antagonists/cult/runes.dm:589
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.Detach(SSpoints_of_interest.make_point_of_interest(this));
        return dot;
    }

    // can't hide this, and you wouldn't want to
    // tg: code/modules/antagonists/cult/runes.dm:593
    public override void conceal()
    {
    }

    // tg: code/modules/antagonists/cult/runes.dm:663
    public override async DmTask invoke(DmList invokers = null)
    {
        if (Dm.truthy(used))
            return;
        if (!Dm.truthy(is_station_level(z)))
            return;
        var user = invokers[1] as mob_living;
        var user_antag = user.mind.has_antag_datum(typeof(datum_antagonist_cult), TRUE) as datum_antagonist_cult;
        var summon_objective = Dm.locate<datum_objective_eldergod>(user_antag.cult_team.objectives);
        var place = get_area(this);
        if (!Dm.@in(place, summon_objective.summon_spots))
        {
            to_chat(user, span_cult_large(I18n.T("The Geometer can only be summoned where the veil is weak - in []!", english_list(summon_objective.summon_spots))));
            return;
        }
        if (Dm.locate<obj_narsie>(SSpoints_of_interest.narsies) != null)
        {
            foreach (object invoker in Dm.each(invokers))
                to_chat(invoker, span_warning(I18n.T("Nar'Sie is already on this plane!")));
            log_game(Dm.text("Nar'Sie rune activated by [] at [] failed - already summoned.", user, COORD(this)));
            return;
        }

        //BEGIN THE SUMMONING
        used = TRUE;
        var cult_team = user_antag.cult_team;
        if (Dm.truthy(cult_team.narsie_summoned))
        {
            foreach (datum_mind cultist_mind in Dm.each<datum_mind>(cult_team.members))
            {
                var cultist_mob = cultist_mind.current as mob_living;
                cultist_mob.client?.give_award(typeof(datum_award_achievement_misc_narsupreme), cultist_mob);
            }
        }

        cult_team.narsie_summoned = TRUE;
        await base.invoke(invokers);
        sound_to_playing_players(Dm.resource("sound/effects/dimensional_rend.ogg"));
        var rune_turf = get_turf(this);
        foreach (datum_mind cult_mind in Dm.each<datum_mind>(cult_team.members))
            Dm.append(ref cult_team.true_cultists, cult_mind);
        await Dm.sleep(4 * SECONDS);
        if (this != null)
            color = RUNE_COLOR_RED;

        var harbinger = Dm.@new<obj_narsie>(rune_turf); //Causes Nar'Sie to spawn even if the rune has been removed
        await harbinger.start_ending_the_round();
    }
}

//Rite of Resurrection: Requires a dead or inactive cultist. When reviving the dead, you can only perform one revival for every three sacrifices your cult has carried out.
// tg: code/modules/antagonists/cult/runes.dm:696
public partial class obj_effect_rune_raise_dead : obj_effect_rune
{
    // tg: code/modules/antagonists/cult/runes.dm:704
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        DmList dot = await base.examine(user, __extra) as DmList;
        if (Dm.truthy(IS_CULTIST(user)) || Dm.eq(user.stat, DEAD))
            Dm.append(ref dot, Dm.text("<b>Sacrifices unrewarded:</b> []", (GLOB.sacrificed?.len ?? 0) - GLOB.sacrifices_used));
        return dot;
    }

    // tg: code/modules/antagonists/cult/runes.dm:709
    public override async DmTask invoke(DmList invokers = null)
    {
        if (Dm.truthy(rune_in_use))
            return;
        rune_in_use = TRUE;
        mob_living mob_to_revive;
        DmList potential_revive_mobs = Dm.list();
        var user = invokers[1] as mob_living;

        foreach (mob_living target in Dm.each<mob_living>(loc.contents))
        {
            if (Dm.truthy(IS_CULTIST(target)) && (Dm.eq(target.stat, DEAD) || target.client == null || Dm.truthy(target.client.is_afk())))
                Dm.append(ref potential_revive_mobs, target);
        }

        if (potential_revive_mobs.len == 0)
        {
            to_chat(user, span_cult_italic(I18n.T("There are no dead cultists on the rune!")));
            log_game(Dm.text("Raise Dead rune activated by [] at [] failed - no cultists to revive.", user, COORD(this)));
            await fail_invoke();
            return;
        }

        if (potential_revive_mobs.len > 1 && user.mind != null)
        {
            mob_to_revive = await tgui_input_list(user, "Cultist to revive", "Revive Cultist", potential_revive_mobs) as mob_living;
            if (mob_to_revive == null)
                return;
        }
        else
            mob_to_revive = potential_revive_mobs[1] as mob_living;

        if (QDELETED(this) || !await validness_checks(mob_to_revive, user))
        {
            await fail_invoke();
            return;
        }

        invocation = Dm.eq(user.name, "Herbert West") ? "To life, to life, I bring them!" : Dm.initial(GetType(), (obj_effect_rune_raise_dead p) => p.invocation);

        if (Dm.eq(mob_to_revive.stat, DEAD))
        {
            float diff = (GLOB.sacrificed?.len ?? 0) - SOULS_TO_REVIVE - GLOB.sacrifices_used;
            if (diff < 0)
            {
                to_chat(user, span_warning(I18n.T("Your cult must carry out [] more sacrifice[] before it can revive another cultist!", abs(diff), diff == -1 ? "" : "s")));
                await fail_invoke();
                return;
            }
            GLOB.sacrifices_used += SOULS_TO_REVIVE;
            await mob_to_revive.revive(ADMIN_HEAL_ALL); //This does remove traits and such, but the rune might actually see some use because of it! //Why did you think this was a good idea
        }

        if (mob_to_revive.client == null || Dm.truthy(mob_to_revive.client.is_afk()))
        {
            var chosen_one = await SSpolling.poll_ghosts_for_target(Dm.text("Do you want to play as [], an []?", span_danger(Dm.str(mob_to_revive.real_name)), span_notice("inactive blood cultist")), check_jobban: ROLE_CULTIST, role: ROLE_CULTIST, poll_time: 5 * SECONDS, checked_target: mob_to_revive, alert_pic: mob_to_revive, role_name_text: "inactive cultist") as mob;
            if (chosen_one != null)
            {
                to_chat(mob_to_revive.mind, "Your physical form has been taken over by another soul due to your inactivity! Ahelp if you wish to regain your form.");
                message_admins(Dm.text("[] has taken control of ([]) to replace an AFK player.", key_name_admin(chosen_one), key_name_admin(mob_to_revive)));
                mob_to_revive.ghostize(FALSE);
                mob_to_revive.PossessByPlayer(chosen_one.key);
            }
            else
            {
                await fail_invoke();
                return;
            }
        }
        Dm.output_to(mob_to_revive, sound(Dm.resource("sound/music/antag/bloodcult/bloodcult_gain.ogg"))); // SEND_SOUND
        to_chat(mob_to_revive, span_cult_large(I18n.T("\"PASNAR SAVRAE YAM'TOTH. Arise.\"")));
        mob_to_revive.visible_message(span_warning(I18n.T("[] draws in a huge breath, red light shining from [] eyes.", mob_to_revive, mob_to_revive.p_their())),
            span_cult_large(I18n.T("You awaken suddenly from the void. You're alive!")));
        rune_in_use = FALSE;
        await base.invoke(invokers);
    }

    // tg: code/modules/antagonists/cult/runes.dm:763
    public virtual async DmTask<bool> validness_checks(mob_living target_mob = null, mob_living user = null)
    {
        if (QDELETED(user))
            return false;
        if (!Dm.truthy(await Adjacent(user)) || Dm.truthy(user.incapacitated))
            return false;
        if (QDELETED(target_mob))
            return false;
        if (!Dm.@in(target_mob, loc.contents))
        {
            to_chat(user, span_cult_italic(I18n.T("The cultist to revive has been moved!")));
            log_game(Dm.text("Raise Dead rune activated by [] at [] failed - revival target moved.", user, COORD(this)));
            return false;
        }
        return true;
    }

    // tg: code/modules/antagonists/cult/runes.dm:775
    public override async DmTask fail_invoke()
    {
        await base.fail_invoke();
        rune_in_use = FALSE;
        foreach (mob_living cultist in Dm.each<mob_living>(loc.contents))
        {
            if (Dm.truthy(IS_CULTIST(cultist)) && Dm.eq(cultist.stat, DEAD))
                cultist.visible_message(span_warning(I18n.T("[] twitches.", cultist)));
        }
    }
}

//Rite of the Corporeal Shield: When invoked, becomes solid and cannot be passed. Invoke again to undo.
// tg: code/modules/antagonists/cult/runes.dm:783
public partial class obj_effect_rune_wall : obj_effect_rune
{
    // tg: code/modules/antagonists/cult/runes.dm:793
    public override object Destroy(float? force = null)
    {
        if (barrier != null)
        {
            if (!QDELING(barrier))
                qdel(barrier);
            barrier = null;
        }
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/cult/runes.dm:801
    public override async DmTask invoke(DmList invokers = null)
    {
        var user = invokers[1] as mob_living;
        await base.invoke(invokers);
        if (barrier == null)
        {
            barrier = Dm.@new<obj_structure_emergency_shield_cult_barrier>(loc);
            barrier.parent_rune = this;
        }
        barrier.Toggle();
        if (iscarbon(user))
        {
            var C = user as mob_living_carbon;
            await C.apply_damage(2, BRUTE, pick(GLOB.arm_zones));
        }
    }
}

//Rite of Joined Souls: Summons a single cultist.
// tg: code/modules/antagonists/cult/runes.dm:814
public partial class obj_effect_rune_summon : obj_effect_rune
{
    // tg: code/modules/antagonists/cult/runes.dm:824
    public override async DmTask invoke(DmList invokers = null)
    {
        var user = invokers[1] as mob_living;
        DmList cultists = Dm.list();
        foreach (datum_mind M in Dm.each<datum_mind>(get_antag_minds(typeof(datum_antagonist_cult))))
        {
            if (!Dm.@in(M.current, invokers) && M.current != null && !Dm.eq(M.current.stat, DEAD))
                Dm.combine(ref cultists, M.current);
        }
        if (cultists.len <= 1)
        {
            to_chat(user, span_warning(I18n.T("There are no cultists to summon!")));
            await fail_invoke();
            return;
        }
        var cultist_to_summon = await tgui_input_list(user, Dm.text("Who do you wish to call to []?", this), "Followers of the Geometer", cultists) as mob_living;
        string fail_logmsg = Dm.text("Summon Cultist rune activated by [] at [] failed - ", user, COORD(this));
        if (!Dm.truthy(await Adjacent(user)) || this == null || QDELETED(this) || Dm.truthy(user.incapacitated))
            return;
        if (cultist_to_summon == null)
        {
            to_chat(user, span_cult_italic(I18n.T("You require a summoning target!")));
            fail_logmsg += "no target.";
            log_game(fail_logmsg);
            await fail_invoke();
            return;
        }
        if (Dm.eq(cultist_to_summon.stat, DEAD))
        {
            to_chat(user, span_cult_italic(I18n.T("[] has died!", cultist_to_summon)));
            fail_logmsg += "target died.";
            log_game(fail_logmsg);
            await fail_invoke();
            return;
        }
        if (cultist_to_summon.pulledby != null || cultist_to_summon.buckled != null)
        {
            to_chat(user, span_cult_italic(I18n.T("[] is being held in place!", cultist_to_summon)));
            fail_logmsg += "target restrained.";
            log_game(fail_logmsg);
            await fail_invoke();
            return;
        }
        if (!Dm.truthy(IS_CULTIST(cultist_to_summon)))
        {
            to_chat(user, span_cult_italic(I18n.T("[] is not a follower of the Geometer!", cultist_to_summon)));
            fail_logmsg += "target deconverted.";
            log_game(fail_logmsg);
            await fail_invoke();
            return;
        }
        if (Dm.truthy(is_away_level(cultist_to_summon.z)))
        {
            to_chat(user, span_cult_italic(I18n.T("[] is not in our dimension!", cultist_to_summon)));
            fail_logmsg += "target is in away mission.";
            log_game(fail_logmsg);
            await fail_invoke();
            return;
        }
        cultist_to_summon.visible_message(span_warning(I18n.T("[] suddenly disappears in a flash of red light!", cultist_to_summon)),
            span_cult_italic(I18n.T("<b>Overwhelming vertigo consumes you as you are hurled through the air!</b>")));
        await base.invoke(invokers);
        visible_message(span_warning(I18n.T("A foggy shape materializes atop [] and solidifies into []!", this, cultist_to_summon)));
        var old_turf = get_turf(cultist_to_summon);
        if (!Dm.truthy(await do_teleport(cultist_to_summon, get_turf(this))))
        {
            to_chat(user, span_warning(I18n.T("The summoning has completely failed for []!", cultist_to_summon)));
            fail_logmsg += "target failed criteria to teleport."; //catch-all term, just means they failed do_teleport somehow. The most common reasons why someone should fail to be summoned already have verbose messages.
            log_game(fail_logmsg);
            await fail_invoke();
            return;
        }
        playsound(this, SFX_PORTAL_ENTER, 100, TRUE, SILENCED_SOUND_EXTRARANGE);
        playsound(old_turf, SFX_PORTAL_ENTER, 100, TRUE, SILENCED_SOUND_EXTRARANGE);
        qdel(this);
    }
}

//Rite of Boiling Blood: Deals extremely high amounts of damage to non-cultists nearby
// tg: code/modules/antagonists/cult/runes.dm:880
public partial class obj_effect_rune_blood_boil : obj_effect_rune
{
    // tg: code/modules/antagonists/cult/runes.dm:900
    public override async DmTask do_invoke_glow()
    {
        await DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/cult/runes.dm:903
    public override async DmTask invoke(DmList invokers = null)
    {
        if (Dm.truthy(rune_in_use))
            return;
        await base.invoke(invokers);
        rune_in_use = TRUE;
        var T = get_turf(this);
        visible_message(span_warning(I18n.T("[] turns a bright, glowing orange!", this)));
        color = "#FC9B54";
        await set_light(6, 1, color);
        foreach (mob_living target in Dm.each<mob_living>(viewers(T)))
        {
            if (!Dm.truthy(IS_CULTIST(target)) && Dm.truthy(CAN_HAVE_BLOOD(target)))
            {
                if (Dm.truthy(target.can_block_magic(charge_cost: 0)))
                    continue;
                to_chat(target, span_cult_large(I18n.T("Your blood boils in your veins!")));
            }
        }
        animate(this, Dm.named("color", "#FCB56D"), Dm.named("time", 4));
        await Dm.sleep(0.4f * SECONDS);
        if (QDELETED(this))
            return;
        await do_area_burn(T, 0.5f);
        animate(this, Dm.named("color", "#FFDF80"), Dm.named("time", 5));
        await Dm.sleep(0.5f * SECONDS);
        if (QDELETED(this))
            return;
        await do_area_burn(T, 1);
        animate(this, Dm.named("color", "#FFFDF4"), Dm.named("time", 6));
        await Dm.sleep(0.6f * SECONDS);
        if (QDELETED(this))
            return;
        await do_area_burn(T, 1.5f);
        Dm.@new<obj_effect_hotspot>(T);
        qdel(this);
    }

    // tg: code/modules/antagonists/cult/runes.dm:931
    public virtual async DmTask do_area_burn(turf T = null, float multiplier = 0)
    {
        await set_light(6, 1, color);
        foreach (mob_living target in Dm.each<mob_living>(viewers(T)))
        {
            if (!Dm.truthy(IS_CULTIST(target)) && Dm.truthy(target.get_blood_volume()))
            {
                if (Dm.truthy(target.can_block_magic(charge_cost: 0)))
                    continue;
                await target.take_overall_damage(tick_damage * multiplier, tick_damage * multiplier);
            }
        }
    }
}

//Rite of Spectral Manifestation: Summons a ghost on top of the rune as a cultist human with no items. User must stand on the rune at all times, and takes damage for each summoned ghost.
// tg: code/modules/antagonists/cult/runes.dm:940
public partial class obj_effect_rune_manifest : obj_effect_rune
{
    // tg: code/modules/antagonists/cult/runes.dm:952
    public override DmList can_invoke(mob_living user = null)
    {
        if (!Dm.@in(user, get_turf(this).contents))
        {
            to_chat(user, span_cult_italic(I18n.T("You must be standing on []!", this)));
            Waiting.Detach(fail_invoke());
            log_game("Manifest rune failed - user not standing on rune");
            return Dm.list();
        }
        if (Dm.truthy(user.has_status_effect(typeof(datum_status_effect_cultghost))))
        {
            to_chat(user, span_cult_italic(I18n.T("Ghosts can't summon more ghosts!")));
            Waiting.Detach(fail_invoke());
            log_game("Manifest rune failed - user is a ghost");
            return Dm.list();
        }
        return base.can_invoke(user);
    }

    // tg: code/modules/antagonists/cult/runes.dm:965
    public override async DmTask invoke(DmList invokers = null)
    {
        await base.invoke(invokers);
        var user = invokers[1] as mob_living;
        var T = get_turf(this);
        object choice = await tgui_alert(user, "You tear open a connection to the spirit realm...", "Spirit Realm", Dm.list("Summon a Cult Ghost", "Ascend as a Dark Spirit"));
        if (Dm.eq(choice, "Summon a Cult Ghost"))
        {
            if (!Dm.truthy(is_station_level(T.z)))
            {
                to_chat(user, span_cult_italic(I18n.T("<b>The veil is not weak enough here to manifest spirits, you must be on station!</b>")));
                return;
            }
            if (ghosts >= ghost_limit)
            {
                to_chat(user, span_cult_italic(I18n.T("You are sustaining too many ghosts to summon more!")));
                await fail_invoke();
                log_game("Manifest rune failed - too many summoned ghosts");
                return;
            }
            notify_ghosts(
                Dm.text("Manifest rune invoked in [].", get_area(this)),
                source: this,
                header: "Manifest rune",
                ghost_sound: Dm.resource("sound/effects/ghost2.ogg"));
            DmList ghosts_on_rune = Dm.list();
            foreach (mob_dead_observer O in Dm.each<mob_dead_observer>(T.contents))
            {
                if (O.client != null && !Dm.truthy(is_banned_from(O.ckey, ROLE_CULTIST)) && !QDELETED(this) && !(Dm.truthy(isAdminObserver(O)) && Dm.truthy(Dm.bitand(O.client.prefs.toggles, ADMIN_IGNORE_CULT_GHOST))) && !QDELETED(O))
                    Dm.append(ref ghosts_on_rune, O);
            }
            if (ghosts_on_rune.len == 0)
            {
                to_chat(user, span_cult_italic(I18n.T("There are no spirits near []!", this)));
                await fail_invoke();
                log_game("Manifest rune failed - no nearby ghosts");
                return;
            }
            var ghost_to_spawn = pick(ghosts_on_rune) as mob_dead_observer;

            // Dear god, why is /mob/living/carbon/human/cult_ghost not a simple mob or species
            // someone please fix this at some point -TimT August 2022
            var new_human = Dm.@new<mob_living_carbon_human_cult_ghost>(T);
            new_human.real_name = ghost_to_spawn.real_name;
            new_human.alpha = 150; //Makes them translucent
            await new_human.equipOutfit(typeof(datum_outfit_ghost_cultist)); //give them armor
            await new_human.apply_status_effect(typeof(datum_status_effect_cultghost)); //ghosts can't summon more ghosts
            new_human.set_invis_see(SEE_INVISIBLE_OBSERVER);
            new_human.add_traits(Dm.list(TRAIT_NOBREATH, TRAIT_SPAWNED_MOB, TRAIT_PERMANENTLY_MORTAL), INNATE_TRAIT); // permanently mortal can be removed once this is a bespoke kind of mob
            ghosts++;
            playsound(this, "sound/effects/magic/exit_blood.ogg", 50, TRUE);
            visible_message(span_warning(I18n.T("A cloud of red mist forms above [], and from within steps... a []man.", this, Dm.eq(new_human.gender, FEMALE) ? "wo" : "")));
            to_chat(user, span_cult_italic(I18n.T("Your blood begins flowing into []. You must remain in place and conscious to maintain the forms of those summoned. This will hurt you slowly but surely...", this)));
            var N = Dm.@new<obj_structure_emergency_shield_cult_weak>(T);
            if (ghost_to_spawn.mind != null)
            {
                await new_human.AddComponent(
                    typeof(datum_component_temporary_body),
                    Dm.named("old_mind", ghost_to_spawn.mind));
            }
            new_human.PossessByPlayer(ghost_to_spawn.key);
            var created_cultist = (new_human.mind != null ? await new_human.mind.add_antag_datum(typeof(datum_antagonist_cult)) : null) as datum_antagonist_cult;
            if (created_cultist != null)
                created_cultist.silent = TRUE;
            to_chat(new_human, span_cult_italic(I18n.T("<b>You are a servant of the Geometer. You have been made semi-corporeal by the cult of Nar'Sie, and you are to serve them at all costs.</b>")));

            while (!QDELETED(this) && !QDELETED(user) && !QDELETED(new_human) && Dm.@in(user, T.contents))
            {
                if (IS_UNCONSCIOUS_OR_CRIT(user))
                    break;
                await user.apply_damage(0.1f, BRUTE);
                await Dm.sleep(0.1f * SECONDS);
            }

            qdel(N);
            ghosts--;
            if (new_human != null)
            {
                new_human.visible_message(span_warning(I18n.T("[] suddenly dissolves into bones and ashes.", new_human)),
                    span_cult_large(I18n.T("Your link to the world fades. Your form breaks apart.")));
                foreach (obj I in Dm.each<obj>(new_human.contents))
                    await new_human.dropItemToGround(I as obj_item, TRUE);
                if (new_human.mind != null)
                    await new_human.mind.remove_antag_datum(typeof(datum_antagonist_cult));
                await new_human.dust();
            }
        }
        else if (Dm.eq(choice, "Ascend as a Dark Spirit"))
        {
            affecting = user;
            await affecting.add_atom_colour(RUNE_COLOR_DARKRED, ADMIN_COLOUR_PRIORITY);
            affecting.visible_message(span_warning(I18n.T("[] freezes statue-still, glowing an unearthly red.", affecting)),
                span_cult(I18n.T("You see what lies beyond. All is revealed. In this form you find that your voice booms louder and you can mark targets for the entire cult")));
            var G = affecting.ghostize(TRUE) as mob_dead_observer;
            ADD_TRAIT(G, TRAIT_NO_OBSERVE, CULT_TRAIT);
            var CM = Dm.@new<datum_action_innate_cult_comm_spirit>();
            var GM = Dm.@new<datum_action_innate_cult_ghostmark>();
            G.name = Dm.text("Dark Spirit of []", G.name);
            G.color = "red";
            await CM.Grant(G);
            await GM.Grant(G);
            while (!QDELETED(affecting))
            {
                if (!Dm.@in(affecting, T.contents))
                {
                    user.visible_message(span_warning(I18n.T("A spectral tendril wraps around [] and pulls [] back to the rune!", affecting, affecting.p_them())));
                    Beam(affecting, icon_state: "drainbeam", time: 2);
                    await affecting.forceMove(get_turf(this)); //NO ESCAPE :^)
                }
                if (Dm.truthy(affecting.key))
                {
                    affecting.visible_message(span_warning(I18n.T("[] slowly relaxes, the glow around [] dimming.", affecting, affecting.p_them())),
                        span_danger(I18n.T("You are re-united with your physical form. [] releases its hold over you.", this)));
                    await affecting.Paralyze(40);
                    break;
                }
                if (affecting.health <= 10)
                {
                    to_chat(G, span_cult_italic(I18n.T("Your body can no longer sustain the connection!")));
                    break;
                }
                await Dm.sleep(0.5f * SECONDS);
            }
            await CM.Remove(G);
            await GM.Remove(G);
            await affecting.remove_atom_colour(ADMIN_COLOUR_PRIORITY, RUNE_COLOR_DARKRED);
            affecting.grab_ghost();
            affecting = null;
            rune_in_use = FALSE;
        }
    }
}

// tg: code/modules/antagonists/cult/runes.dm:1077
public partial class mob_living_carbon_human_cult_ghost : mob_living_carbon_human
{
    // tg: code/modules/antagonists/cult/runes.dm:1078
    public override async DmTask spill_organs(float? drop_bitflags = null)
    {
        drop_bitflags = Dm.bitand(drop_bitflags ?? NONE, ~DROP_BRAIN); //cult ghosts never drop a brain
        await base.spill_organs(drop_bitflags);
    }

    // tg: code/modules/antagonists/cult/runes.dm:1082
    public override object get_organs_for_zone(object zone = null, params object[] __extra)
    {
        DmList dot = base.get_organs_for_zone(zone, __extra) as DmList;
        if (dot == null)
            return null;
        foreach (obj_item_organ_brain B in Dm.each<obj_item_organ_brain>(dot))
            Dm.remove(dot, B); //they're not that smart, really
        return dot;
    }
}

// tg: code/modules/antagonists/cult/runes.dm:1089
public partial class obj_effect_rune_apocalypse : obj_effect_rune
{
    // tg: code/modules/antagonists/cult/runes.dm:1101
    public override async DmTask invoke(DmList invokers = null)
    {
        if (Dm.truthy(rune_in_use))
            return;
        await base.invoke(invokers);

        var place = get_area(this);
        var user = invokers[1] as mob_living;
        var user_antag = user.mind.has_antag_datum(typeof(datum_antagonist_cult), TRUE) as datum_antagonist_cult;
        var summon_objective = Dm.locate<datum_objective_eldergod>(user_antag.cult_team.objectives);
        if (summon_objective.summon_spots.len <= 1)
        {
            to_chat(user, span_cult_large(I18n.T("Only one ritual site remains - it must be reserved for the final summoning!")));
            return;
        }
        if (!Dm.@in(place, summon_objective.summon_spots))
        {
            to_chat(user, span_cult_large(I18n.T("The Apocalypse rune will remove a ritual site, where Nar'Sie can be summoned, it can only be scribed in []!", english_list(summon_objective.summon_spots))));
            return;
        }

        Dm.remove(summon_objective.summon_spots, place);
        rune_in_use = TRUE;

        var T = get_turf(this);
        Dm.@new<obj_effect_temp_visual_dir_setting_curse_grasp_portal_fading>(T);
        float intensity = 0;
        foreach (mob_living M in Dm.each<mob_living>(GLOB.player_list))
        {
            if (Dm.truthy(IS_CULTIST(M)))
                intensity++;
        }
        intensity = max(60, 360 - (360 * MathF.Pow(intensity / GLOB.player_list.len + 0.3f, 2))); //significantly lower intensity for "winning" cults
        float duration = intensity * 10;

        playsound(T, "sound/effects/magic/enter_blood.ogg", 100, TRUE);
        visible_message(span_warning(I18n.T("A colossal shockwave of energy bursts from the rune, disintegrating it in the process!")));

        foreach (mob_living target in Dm.each<mob_living>(range(3, this)))
            await target.Paralyze(30);
        await empulse(T, 0.42f * intensity, 1, emp_source: this);

        DmList images = Dm.list();
        foreach (mob_living M in Dm.each<mob_living>(GLOB.alive_mob_list))
        {
            if (!Dm.truthy(is_valid_z_level(T, get_turf(M))))
                continue;
            if (ishuman(M))
            {
                if (!Dm.truthy(IS_CULTIST(M)))
                {
                    ADD_TRAIT(M, TRAIT_BLOCK_SECHUD, CULT_TRAIT);
                    _addtimer(TRAIT_CALLBACK_REMOVE(M, TRAIT_BLOCK_SECHUD, CULT_TRAIT), duration, file: "code/modules/antagonists/cult/runes.dm", line: 1131); // TRAIT_CALLBACK_REMOVE
                }
                var A = Dm.image(Dm.resource("icons/mob/nonhuman-player/cult.dmi"), M, "cultist", ABOVE_MOB_LAYER) as image;
                A.@override = 1;
                add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_noncult), "human_apoc", A, NONE);
                _addtimer(Dm.@new<datum_callback>(M, nameof(atom.remove_alt_appearance), "human_apoc", TRUE), duration, file: "code/modules/antagonists/cult/runes.dm", line: 1135);
                Dm.append(ref images, A);
                Dm.output_to(M, pick(sound(Dm.resource("sound/music/antag/bloodcult/bloodcult_gain.ogg")), sound(Dm.resource("sound/music/antag/bloodcult/ghost_whisper.ogg")), sound(Dm.resource("sound/music/antag/bloodcult/ghosty_wind.ogg")))); // SEND_SOUND
            }
            else
            {
                string construct = pick("wraith", "artificer", "juggernaut") as string;
                var B = Dm.image(Dm.resource("icons/mob/nonhuman-player/cult.dmi"), M, construct, ABOVE_MOB_LAYER) as image;
                B.@override = 1;
                add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_noncult), "mob_apoc", B, NONE);
                _addtimer(Dm.@new<datum_callback>(M, nameof(atom.remove_alt_appearance), "mob_apoc", TRUE), duration, file: "code/modules/antagonists/cult/runes.dm", line: 1143);
                Dm.append(ref images, B);
            }
            if (!Dm.truthy(IS_CULTIST(M)))
            {
                if (M.client != null)
                {
                    var C = Dm.image(Dm.resource("icons/effects/cult.dmi"), M, "bloodsparkles", ABOVE_MOB_LAYER) as image;
                    add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_has_antagonist_cult), "cult_apoc", C, NONE);
                    _addtimer(Dm.@new<datum_callback>(M, nameof(atom.remove_alt_appearance), "cult_apoc", TRUE), duration, file: "code/modules/antagonists/cult/runes.dm", line: 1149);
                    Dm.append(ref images, C);
                }
            }
            else
            {
                to_chat(M, span_cult_large(I18n.T("An Apocalypse Rune was invoked in \\the [], it is no longer available as a summoning site!", place)));
                Dm.output_to(M, sound(Dm.resource("sound/effects/pope_entry.ogg"))); // SEND_SOUND
            }
        }
        Waiting.Detach(image_handler(images, duration));
        if (intensity >= 285) // Based on the prior formula, this means the cult makes up <15% of current players
        {
            float outcome = rand(1, 100);
            if (outcome <= 10)
            {
                force_event_async(typeof(datum_round_event_control_disease_outbreak), "an apocalypse rune");
                force_event_async(typeof(datum_round_event_control_mice_migration), "an apocalypse rune");
            }
            else if (outcome <= 20)
                force_event_async(typeof(datum_round_event_control_radiation_storm), "an apocalypse rune");
            else if (outcome <= 30)
                force_event_async(typeof(datum_round_event_control_brand_intelligence), "an apocalypse rune");
            else if (outcome <= 40)
            {
                force_event_async(typeof(datum_round_event_control_immovable_rod), "an apocalypse rune");
                force_event_async(typeof(datum_round_event_control_immovable_rod), "an apocalypse rune");
                force_event_async(typeof(datum_round_event_control_immovable_rod), "an apocalypse rune");
            }
            else if (outcome <= 50)
                force_event_async(typeof(datum_round_event_control_meteor_wave), "an apocalypse rune");
            else if (outcome <= 60)
                await SSdynamic.force_run_midround(typeof(datum_dynamic_ruleset_midround_spiders));
            else if (outcome <= 70)
            {
                force_event_async(typeof(datum_round_event_control_anomaly_anomaly_flux), "an apocalypse rune");
                force_event_async(typeof(datum_round_event_control_anomaly_anomaly_grav), "an apocalypse rune");
                force_event_async(typeof(datum_round_event_control_anomaly_anomaly_pyro), "an apocalypse rune");
                force_event_async(typeof(datum_round_event_control_anomaly_anomaly_vortex), "an apocalypse rune");
            }
            else if (outcome <= 80)
            {
                force_event_async(typeof(datum_round_event_control_spacevine), "an apocalypse rune");
                force_event_async(typeof(datum_round_event_control_grey_tide), "an apocalypse rune");
            }
            else
                force_event_async(typeof(datum_round_event_control_portal_storm_narsie), "an apocalypse rune");
        }

        qdel(this);
    }

    // tg: code/modules/antagonists/cult/runes.dm:1198
    public virtual async DmTask image_handler(DmList images = null, float duration = 0)
    {
        float end = world.time + duration;
        while (end > world.time)
        {
            foreach (image I in Dm.each<image>(images))
            {
                I.@override = FALSE;
                animate(I, Dm.named("alpha", 0), Dm.named("time", 25), Dm.named("flags", ANIMATION_PARALLEL));
            }
            await Dm.sleep(3.5f * SECONDS);
            foreach (image I in Dm.each<image>(images))
                animate(I, Dm.named("alpha", 255), Dm.named("time", 25), Dm.named("flags", ANIMATION_PARALLEL));
            await Dm.sleep(2.5f * SECONDS);
            foreach (image I in Dm.each<image>(images))
            {
                if (!Dm.eq(I.icon_state, "bloodsparkles"))
                    I.@override = TRUE;
            }
            await Dm.sleep(19 * SECONDS);
        }
    }
}

public partial class obj_structure_emergency_shield_cult_barrier : obj_structure_emergency_shield_cult
{
    // tg: code/game/machinery/shieldgen.dm:108
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        return await parent_rune.attack_hand(user, modifiers);
    }

    // tg: code/game/machinery/shieldgen.dm:111
    public override async DmTask<object> attack_animal(mob user = null, DmList modifiers = null)
    {
        if (Dm.truthy(IS_CULTIST(user)))
            return await parent_rune.attack_animal(user);
        return await base.attack_animal(user, modifiers);
    }

    // tg: code/game/machinery/shieldgen.dm:117
    public override object Destroy(float? force = null)
    {
        if (parent_rune != null)
        {
            if (QDELING(parent_rune))
            {
                parent_rune = null;
                return base.Destroy(force);
            }
            parent_rune.visible_message(span_danger(I18n.T("The [] fades away as [] is destroyed!", parent_rune, this)));
            QDEL_NULL(ref parent_rune);
        }
        return base.Destroy(force);
    }

    /// Toggles the barrier's density: when off, the rune no longer blocks anything and turns invisible.
    // tg: code/game/machinery/shieldgen.dm:133
    public virtual void Toggle()
    {
        set_density(Dm.truthy(density) ? FALSE : TRUE);
        air_update_turf(TRUE, Dm.truthy(density) ? FALSE : TRUE);
        if (!Dm.truthy(density))
            SetInvisibility(INVISIBILITY_OBSERVER, id: GetType());
        else
            RemoveInvisibility(GetType());
    }
}
