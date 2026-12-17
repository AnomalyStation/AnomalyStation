// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/items/weaponry/melee/claymore.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL: the claymore itself (:1-52), for religion.dm's weak and ceremonial claymores: its alt sharpness (a stab), its butchering
// and its block that a projectile, a leap or an overwhelming attack passes; so the carrot, the shortsword and the gladius, which only
// set vars, are live too. The cutlass (:55-79), whose closed guard can be cuffed to a wrist, and its old kind. The highlander
// claymore and its robot kind (:107-260), which the admins' highlander event hands out. The var block is generated.

// tg: code/game/objects/items/weaponry/melee/claymore.dm:1
public partial class obj_item_claymore : obj_item
{
    // tg: code/game/objects/items/weaponry/melee/claymore.dm:31
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        alt_continuous = string_list(alt_continuous) as DmList;
        alt_simple = string_list(alt_simple) as DmList;
        Waiting.NoSleep(make_stabby());
        Waiting.NoSleep(AddComponent(typeof(datum_component_butchering),
            Dm.named("speed", 4 * SECONDS),
            Dm.named("effectiveness", 105)));
        return dot;
    }

    // Applies alt sharpness component, for overrides
    // tg: code/game/objects/items/weaponry/melee/claymore.dm:42
    public virtual async DmTask make_stabby()
    {
        await AddComponent(typeof(datum_component_alternative_sharpness), SHARP_POINTY, alt_continuous, alt_simple, -15);
    }

    // tg: code/game/objects/items/weaponry/melee/claymore.dm:45
    public override async DmTask<object> suicide_act(mob_living user = null)
    {
        user.visible_message(span_suicide(I18n.T("[] is falling on []! It looks like [] trying to commit suicide!", user, this, user.p_theyre())));
        return BRUTELOSS;
    }

    // tg: code/game/objects/items/weaponry/melee/claymore.dm:49
    public override async DmTask<object> hit_reaction(mob_living_carbon_human owner = null, atom_movable hitby = null, string attack_text = null, float? final_block_chance = null, float? damage = null, float? attack_type = null, string damage_type = null)
    {
        attack_text ??= "the attack";
        final_block_chance ??= 0;
        damage ??= 0;
        attack_type ??= MELEE_ATTACK;
        damage_type ??= BRUTE;
        if (attack_type == PROJECTILE_ATTACK || attack_type == LEAP_ATTACK || attack_type == OVERWHELMING_ATTACK)
            final_block_chance = 0; //Don't bring a sword to a gunfight, and also you aren't going to really block someone full body tackling you with a sword. Or a road roller, if one happened to hit you.
        return await base.hit_reaction(owner, hitby, attack_text, final_block_chance, damage, attack_type, damage_type);
    }
}

//statistically similar to e-cutlasses
// tg: code/game/objects/items/weaponry/melee/claymore.dm:55
public partial class obj_item_claymore_cutlass : obj_item_claymore
{
    // tg: code/game/objects/items/weaponry/melee/claymore.dm:68
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_cuffable_item))); //closed sword guard
        return dot;
    }
}

