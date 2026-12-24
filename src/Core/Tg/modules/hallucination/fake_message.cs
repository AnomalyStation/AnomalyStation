// Translated from tgstation (snapshot 1d99bd7f): code/modules/hallucination/fake_message.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_hallucination_fake_message;

namespace Anomaly.Core.Tg;

// M8 slice G (D187): the whole file. The var block is generated (D111).

// tg: code/modules/hallucination/fake_message.dm:1
public partial class datum_hallucination_message : datum_hallucination
{
    // tg: code/modules/hallucination/fake_message.dm:5
    public override async DmTask<object> start()
    {
        if (IS_UNCONSCIOUS(hallucinator))
            return FALSE;

        DmList nearby_humans = Dm.list();
        bool adjacent_to_us = false;
        mob_living_carbon_human suspicious_personnel = null;
        foreach (mob_living_carbon_human nearby_human in Dm.each<mob_living_carbon_human>(oview(7, hallucinator)))
        {
            if (get_dist(nearby_human, hallucinator) <= 1)
            {
                suspicious_personnel = nearby_human;
                adjacent_to_us = true;
                break;
            }
            Dm.append(nearby_humans, nearby_human);
        }

        if (suspicious_personnel == null && length(nearby_humans) != 0)
            suspicious_personnel = pick(nearby_humans) as mob_living_carbon_human;

        DmList message_pool = Dm.list();
        if (suspicious_personnel != null)
        {
            if (adjacent_to_us)
                message_pool[span_warning(I18n.T(Tx.you_feel_a_tiny_prick))] = 5;

            obj_item_storage equipped_backpack = suspicious_personnel.get_item_by_slot(ITEM_SLOT_BACK) as obj_item_storage;
            if (equipped_backpack != null)
            {
                // in the future, this could / should be de-harcoded and
                // just draw from a pool uplink, theft, and antag item typepaths
                Type stashed_item = pick(
                    typeof(obj_item_blueprints),
                    typeof(obj_item_assembly_flash),
                    typeof(obj_item_card_id_advanced_gold_captains_spare),
                    typeof(obj_item_card_emag),
                    typeof(obj_item_circular_saw),
                    typeof(obj_item_codex_cicatrix),
                    typeof(obj_item_grenade_c4),
                    typeof(obj_item_gun_ballistic_revolver),
                    typeof(obj_item_gun_energy_e_gun_hos),
                    typeof(obj_item_gun_energy_laser_captain),
                    typeof(obj_item_gun_energy_recharge_ebow),
                    typeof(obj_item_gun_syringe_syndicate),
                    typeof(obj_item_hand_tele),
                    typeof(obj_item_melee_baton_security),
                    typeof(obj_item_melee_cultblade_dagger),
                    typeof(obj_item_melee_energy),
                    typeof(obj_item_powersink), //this is a bulky item what
                    typeof(obj_item_reagent_containers_hypospray_cmo),
                    typeof(obj_item_spellbook)) as Type;
                message_pool[span_notice(I18n.T(Tx.puts_the_into, suspicious_personnel, Dm.initial(stashed_item, (obj_item p) => p.name), equipped_backpack))] = 5;
            }

            message_pool[I18n.T(Tx.text, span_bold(I18n.T(Tx.text_2, suspicious_personnel)), pick("sneezes", "coughs"))] = 1;
        }

        message_pool[span_notice(I18n.T(Tx.you_hear_something_squeezing_through_the))] = 1;

        message_pool[span_warning(I18n.T(Tx.your_itches, pick("arm", "leg", "back", "head")))] = 1;
        message_pool[span_warning(I18n.T(Tx.you_feel, pick("hot", "cold", "dry", "wet", "woozy", "faint")))] = 1;
        message_pool[span_warning(I18n.T(Tx.your_stomach_rumbles))] = 1;
        message_pool[span_warning(I18n.T(Tx.your_head_hurts))] = 1;
        message_pool[span_warning(I18n.T(Tx.you_hear_a_faint_buzz_in_your))] = 1;

        if (prob(10))
        {
            message_pool[span_warning(I18n.T(Tx.behind_you))] = 1;
            message_pool[span_warning(I18n.T(Tx.you_hear_a_faint_laughter))] = 1;
            message_pool[span_warning(I18n.T(Tx.you_hear_skittering_on_the_ceiling))] = 1;
            message_pool[span_warning(I18n.T(Tx.you_see_an_inhumanly_tall_silhouette_mov))] = 2;
        }

        if (prob(30))
        {
            object some_help = pick_list_replacements(HALLUCINATION_FILE, "advice");
            message_pool[some_help] = 4;
        }

        object chosen = pick_weight(message_pool);
        feedback_details += Dm.text("Message: []", chosen);
        to_chat(hallucinator, chosen);
        qdel(this);
        return TRUE;
    }
}
