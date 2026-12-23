// Translated from tgstation (snapshot 1d99bd7f): code/modules/transport/admin.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_transport_admin;

namespace Anomaly.Core.Tg;

// tg: code/modules/transport/admin.dm:1  ADMIN_VERB(reset_tram, R_DEBUG|R_ADMIN, "Reset Tram", "Reset a tram controller or its contents.", ADMIN_CATEGORY_DEBUG)
public partial class datum_admin_verb_reset_tram : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        datum_transport_controller_linear_tram broken_controller = null;
        object selected_transport_id = await tgui_input_list(user, "Which tram?", "Off the rails", SStransport.debug_tram_list);
        if (selected_transport_id == null)
            return;
        object reset_type = await tgui_input_list(user, "How hard of a reset?", "How bad is it screwed up", Dm.list("Clear Tram Contents", "Controller", "Controller and Contents", "Delete Datum", "Cancel"));

        if (reset_type == null || Dm.eq(reset_type, "Cancel"))
            return;

        foreach (datum_transport_controller_linear_tram transport in Dm.each<datum_transport_controller_linear_tram>(SStransport.transports_by_type[TRANSPORT_TYPE_TRAM]))
        {
            if (Dm.eq(transport.specific_transport_id, selected_transport_id))
            {
                broken_controller = transport;
                break;
            }
        }

        if (broken_controller == null)
        {
            to_chat(user, span_warning(I18n.T(Tx.couldnt_find_a_transport_controller_datu, selected_transport_id)));
            return;
        }

        if (Dm.eq(reset_type, "Clear Tram Contents"))
        {
            object selection = await tgui_alert(user, "Include player mobs in the clearing?", Dm.text("Contents reset []", selected_transport_id), Dm.list("Contents", "Contents and Players", "Cancel"));
            if (Dm.eq(selection, "Contents"))
            {
                broken_controller.reset_lift_contents(foreign_objects: TRUE, foreign_non_player_mobs: TRUE, consider_player_mobs: FALSE);
                message_admins(Dm.text("[] performed a contents reset of tram ID [].", key_name_admin(user), selected_transport_id));
                log_transport(Dm.text("TC: []: [] performed a contents reset.", selected_transport_id, key_name_admin(user)));
            }
            else if (Dm.eq(selection, "Contents and Players"))
            {
                broken_controller.reset_lift_contents(foreign_objects: TRUE, foreign_non_player_mobs: TRUE, consider_player_mobs: TRUE);
                message_admins(Dm.text("[] performed a contents and player mob reset of tram ID [].", key_name_admin(user), selected_transport_id));
                log_transport(Dm.text("TC: []: [] performed a contents and player mob reset.", selected_transport_id, key_name_admin(user)));
            }
            else
                return;
        }
        else if (Dm.eq(reset_type, "Controller"))
        {
            log_transport(Dm.text("TC: []: [] performed a controller reset, force operational.", selected_transport_id, key_name_admin(user)));
            message_admins(Dm.text("[] performed a controller reset of tram ID [].", key_name_admin(user), selected_transport_id));
            broken_controller.set_operational(TRUE);
            broken_controller.reset_position();
        }
        else if (Dm.eq(reset_type, "Controller and Contents"))
        {
            object selection = await tgui_alert(user, "Include player mobs in the clearing?", Dm.text("Contents reset []", selected_transport_id), Dm.list("Contents", "Contents and Players", "Cancel"));
            if (Dm.eq(selection, "Contents"))
            {
                message_admins(Dm.text("[] performed a contents and controller reset of tram ID [].", key_name_admin(user), selected_transport_id));
                log_transport(Dm.text("TC: []: [] performed a contents reset. Controller reset, force operational.", selected_transport_id, key_name_admin(user)));
                broken_controller.reset_lift_contents(foreign_objects: TRUE, foreign_non_player_mobs: TRUE, consider_player_mobs: FALSE);
            }
            else if (Dm.eq(selection, "Contents and Players"))
            {
                message_admins(Dm.text("[] performed a contents/player/controller reset of tram ID [].", key_name_admin(user), selected_transport_id));
                log_transport(Dm.text("TC: []: [] performed a contents and player mob reset. Controller reset, force operational.", selected_transport_id, key_name_admin(user)));
                broken_controller.reset_lift_contents(foreign_objects: TRUE, foreign_non_player_mobs: TRUE, consider_player_mobs: TRUE);
            }
            else
                return;

            broken_controller.set_operational(TRUE);
            broken_controller.reset_position();
        }
        else if (Dm.eq(reset_type, "Delete Datum"))
        {
            object confirm = await tgui_alert(user, Dm.text("Deleting [] will make it unrecoverable this round. Are you sure?", selected_transport_id), Dm.text("Delete tram ID []", selected_transport_id), Dm.list("Yes", "Cancel"));
            if (!Dm.eq(confirm, "Yes"))
                return;

            obj_machinery_transport_tram_controller tram_cabinet = broken_controller.paired_cabinet;
            if (tram_cabinet != null)
            {
                tram_cabinet.controller_datum = null;
                tram_cabinet.update_appearance();
            }

            broken_controller.cycle_doors(CYCLE_OPEN, BYPASS_DOOR_CHECKS);
            broken_controller.estop();
            qdel(broken_controller);
            message_admins(Dm.text("[] performed a datum delete of tram ID [].", key_name_admin(user), selected_transport_id));
        }
        await DmTask.CompletedTask;
    }
}
