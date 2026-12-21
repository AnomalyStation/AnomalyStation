// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/keyring.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The Eldritch Card of Key Keeper's Burden: an ID card that fuses other IDs and links pairs of doors with portals.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/items/keyring.dm:1
public partial class obj_effect_lock_portal : obj_effect
{
    // The portal we teleport to (the converter types it as a path: it holds the other portal).
    // tg: code/modules/antagonists/heretic/items/keyring.dm:15
    public obj_effect_lock_portal destination;

    // tg: code/modules/antagonists/heretic/items/keyring.dm:2
    public obj_effect_lock_portal()
    {
        name = "crack in reality";
        desc = "A crack in space, impossibly deep and painful to the eyes. Definitely not safe.";
        icon = Dm.resource("icons/effects/eldritch.dmi");
        icon_state = "realitycrack";
        light_system = 1;
        light_power = 1;
        light_on = 1;
        light_color = "#008000";
        light_range = 3;
        opacity = 1;
        density = 0;
        layer = 3;
    }

    // tg: code/modules/antagonists/heretic/items/keyring.dm:22
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        var target = Dm.arg(__extra, 0) as obj_machinery_door;
        var invert = Dm.arg(__extra, 1);
        if (target != null)
        {
            our_airlock = target;
            RegisterSignal(target, COMSIG_QDELETING, nameof(delete_on_door_delete));
        }

        DmList loc_connections = TgState.Current.obj_effect_lock_portal__Initialize__loc_connections ??= Dm.list(
            Dm.kv(COMSIG_ATOM_ENTERED, nameof(on_entered)));
        Waiting.NoSleep(AddElement(typeof(datum_element_connect_loc), loc_connections));
        inverted = Dm.truthy(invert) ? TRUE : FALSE;
        return dot;
    }

    /// Deletes us and our destination portal if our_airlock is destroyed
    // tg: code/modules/antagonists/heretic/items/keyring.dm:36
    [SignalHandler]
    public virtual void delete_on_door_delete(datum source = null)
    {
        qdel(this);
    }

    /// Signal handler for when our location is entered, calls teleport on the victim, if their old_loc didnt contain a portal already (to prevent loops)
    // tg: code/modules/antagonists/heretic/items/keyring.dm:41
    [SignalHandler]
    public virtual void on_entered(datum source = null, atom_movable loser = null, atom old_loc = null)
    {
        if (loser is mob_living living && !(old_loc != null && Dm.locate_type(type, old_loc.contents) != null))
            Waiting.NoSleep(teleport(living));
    }

    // tg: code/modules/antagonists/heretic/items/keyring.dm:46
    public override object Destroy(float? force = null)
    {
        if (destination != null && !QDELING(destination))
            QDEL_NULL(ref destination);

        destination = null;
        our_airlock = null;
        return base.Destroy(force);
    }

    /// Teleports the teleportee, to a random airlock if the teleportee isnt a heretic, or the other portal if they are one
    // tg: code/modules/antagonists/heretic/items/keyring.dm:54
    public virtual async DmTask teleport(mob_living teleportee = null)
    {
        if (destination == null) //dumbass
        {
            qdel(this);
            return;
        }

        if (Dm.truthy(SSmapping.level_trait(z, ZTRAIT_NOPHASE)) || Dm.truthy(SSmapping.level_trait(destination.z, ZTRAIT_NOPHASE)))
        {
            qdel(this);
            return;
        }

        //get it?
        bool to_destination = Dm.truthy(inverted) ? !IS_HERETIC_OR_MONSTER(teleportee) : IS_HERETIC_OR_MONSTER(teleportee);
        var doorstination = (to_destination ? destination.our_airlock : find_random_airlock()) as obj_machinery_door;
        if (!Dm.truthy(await do_teleport(teleportee, get_turf(doorstination), channel: TELEPORT_CHANNEL_MAGIC)))
            return;

        if (teleportee.client != null)
            teleportee.client.move_delay = 0; //make moving through smoother

        if (!IS_HERETIC_OR_MONSTER(teleportee))
        {
            await teleportee.apply_damage(20, BRUTE); //so they dont roll it like a jackpot machine to see if they can land in the armory
            to_chat(teleportee, span_userdanger(I18n.T("You stumble through [], battered by forces beyond your comprehension, landing anywhere but where you thought you were going.", this)));
        }

        Waiting.Detach(async_opendoor(doorstination));
    }

    /// Returns a random airlock on the same Z level as our portal, that isnt our airlock
    // tg: code/modules/antagonists/heretic/items/keyring.dm:80
    public virtual object find_random_airlock()
    {
        DmList possible_destinations = Dm.list();
        foreach (obj airlock in Dm.each<obj>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_door_airlock))))
        {
            if (airlock.z != z)
                continue;
            if (airlock.loc == loc)
                continue;
            var airlock_area = get_area(airlock) as area;
            if (Dm.truthy(Dm.bitand(airlock_area.area_flags, NOTELEPORT)))
                continue;
            Dm.append(possible_destinations, airlock);
        }
        return pick(possible_destinations);
    }

    /// Asynchronous proc to unbolt, then open the passed door
    // tg: code/modules/antagonists/heretic/items/keyring.dm:94
    public virtual async DmTask async_opendoor(obj_machinery_door door = null)
    {
        if (door is obj_machinery_door_airlock as_airlock) //they can create portals on ANY door, but we should unlock airlocks so they can actually open
            as_airlock.unbolt();
        await door.open();
    }
}

