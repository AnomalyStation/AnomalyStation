// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/items/devices/blood_scanner.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_items_devices_blood_scanner;

namespace Anomaly.Core.Tg;

// Gaps DV2 (D333): the file whole. The hemoanalytic scanner: two seconds of a needle in the patient's limb read their blood type and
// warn of hypoxia, low blood, toxins, eigenstasium, the Midas hexes, the penthrite revival, high blood pressure and immunodeficiency
// (the left click), or list the medicines in their blood (the right click); a patient who moves off the needle tears a pinprick
// wound a quarter of the time. The var block is generated (D111).

///Pricks people with a big needle and gives the user a bunch of info about bloodtype, tox damage, other such stuff. if you fuck up it stabs the guy a bit.
// tg: code/game/objects/items/devices/blood_scanner.dm:2
public partial class obj_item_blood_scanner : obj_item
{
    // tg: code/game/objects/items/devices/blood_scanner.dm:20
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!Dm.truthy(usable_check(person_scanning: user, scanee: interacting_with)))
            return NONE;
        mob_living_carbon poked_guy = (mob_living_carbon)interacting_with;
        obj_item_bodypart poked_bit = poked_guy.get_bodypart(check_zone(user.zone_selected) as string) as obj_item_bodypart;
        if (!Dm.truthy(poked_bit))
            return null;
        user.visible_message(span_notice(I18n.T(Tx.pricks_with, user, poked_guy, this)), span_notice(I18n.T(Tx.you_begin_scanning_with, poked_guy, this)), ignored_mobs: poked_guy);
        to_chat(poked_guy, span_notice(I18n.T(Tx.slides_the_needle_of_into_your_and, user, this, poked_bit)));
        object success = await do_after(user, 2 * SECONDS, poked_guy);
        if (Dm.truthy(success))
            scan_blood(scanner: user, scanned_person: poked_guy);
        else
        {
            if (prob(25))
                await regret(stabber: user, stabbed: poked_guy, to_stab: poked_bit);
            return null;
        }

        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/game/objects/items/devices/blood_scanner.dm:39
    public override async DmTask<object> interact_with_atom_secondary(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!Dm.truthy(usable_check(person_scanning: user, scanee: interacting_with)))
            return NONE;
        mob_living_carbon poked_guy = (mob_living_carbon)interacting_with;
        obj_item_bodypart poked_bit = poked_guy.get_bodypart(check_zone(user.zone_selected) as string) as obj_item_bodypart;
        user.visible_message(span_notice(I18n.T(Tx.pricks_with, user, poked_guy, this)), span_notice(I18n.T(Tx.you_begin_scanning_with, poked_guy, this)), ignored_mobs: poked_guy);
        to_chat(poked_guy, span_notice(I18n.T(Tx.slides_the_needle_of_into_your_and, user, this, poked_bit)));
        object success = await do_after(user, 2 * SECONDS, poked_guy);
        if (Dm.truthy(success))
            chemscan(user, poked_guy, reagent_types_to_check: typeof(datum_reagent_medicine));
        else
        {
            if (prob(25))
                await regret(stabber: user, stabbed: poked_guy, to_stab: poked_bit);
            return null;
        }

        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/game/objects/items/devices/blood_scanner.dm:57
    public virtual void scan_blood(mob_living scanner = null, mob_living_carbon scanned_person = null)
    {
        object render_list = Dm.list();
        object oxy_loss = scanned_person.get_oxy_loss();
        object tox_loss = scanned_person.get_tox_loss();
        Dm.append(ref render_list, span_info(I18n.T(Tx.you_read_the_s_screen, this)));
        Dm.append(ref render_list, I18n.T(Tx.blood_type, scanned_person?.dna?.blood_type));
        if (Dm.num(oxy_loss) > 50)//if they have knockout levels of suffocation damage
            Dm.append(ref render_list, I18n.T(Tx.warning_hypoxic_blood_oxygen_levels));
        if (Dm.num(scanned_person.get_blood_volume(apply_modifiers: TRUE)) <= BLOOD_VOLUME_SAFE)
            Dm.append(ref render_list, I18n.T(Tx.warning_dangerously_low_blood_flow));
        if (Dm.num(tox_loss) > 10)
            Dm.append(ref render_list, I18n.T(Tx.warning_toxic_buildup_detected_in_bloods));
        if (Dm.truthy(scanned_person.has_status_effect(typeof(datum_status_effect_eigenstasium))))
            Dm.append(ref render_list, I18n.T(Tx.warning_dimensional_instability_detected));
        if (Dm.truthy(scanned_person.has_reagent(typeof(datum_reagent_gold_cursed))) || Dm.truthy(scanned_person.has_status_effect(typeof(datum_status_effect_midas_blight))))
            Dm.append(ref render_list, I18n.T(Tx.warning_hemo_aurificating_hexes_present)); //can it detect normal things? barely. But ancient greed-cursed magicks? Spot on.
        if (HAS_TRAIT_FROM(scanned_person, TRAIT_NODEATH, typeof(datum_reagent_inverse_penthrite)))
            Dm.append(ref render_list, I18n.T(Tx.warning_frankensteinian_revivification_i)); //patient is currently an immortal drug-zombie
        if (Dm.truthy(scanned_person.has_status_effect(typeof(datum_status_effect_high_blood_pressure))))
            Dm.append(ref render_list, I18n.T(Tx.warning_dangerously_high_blood_pressure));
        if (HAS_TRAIT(scanned_person, TRAIT_IMMUNODEFICIENCY))
            Dm.append(ref render_list, I18n.T(Tx.warning_low_immune_cell_concentration)); //it doe
        to_chat(scanner, boxed_message(Dm.jointext(render_list, "")), type: MESSAGE_TYPE_INFO);
    }

    // tg: code/game/objects/items/devices/blood_scanner.dm:81
    public virtual async DmTask regret(mob_living stabber = null, mob_living stabbed = null, obj_item_bodypart to_stab = null)
    {
        if (to_stab != null)
            await to_stab.force_wound_upwards(typeof(datum_wound_pierce_bleed_moderate_needle_fail), wound_source: I18n.T(Tx.idiot_moved_with_a_needle_in_them));
        stabber.visible_message(span_warning(I18n.T(Tx.s_needle_is_ripped_out_tearing_a, this, stabbed, to_stab)), span_warning(I18n.T(Tx.damnit_the_needle_is_torn_out_making, stabbed.p_their(), to_stab)), ignored_mobs: stabbed);
        to_chat(stabbed, span_userdanger(I18n.T(Tx.owww_the_needle_of_is_ripped_out, this, to_stab)));
    }

    // tg: code/game/objects/items/devices/blood_scanner.dm:86
    public virtual object usable_check(mob_living person_scanning = null, atom scanee = null)
    {
        if (!isliving(scanee))
            return FALSE;
        if (scanee is not mob_living_carbon)
        {
            to_chat(person_scanning, span_warning(I18n.T(Tx.is_incompatible, this)));
            return FALSE;
        }
        if (!Dm.truthy(person_scanning.can_read(this)) || Dm.truthy(person_scanning.is_blind()))
        {
            to_chat(person_scanning, span_warning(I18n.T(Tx.you_are_unable_to_read_s_screen, this)));
            return FALSE;
        }
        return TRUE;
    }
}
