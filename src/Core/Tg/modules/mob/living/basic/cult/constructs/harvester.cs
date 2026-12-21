// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/cult/constructs/harvester.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:1
public partial class mob_living_basic_construct_harvester : mob_living_basic_construct
{
    // tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:30
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        grant_abilities();
        return dot;
    }

    // tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:34
    public virtual void grant_abilities()
    {
        Waiting.NoSleep(AddElement(typeof(datum_element_wall_walker), typeof(turf_closed_wall_mineral_cult)));
        Waiting.NoSleep(AddComponent(typeof(datum_component_amputating_limbs), 0f, "slicing", STABLE));
        var seek = Dm.@new<datum_action_innate_seek_prey>(this);
        Waiting.NoSleep(seek.Grant(this));
        Waiting.NoSleep(seek.Activate());
    }

    /// If the attack is a limbless carbon, abort the attack, paralyze them, and get a special message from Nar'Sie.
    // tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:46
    public override async DmTask<object> resolve_unarmed_attack(atom attack_target = null, DmList modifiers = null, params object[] __extra)
    {
        if (!iscarbon(attack_target))
            return await base.resolve_unarmed_attack(attack_target, modifiers, __extra);
        var carbon_target = (mob_living_carbon)attack_target;

        foreach (obj_item_bodypart limb in Dm.each_cast<obj_item_bodypart>(carbon_target.get_bodyparts()))
        {
            if (Dm.eq(limb.body_part, HEAD) || Dm.eq(limb.body_part, CHEST))
                continue;
            return await base.resolve_unarmed_attack(attack_target, modifiers, __extra); //if any arms or legs exist, attack
        }

        await carbon_target.Paralyze(6 * SECONDS);
        visible_message(span_danger(I18n.T("[] knocks [] down!", this, carbon_target)));
        if (Dm.eq(theme, THEME_CULT))
            to_chat(this, span_cult_large(I18n.T("\"Bring [] to me.\"", carbon_target.p_them())));
        return null;
    }
}

// tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:59
public partial class datum_action_innate_seek_master : datum_action_innate
{
    // tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:72
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        the_construct = grant_to as mob_living_basic_construct;
        return await base.Grant(grant_to, __extra);
    }

    // tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:242  (tg defines Activate twice; the later, empty one is the one that runs)
    public override async DmTask<object> Activate()
    {
        await DmTask.CompletedTask;
        return null;
    }
}

// tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:101
public partial class datum_action_innate_seek_prey : datum_action_innate
{
    // tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:110
    public override async DmTask<object> Activate()
    {
        await DmTask.CompletedTask;
        if (GLOB.cult_narsie == null)
            return null;
        var the_construct = owner as mob_living_basic_construct_harvester;

        if (Dm.truthy(the_construct.seeking))
        {
            desc = "None can hide from Nar'Sie, activate to track a survivor attempting to flee the red harvest!";
            button_icon_state = "cult_mark";
            the_construct.seeking = FALSE;
            to_chat(the_construct, span_cult_italic(I18n.T("You are now tracking Nar'Sie, return to reap the harvest!")));
            return null;
        }

        if (LAZYLEN(GLOB.cult_narsie.souls_needed) == 0)
        {
            to_chat(the_construct, span_cult_italic(I18n.T("Nar'Sie has completed her harvest!")));
            return null;
        }

        the_construct.construct_master = pick(GLOB.cult_narsie.souls_needed) as mob;
        var real_target = (mob_living)the_construct.construct_master; //We can typecast this way because Narsie only allows /mob/living into the souls list
        to_chat(the_construct, span_cult_italic(I18n.T("You are now tracking your prey, [] - harvest []!", real_target.real_name, real_target.p_them())));
        desc = "Activate to track Nar'Sie!";
        button_icon_state = "sintouch";
        the_construct.seeking = TRUE;
        return null;
    }
}

// tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:133
public partial class mob_living_basic_construct_harvester_heretic : mob_living_basic_construct_harvester
{
    // tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:157
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_MANSUS_TOUCHED, REF(this));
        add_filter("rusted_harvester", 3, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", COLOR_GREEN), Dm.kv("size", 2), Dm.kv("alpha", 40)));
        // tg also registers enslave_mind_to_creator on COMSIG_MIND_TRANSFERRED here, but a mind sends that signal on itself, never on its mob, so it cannot fire.
        RegisterSignal(this, COMSIG_MOB_ENSLAVED_TO, nameof(link_master));
        return dot;
    }

    // tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:164
    [SignalHandler]
    public virtual void link_master(mob self = null, mob master = null)
    {
        construct_master = master;
        RegisterSignal(construct_master, COMSIG_LIVING_DEATH, nameof(on_master_death));
    }

    // tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:169
    [SignalHandler]
    public virtual void on_master_death(mob self = null, mob master = null)
    {
        to_chat(this, span_userdanger(I18n.T("Your link to the mansus suddenly snaps as your master [] perishes! Without [] support, your body crumbles...", construct_master, construct_master.p_their())));
        visible_message(span_alert(I18n.T("[] suddenly crumbles to dust!", this)));
        Waiting.NoSleep(death());
    }

    // tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:175
    public override async DmTask<object> attack_animal(mob user = null, DmList modifiers = null)
    {
        // They're pretty fragile so this is probably necessary to prevent bullshit deaths.
        if (user == this)
            return null;
        return await base.attack_animal(user, modifiers);
    }

    // tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:181
    public override void grant_abilities()
    {
        Waiting.NoSleep(AddElement(typeof(datum_element_wall_walker), null, null, TRAIT_RUSTY));
        Waiting.NoSleep(AddElement(typeof(datum_element_rust_healing)));
        Waiting.NoSleep(AddComponent(typeof(datum_component_amputating_limbs), 1.5f * SECONDS, "slicing", STABLE, null, null, Dm.@new<datum_callback>(this, nameof(is_cultist_handler))));
        Waiting.NoSleep(AddComponent(typeof(datum_component_damage_aura),
            3, null, 0.5f, 0.5f, 0.5f, null, 4, null, null, 1.5f,
            Dm.list(FACTION_HERETIC),
            span_boldwarning(I18n.T("Your body wilts and withers as it comes near []'s aura.", this)),
            7, this));
        var seek = Dm.@new<datum_action_innate_seek_master_heretic>(this);
        Waiting.NoSleep(seek.Grant(this));
        Waiting.NoSleep(seek.Activate());
    }

    // These aren't friends they're assholes
    // Don't let them be near you!
    // tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:209
    public override object Life(object seconds_per_tick = null, params object[] __extra)
    {
        object dot = base.Life(seconds_per_tick, __extra);
        if (!Dm.truthy(dot)) //dead or deleted
            return dot;

        if (!SPT_PROB(7, Dm.num(seconds_per_tick)))
            return dot;

        turf adjacent = get_step(this, Dm.num(pick(GLOB.alldirs)));
        // 90% chance to be directional, otherwise what we're on top of
        turf land = (isopenturf(adjacent) && prob(90)) ? adjacent : get_turf(this);
        Waiting.NoSleep(do_rust_heretic_act(land));

        if (prob(7))
            to_chat(this, span_notice(I18n.T("Eldritch energies emanate from your body.")));
        return dot;
    }

    // tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:224
    public virtual object is_cultist_handler(mob victim = null)
    {
        return IS_CULTIST(victim);
    }
}

// tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:229
public partial class datum_action_innate_seek_master_heretic : datum_action_innate_seek_master
{
    // tg: code/modules/mob/living/basic/cult/constructs/harvester.dm:236
    [DmParams("Target")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        the_construct = Dm.arg(__extra, 0) as mob_living_basic_construct;
        the_construct.seeking = TRUE;
    }
}
