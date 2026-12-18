// Translated from tgstation (snapshot 1d99bd7f): code/modules/clothing/outfits/vv_outfit.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System.Collections.Immutable;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: View Variables' Copy Outfit on a human (an outfit that keeps the var edits of the worn items). The var block is
// generated.

// This outfit preserves varedits made on the items
// Created from admin helpers.
// tg: code/modules/clothing/outfits/vv_outfit.dm:3
public partial class datum_outfit_varedit : datum_outfit
{
    // tg: code/modules/clothing/outfits/vv_outfit.dm:9
    public override async DmTask pre_equip(mob_living_carbon_human equipping_mob = null, float? visuals_only = null)
    {
        await equipping_mob.delete_equipment(); //Applying VV to wrong objects is not reccomended.
        await base.pre_equip(equipping_mob, visuals_only);
    }

    // tg: code/modules/clothing/outfits/vv_outfit.dm:13
    public virtual void set_equipment_by_slot(object slot = null, Type item_path = null)
    {
        switch (Dm.num(slot))
        {
            case ITEM_SLOT_ICLOTHING: uniform = item_path; break;
            case ITEM_SLOT_BACK: back = item_path; break;
            case ITEM_SLOT_OCLOTHING: suit = item_path; break;
            case ITEM_SLOT_BELT: belt = item_path; break;
            case ITEM_SLOT_GLOVES: gloves = item_path; break;
            case ITEM_SLOT_FEET: shoes = item_path; break;
            case ITEM_SLOT_HEAD: head = item_path; break;
            case ITEM_SLOT_MASK: mask = item_path; break;
            case ITEM_SLOT_NECK: neck = item_path; break;
            case ITEM_SLOT_EARS: ears = item_path; break;
            case ITEM_SLOT_EYES: glasses = item_path; break;
            case ITEM_SLOT_ID: id = item_path; break;
            case ITEM_SLOT_SUITSTORE: suit_store = item_path; break;
            case ITEM_SLOT_LPOCKET: l_pocket = item_path; break;
            case ITEM_SLOT_RPOCKET: r_pocket = item_path; break;
        }
    }

    // tg: code/modules/clothing/outfits/vv_outfit.dm:111
    public override async DmTask post_equip(mob_living_carbon_human human = null, float? visuals_only = null)
    {
        await base.post_equip(human, visuals_only);
        //Apply VV
        foreach (object slot in Dm.each(vv_values))
        {
            DmList edits = vv_values[slot] as DmList;
            obj_item item;
            switch (Dm.str(slot))
            {
                case "LHAND": item = human.held_items[1] as obj_item; break;
                case "RHAND": item = human.held_items[2] as obj_item; break;
                default: item = human.get_item_by_slot(Dm.text2num(slot)) as obj_item; break;
            }
            foreach (object vname in Dm.each(edits))
                await item.vv_edit_var(vname, edits[vname]);
        }
        //Apply access
        obj_item id_slot = human.get_item_by_slot(ITEM_SLOT_ID) as obj_item;
        if (id_slot != null)
        {
            obj_item_card_id card = id_slot.GetID() as obj_item_card_id;
            if (card != null)
                card.add_access(stored_access, mode: FORCE_ADD_ALL);
            if (Dm.truthy(update_id_name))
            {
                card.registered_name = human.real_name;
                card.update_label();
                await card.update_icon();
            }
        }
    }

    // tg: code/modules/clothing/outfits/vv_outfit.dm:136
    public override object get_json_data()
    {
        DmList dot = base.get_json_data() as DmList;
        dot["stored_access"] = stored_access;
        dot["update_id_name"] = update_id_name;
        DmList stripped_vv = Dm.list();
        foreach (object slot in Dm.each(vv_values))
        {
            DmList vedits = vv_values[slot] as DmList;
            DmList stripped_edits = Dm.list();
            foreach (object edit in Dm.each(vedits))
                if (istext(vedits[edit]) || isnum(vedits[edit]) || vedits[edit] == null)
                    stripped_edits[edit] = vedits[edit];
            if (stripped_edits.len > 0)
                stripped_vv[slot] = stripped_edits;
        }
        dot["vv_values"] = stripped_vv;
        return dot;
    }

    // tg: code/modules/clothing/outfits/vv_outfit.dm:151
    public override object load_from(DmList outfit_data = null)
    {
        object dot = base.load_from(outfit_data);
        stored_access = outfit_data["stored_access"] as DmList;
        vv_values = outfit_data["vv_values"] as DmList;
        update_id_name = Dm.num(outfit_data["update_id_name"]);
        return dot;
    }
}

public static partial class GlobalProcs
{
    //Temporary/Internal stuff, do not copy these.
    private static readonly ImmutableArray<string> collect_vv_ignored_vars =
        ImmutableArray.Create("animate_movement", "datum_flags", "fingerprintslast", "layer", "plane", "screen_loc", "tip_timer", "vars", "x", "y", "z");