// An ID card capable of shapeshifting to other IDs given by the Key Keepers Burden knowledge
// tg: code/modules/antagonists/heretic/items/keyring.dm:98
public partial class obj_item_card_id_advanced_heretic : obj_item_card_id_advanced
{
    // tg: code/modules/antagonists/heretic/items/keyring.dm:110
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        var result = await base.examine(user, __extra) as DmList;
        if (!IS_HERETIC_OR_MONSTER(user))
            return result;
        Dm.append(result, span_hypnophrase(I18n.T("Enchanted by the Mansus!")));
        Dm.append(result, span_hypnophrase(I18n.T("Using an ID on this or using this ID on another ID will consume it and allow you to copy its accesses.")));
        Dm.append(result, span_hypnophrase(I18n.T("<b>Using this in-hand</b> allows you to change its appearance.")));
        Dm.append(result, span_hypnophrase(I18n.T("<b>Using this on a pair of doors</b>, allows you to link them together. Entering one door will transport you to the other, while heathens are instead teleported to a random airlock.")));
        Dm.append(result, span_hypnophrase(I18n.T("<b>Ctrl-clicking the ID</b>, makes the ID make inverted portals instead, which teleport you onto a random airlock onstation, while heathens are teleported to the destination.")));
        return result;
    }

    // tg: code/modules/antagonists/heretic/items/keyring.dm:120
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_self(user, modifiers, __extra);
        if (!IS_HERETIC(user))
            return dot;
        object cardname = await tgui_input_list(user, I18n.T("Shapeshift into?"), I18n.T("Shapeshift"), fused_ids);
        if (!Dm.truthy(cardname))
        {
            balloon_alert(user, I18n.T("no options!"));
            return dot;
        }
        var card = fused_ids[cardname] as obj_item_card_id;
        shapeshift(card as obj_item_card_id_advanced);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/keyring.dm:131
    public override async DmTask<object> item_ctrl_click(mob user = null)
    {
        if (!IS_HERETIC(user))
            return CLICK_ACTION_BLOCKING;
        inverted = Dm.truthy(inverted) ? FALSE : TRUE;
        balloon_alert(user, I18n.T("[] creating inverted rifts", Dm.truthy(inverted) ? "now" : "no longer"));
        await DmTask.CompletedTask;
        return CLICK_ACTION_SUCCESS;
    }

    /// Changes our appearance to the passed ID card
    // tg: code/modules/antagonists/heretic/items/keyring.dm:139
    public virtual void shapeshift(obj_item_card_id_advanced card = null)
    {
        trim = card.trim;
        if (loc is mob_living_carbon_human wearing)
            wearing.update_ID_card();
        assignment = card.assignment;
        registered_age = card.registered_age;
        registered_name = card.registered_name;
        icon_state = card.icon_state;
        inhand_icon_state = card.inhand_icon_state;
        assigned_icon_state = card.assigned_icon_state;
        name = card.name; //not update_label because of the captains spare moment
        Waiting.NoSleep(update_icon());
    }

    /// Deletes and nulls our portal pair
    // tg: code/modules/antagonists/heretic/items/keyring.dm:153
    public virtual void clear_portals()
    {
        QDEL_NULL(ref portal_one);
        QDEL_NULL(ref portal_two);
    }

    /// Clears portal references
    // tg: code/modules/antagonists/heretic/items/keyring.dm:158
    [SignalHandler]
    public virtual void clear_portal_refs(datum source = null)
    {
        portal_one = null;
        portal_two = null;
    }

    /// Creates a portal pair at door1 and door2, displays a balloon alert to user
    // tg: code/modules/antagonists/heretic/items/keyring.dm:164
    public virtual void make_portal(mob user = null, obj_machinery_door door1 = null, obj_machinery_door door2 = null)
    {
        string message = "linked";
        if (portal_one != null || portal_two != null)
        {
            clear_portals();
            message += ", previous cleared";
        }

        portal_one = Dm.@new<obj_effect_lock_portal>(get_turf(door2), door2, inverted);
        portal_two = Dm.@new<obj_effect_lock_portal>(get_turf(door1), door1, inverted);
        portal_one.destination = portal_two;
        RegisterSignal(portal_one, COMSIG_QDELETING, nameof(clear_portal_refs)); //we only really need to register one because they already qdel both portals if one is destroyed
        portal_two.destination = portal_one;
        balloon_alert(user, I18n.T("[]", message));
    }

    // tg: code/modules/antagonists/heretic/items/keyring.dm:179
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (tool is not obj_item_card_id_advanced || !IS_HERETIC(user))
            return await base.item_interaction(user, tool, modifiers, __extra);
        eat_card(tool as obj_item_card_id, user);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/antagonists/heretic/items/keyring.dm:185
    public virtual void eat_card(obj_item_card_id card = null, mob user = null)
    {
        if (card == this)
            return; //no self vore
        fused_ids[card.name] = card;
        Waiting.NoSleep(card.moveToNullspace());
        Dm.combine(access, card.access);
        if (user != null)
        {
            playsound(drop_location() as atom, Dm.resource("sound/items/eatfood.ogg"), rand(10, 30), TRUE);
            balloon_alert(user, I18n.T("consumed card"));
        }
    }

    // tg: code/modules/antagonists/heretic/items/keyring.dm:195
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!IS_HERETIC(user))
            return NONE;
        if (interacting_with is obj_item_card_id_advanced)
        {
            eat_card(interacting_with as obj_item_card_id, user);
            return ITEM_INTERACT_SUCCESS;
        }
        if (interacting_with is obj_effect_lock_portal)
        {
            clear_portals();
            return ITEM_INTERACT_SUCCESS;
        }
        if (interacting_with is not obj_machinery_door door)
            return NONE;
        if (Dm.truthy(SSmapping.level_trait(door.z, ZTRAIT_NOPHASE)))
            return NONE;
        var reference_resolved = link?.resolve() as obj_machinery_door;
        if (reference_resolved == door)
            return ITEM_INTERACT_BLOCKING;

        if (reference_resolved != null)
        {
            make_portal(user, reference_resolved, door);
            to_chat(user, span_notice(I18n.T("You use [], to link [] and [] together.", this, reference_resolved, door)));
            link = null;
            balloon_alert(user, I18n.T("link 2/2"));
        }
        else
        {
            link = WEAKREF(door) as datum_weakref;
            balloon_alert(user, I18n.T("link 1/2"));
        }
        await DmTask.CompletedTask;
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/antagonists/heretic/items/keyring.dm:221
    public override object Destroy(float? force = null)
    {
        QDEL_LIST_ASSOC_VAL(fused_ids);
        link = null;
        clear_portals();
        return base.Destroy(force);
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/heretic/items/keyring.dm:29
    internal DmList obj_effect_lock_portal__Initialize__loc_connections;
}
