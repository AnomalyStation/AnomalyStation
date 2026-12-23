// Translated from tgstation (snapshot 1d99bd7f): code/modules/buildmode/submodes/delete.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_buildmode_submodes_delete;

namespace Anomaly.Core.Tg;

// The whole file. The two world loops of tg (strict type, type and subtypes) are one loop here with the test chosen first.

// tg: code/modules/buildmode/submodes/delete.dm:1
public partial class datum_buildmode_mode_delete : datum_buildmode_mode
{
    // tg: code/modules/buildmode/submodes/delete.dm:4
    public override void show_help(client builder = null)
    {
        to_chat(builder, span_purple(boxed_message(
            I18n.T(Tx.left_mouse_button_on_obj_turf_mob,
                span_bold(I18n.T(Tx.delete_an_object)), span_bold(I18n.T(Tx.delete_all_objects_of_a_type))))));
    }

    // tg: code/modules/buildmode/submodes/delete.dm:10
    public override async DmTask<object> handle_click(client c = null, object @params = null, object @object = null)
    {
        DmList modifiers = params2list(@params);

        if (Dm.truthy(LAZYACCESS(modifiers, LEFT_CLICK)))
        {
            if (isturf(@object))
            {
                var T = (turf)@object;
                await T.ScrapeAway(flags: CHANGETURF_INHERIT_AIR);
            }
            else if (isatom(@object))
                qdel(@object);
        }

        if (Dm.truthy(LAZYACCESS(modifiers, RIGHT_CLICK)))
        {
            if (Dm.truthy(check_rights(R_DEBUG | R_SERVER))) //Prevents buildmoded non-admins from breaking everything.
            {
                if (isturf(@object))
                    return null;
                var deleting = (atom)@object;
                object action_type = await tgui_alert(usr, I18n.T(Tx.strict_type_or_type_and_all_subtypes, deleting.type), null, Dm.list("Strict type", "Type and subtypes", "Cancel"));
                if (Dm.eq(action_type, "Cancel") || !Dm.truthy(action_type) || bm_stale())
                    return null;

                if (!Dm.eq(await tgui_alert(usr, I18n.T(Tx.are_you_really_sure_you_want_to, deleting.type), null, Dm.list("Yes", "No")), "Yes") || bm_stale())
                    return null;

                if (!Dm.eq(await tgui_alert(usr, I18n.T(Tx.second_confirmation_required_delete), null, Dm.list("Yes", "No")), "Yes") || bm_stale() || !Dm.truthy(check_rights(R_DEBUG | R_SERVER)))
                    return null;

                Type O_type = deleting.type;
                bool strict = Dm.eq(action_type, "Strict type");
                float i = 0;
                foreach (atom Obj in Dm.each<atom>(world))
                {
                    if (strict ? Obj.type == O_type : istype(Obj, O_type))
                    {
                        i++;
                        qdel(Obj);
                    }
                    CHECK_TICK();
                }
                if (i == 0)
                {
                    to_chat(usr, I18n.T(Tx.no_instances_of_this_type_exist));
                    return null;
                }
                if (strict)
                {
                    log_admin(Dm.text("[] deleted all instances of type [] ([] instances deleted) ", key_name(usr), O_type, i));
                    message_admins(span_notice(Dm.text("[] deleted all instances of type [] ([] instances deleted) ", key_name(usr), O_type, i)));
                }
                else
                {
                    log_admin(Dm.text("[] deleted all instances of type or subtype of [] ([] instances deleted) ", key_name(usr), O_type, i));
                    message_admins(span_notice(Dm.text("[] deleted all instances of type or subtype of [] ([] instances deleted) ", key_name(usr), O_type, i)));
                }
            }
        }
        return null;
    }
}