    // tg: code/modules/clothing/outfits/vv_outfit.dm:47
    public static DmList collect_vv(obj_item item)
    {
        if (item == null || !Dm.truthy(Dm.bitand(item.datum_flags, DF_VAR_EDITED)))
            return null;
        DmList vedits = Dm.list();
        foreach (object varname in Dm.each(Dm.var_names(item)))
        {
            if (!Dm.truthy(item.can_vv_get(varname)))
                continue;
            if (collect_vv_ignored_vars.Contains(Dm.str(varname)))
                continue;
            // the port's read-only members (dm_id, computed properties) could not be edited back onto the copy
            if (!Dm.var_writable(item, Dm.str(varname)))
                continue;
            object vval = Dm.get_var(item, Dm.str(varname));
            //Does it even work ?
            if (Dm.eq(vval, Dm.initial(item, Dm.str(varname))))
                continue;
            //Only text/numbers and icons variables to make it less weirdness prone.
            if (!istext(vval) && !isnum(vval) && !Dm.isicon(vval))
                continue;
            vedits[varname] = vval;
        }
        return vedits;
    }
}

public partial class mob_living_carbon_human
{
    // tg: code/modules/clothing/outfits/vv_outfit.dm:80
    public virtual async DmTask copy_outfit()
    {
        datum_outfit_varedit outfit = Dm.@new<datum_outfit_varedit>();

        //Copy equipment
        DmList result = Dm.list();
        int[] slots_to_check = { ITEM_SLOT_ICLOTHING, ITEM_SLOT_BACK, ITEM_SLOT_OCLOTHING, ITEM_SLOT_BELT, ITEM_SLOT_GLOVES, ITEM_SLOT_FEET, ITEM_SLOT_HEAD, ITEM_SLOT_MASK, ITEM_SLOT_NECK, ITEM_SLOT_EARS, ITEM_SLOT_EYES, ITEM_SLOT_ID, ITEM_SLOT_SUITSTORE, ITEM_SLOT_LPOCKET, ITEM_SLOT_RPOCKET };
        foreach (int slot in slots_to_check)
        {
            obj_item item = get_item_by_slot(slot) as obj_item;
            DmList vedits = collect_vv(item);
            if (vedits != null)
                result[Dm.text("[]", slot)] = vedits;
            if (item != null)
                outfit.set_equipment_by_slot(slot, item.type);
        }

        //Copy access
        outfit.stored_access = Dm.list();
        obj_item id_slot = get_item_by_slot(ITEM_SLOT_ID) as obj_item;
        if (id_slot != null)
        {
            Dm.combine(outfit.stored_access, id_slot.GetAccess());
            obj_item_card_id ID = id_slot.GetID() as obj_item_card_id;
            if (ID != null)
            {
                if (Dm.eq(ID.registered_name, real_name))
                    outfit.update_id_name = TRUE;
                if (ID.trim is datum trim_datum)
                    outfit.id_trim = trim_datum.type;
            }
        }
        //Copy hands
        if (held_items.len >= 2) //Not in the mood to let outfits transfer amputees
        {
            obj_item left_hand = held_items[1] as obj_item;
            obj_item right_hand = held_items[2] as obj_item;
            if (left_hand != null)
            {
                outfit.l_hand = left_hand.type;
                DmList vedits = collect_vv(left_hand);
                if (vedits != null)
                    result["LHAND"] = vedits;
            }
            if (right_hand != null)
            {
                outfit.r_hand = right_hand.type;
                // DEVIATION(DV1512): tg collects the left hand's edits here (a copy-paste slip); the right hand's own are kept
                DmList vedits = collect_vv(right_hand);
                if (vedits != null)
                    result["RHAND"] = vedits;
            }
        }
        outfit.vv_values = result;
        //Copy backpack contents if exist.
        obj_item backpack = get_item_by_slot(ITEM_SLOT_BACK) as obj_item;
        if (backpack?.atom_storage != null)
        {
            DmList bp_stuff = backpack.atom_storage.return_inv(recursive: FALSE) as DmList;
            DmList typecounts = Dm.list();
            foreach (obj_item backpack_item in Dm.each<obj_item>(bp_stuff))
                typecounts[backpack_item.type] = Dm.num(typecounts[backpack_item.type]) + 1;
            outfit.backpack_contents = typecounts;
            //TODO : Copy varedits from backpack stuff too.
        }
        //Copy implants
        outfit.implants = Dm.list();
        foreach (obj_item_implant implant in Dm.each<obj_item_implant>(implants))
            Dm.combine(outfit.implants, implant.type);
        //Copy to outfit cache
        object outfit_name = await stripped_input(usr, "Enter the outfit name");
        outfit.name = Dm.str(outfit_name);
        Dm.append(ref GLOB.custom_outfits, outfit);
        to_chat(usr, "Outfit registered, use select equipment to equip it.");
    }
}