// tg: code/game/objects/items/weaponry/melee/claymore.dm:108  (ALL COMMENTS MADE REGARDING THIS SWORD MUST BE MADE IN ALL CAPS)
public partial class obj_item_claymore_highlander : obj_item_claymore
{
    // tg: code/game/objects/items/weaponry/melee/claymore.dm:119
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_NODROP, HIGHLANDER_TRAIT);
        START_PROCESSING(SSobj, this);
        return dot;
    }

    // tg: code/game/objects/items/weaponry/melee/claymore.dm:124
    public override object Destroy(float? force = null)
    {
        if (nuke_disk != null)
        {
            Waiting.NoSleep(nuke_disk.forceMove(get_turf(this)));
            nuke_disk.visible_message(span_warning(I18n.T("The nuke disk is vulnerable!")));
            nuke_disk = null;
        }
        STOP_PROCESSING(SSobj, this);
        return base.Destroy(force);
    }

    // tg: code/game/objects/items/weaponry/melee/claymore.dm:133
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (loc is mob_living_carbon_human holder)
        {
            holder.layer = ABOVE_ALL_MOB_LAYER; //NO HIDING BEHIND PLANTS FOR YOU, DICKWEED (HA GET IT, BECAUSE WEEDS ARE PLANTS)
            ADD_TRAIT(holder, TRAIT_NOBLOOD, HIGHLANDER_TRAIT); //AND WE WON'T BLEED OUT LIKE COWARDS
        }
        else if (!Dm.truthy(Dm.bitand(flags_1, ADMIN_SPAWNED_1)))
            qdel(this);
        return null;
    }

    // tg: code/game/objects/items/weaponry/melee/claymore.dm:143
    public override async DmTask<object> pickup(mob user = null)
    {
        object dot = await base.pickup(user);
        to_chat(user, span_notice(I18n.T("The power of Scotland protects you! You are shielded from all stuns and knockdowns.")));
        var living = user as mob_living;
        living.ignore_slowdown(HIGHLANDER_TRAIT);
        await living.add_stun_absorption(
            source: HIGHLANDER_TRAIT,
            message: span_warning(I18n.T("%EFFECT_OWNER is protected by the power of Scotland!")),
            self_message: span_boldwarning(I18n.T("The power of Scotland absorbs the stun!")),
            examine_message: span_warning(I18n.T("%EFFECT_OWNER_THEYRE protected by the power of Scotland!")));
        return dot;
    }

    // tg: code/game/objects/items/weaponry/melee/claymore.dm:153
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        var living = user as mob_living;
        living.unignore_slowdown(HIGHLANDER_TRAIT);
        living.remove_stun_absorption(HIGHLANDER_TRAIT);
        return dot;
    }

    // tg: code/game/objects/items/weaponry/melee/claymore.dm:159
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        DmList dot = await base.examine(user, __extra) as DmList;
        dot.Add(I18n.T("It has [] scratched into the blade.", notches == 0 ? "nothing" : I18n.T("[] notches", notches)));
        if (nuke_disk != null)
            dot.Add(span_boldwarning(I18n.T("It's holding the nuke disk!")));
        return dot;
    }

    // tg: code/game/objects/items/weaponry/melee/claymore.dm:165
    public override async DmTask<object> attack__proc(mob_living target = null, mob_living user = null, DmList modifiers = null, object attack_modifiers = null, params object[] __extra)
    {
        object dot = await base.attack__proc(target, user, modifiers, attack_modifiers, __extra);
        if (!QDELETED(target) && target.stat == DEAD && Dm.truthy(target.mind?.has_antag_datum(typeof(datum_antagonist_highlander))))
        {
            await user.fully_heal(); //STEAL THE LIFE OF OUR FALLEN FOES
            await add_notch(user);
            target.visible_message(span_warning(I18n.T("[] crumbles to dust beneath []'s blows!", target, user)), span_userdanger(I18n.T("As you fall, your body crumbles to dust!")));
            target.investigate_log("has been dusted by a highlander claymore.", INVESTIGATE_DEATHS);
            await target.dust();
        }
        return dot;
    }

    // tg: code/game/objects/items/weaponry/melee/claymore.dm:174
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        mob_living closest_victim = null;
        float closest_distance = 255;
        foreach (mob_living_carbon_human scot in Dm.each<mob_living_carbon_human>(GLOB.player_list))
        {
            if (scot == user)
                continue;
            if (Dm.truthy(scot.mind?.has_antag_datum(typeof(datum_antagonist_highlander))) && (closest_victim == null || get_dist(user, closest_victim) < closest_distance))
                closest_victim = scot;
        }
        foreach (mob_living_silicon_robot siliscot in Dm.each<mob_living_silicon_robot>(GLOB.player_list))
        {
            if (siliscot == user)
                continue;
            if (Dm.truthy(siliscot.mind?.has_antag_datum(typeof(datum_antagonist_highlander))) && (closest_victim == null || get_dist(user, closest_victim) < closest_distance))
                closest_victim = siliscot;
        }

        if (closest_victim == null)
        {
            to_chat(user, span_warning(I18n.T("[] thrums for a moment and falls dark. Perhaps there's nobody nearby.", this)));
            return null;
        }
        to_chat(user, span_danger(I18n.T("[] thrums and points to the [].", this, dir2text(get_dir(user, closest_victim)))));
        return null;
    }

    // tg: code/game/objects/items/weaponry/melee/claymore.dm:189
    public override async DmTask<object> IsReflect(object def_zone = null)
    {
        await DmTask.CompletedTask;
        return 1; //YOU THINK YOUR PUNY LASERS CAN STOP ME?
    }

    // tg: code/game/objects/items/weaponry/melee/claymore.dm:192  (DYNAMIC CLAYMORE PROGRESSION SYSTEM - THIS IS THE FUTURE)
    public virtual async DmTask add_notch(mob_living user = null)
    {
        notches++;
        force++;
        string new_name = name;
        switch ((int)notches)
        {
            case 1:
                to_chat(user, span_notice(I18n.T("Your first kill - hopefully one of many. You scratch a notch into []'s blade.", this)));
                to_chat(user, span_warning(I18n.T("You feel your fallen foe's soul entering your blade, restoring your wounds!")));
                new_name = "notched claymore";
                break;
            case 2:
                to_chat(user, span_notice(I18n.T("Another falls before you. Another soul fuses with your own. Another notch in the blade.")));
                new_name = "double-notched claymore";
                await add_atom_colour(rgb(255, 235, 235), ADMIN_COLOUR_PRIORITY);
                break;
            case 3:
                to_chat(user, span_notice(I18n.T("You're beginning to</span> <span class='danger'><b>relish</b> the <b>thrill</b> of <b>battle.</b>")));
                new_name = "triple-notched claymore";
                await add_atom_colour(rgb(255, 215, 215), ADMIN_COLOUR_PRIORITY);
                break;
            case 4:
                to_chat(user, span_notice(I18n.T("You've lost count of</span> <span class='bolddanger'>how many you've killed.")));
                new_name = "many-notched claymore";
                await add_atom_colour(rgb(255, 195, 195), ADMIN_COLOUR_PRIORITY);
                break;
            case 5:
                to_chat(user, span_bolddanger(I18n.T("Five voices now echo in your mind, cheering the slaughter.")));
                new_name = "battle-tested claymore";
                await add_atom_colour(rgb(255, 175, 175), ADMIN_COLOUR_PRIORITY);
                break;
            case 6:
                to_chat(user, span_bolddanger(I18n.T("Is this what the vikings felt like? Visions of glory fill your head as you slay your sixth foe.")));
                new_name = "battle-scarred claymore";
                await add_atom_colour(rgb(255, 155, 155), ADMIN_COLOUR_PRIORITY);
                break;
            case 7:
                to_chat(user, span_bolddanger(I18n.T("Kill. Butcher. <i>Conquer.</i>")));
                new_name = "vicious claymore";
                await add_atom_colour(rgb(255, 135, 135), ADMIN_COLOUR_PRIORITY);
                break;
            case 8:
                to_chat(user, span_userdanger(I18n.T("IT NEVER GETS OLD. THE <i>SCREAMING</i>. THE <i>BLOOD</i> AS IT <i>SPRAYS</i> ACROSS YOUR <i>FACE.</i>")));
                new_name = "bloodthirsty claymore";
                await add_atom_colour(rgb(255, 115, 115), ADMIN_COLOUR_PRIORITY);
                break;
            case 9:
                to_chat(user, span_userdanger(I18n.T("ANOTHER ONE FALLS TO YOUR BLOWS. ANOTHER WEAKLING UNFIT TO LIVE.")));
                new_name = "gore-stained claymore";
                await add_atom_colour(rgb(255, 95, 95), ADMIN_COLOUR_PRIORITY);
                break;
            case 10:
                user.visible_message(span_warning(I18n.T("[]'s eyes light up with a vengeful fire!", user)),
                    span_userdanger(I18n.T("YOU FEEL THE POWER OF VALHALLA FLOWING THROUGH YOU! <i>THERE CAN BE ONLY ONE!!!</i>")));
                new_name = Dm.text("GORE-DRENCHED CLAYMORE OF []", Dm.pick("THE WHIMSICAL SLAUGHTER", "A THOUSAND SLAUGHTERED CATTLE", "GLORY AND VALHALLA", "ANNIHILATION", "OBLITERATION"));
                icon_state = "claymore_gold";
                inhand_icon_state = "cultblade";
                lefthand_file = Dm.resource("icons/mob/inhands/64x64_lefthand.dmi");
                righthand_file = Dm.resource("icons/mob/inhands/64x64_righthand.dmi");
                await remove_atom_colour(ADMIN_COLOUR_PRIORITY);
                await user.update_held_items();
                break;
        }

        name = new_name;
        playsound(user, Dm.resource("sound/items/tools/screwdriver2.ogg"), 50, TRUE);
    }
}

// tg: code/game/objects/items/weaponry/melee/claymore.dm:247  (BLOODTHIRSTY BORGS NOW COME IN PLAID)
public partial class obj_item_claymore_highlander_robot : obj_item_claymore_highlander
{
    // tg: code/game/objects/items/weaponry/melee/claymore.dm:251
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (loc is not mob_living_silicon_robot)
            return INITIALIZE_HINT_QDEL;
        return dot;
    }

    // tg: code/game/objects/items/weaponry/melee/claymore.dm:256
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        (loc as atom).layer = ABOVE_ALL_MOB_LAYER;
        return null;
    }
}
