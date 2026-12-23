// Translated from tgstation (snapshot 1d99bd7f): code/modules/power/apc/apc_contextual_tips.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_power_apc_apc_contextual_tips;

namespace Anomaly.Core.Tg;

// M7 slice 3 (the APC): the whole file.

// tg: code/modules/power/apc/apc_contextual_tips.dm:1
public partial class obj_machinery_power_apc : obj_machinery_power
{
    // tg: code/modules/power/apc/apc_contextual_tips.dm:1
    public override object add_context(atom source = null, DmList context = null, obj_item held_item = null, mob user = null)
    {
        object dot = null;
        dot = base.add_context(source, context, held_item, user);

        if (isAI(user) || iscyborg(user))
        {
            context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.open_ui);
            context[SCREENTIP_CONTEXT_RMB] = Dm.truthy(locked) ? I18n.T(Tx.unlock) : I18n.T(Tx.@lock);
            context[SCREENTIP_CONTEXT_CTRL_LMB] = Dm.truthy(operating) ? I18n.T(Tx.disable_power) : I18n.T(Tx.enable_power);
            context[SCREENTIP_CONTEXT_SHIFT_LMB] = Dm.truthy(lighting) ? I18n.T(Tx.disable_lights) : I18n.T(Tx.enable_lights);
            context[SCREENTIP_CONTEXT_ALT_LMB] = Dm.truthy(equipment) ? I18n.T(Tx.disable_equipment) : I18n.T(Tx.enable_equipment);
            context[SCREENTIP_CONTEXT_CTRL_SHIFT_LMB] = Dm.truthy(environ) ? I18n.T(Tx.disable_environment) : I18n.T(Tx.enable_environment);
        }

        else if (held_item == null)
        {
            if (opened == APC_COVER_CLOSED)
                context[SCREENTIP_CONTEXT_RMB] = Dm.truthy(locked) ? I18n.T(Tx.unlock) : I18n.T(Tx.@lock);
            else if (opened == APC_COVER_OPENED && cell != null)
                context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.remove_cell);
        }

        else if (Dm.eq(held_item.tool_behaviour, TOOL_CROWBAR))
        {
            if (opened == APC_COVER_CLOSED)
                context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.open_the_cover);
            else if ((opened == APC_COVER_OPENED && has_electronics == APC_ELECTRONICS_SECURED) && !Dm.truthy(Dm.bitand(machine_stat, BROKEN)))
                context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.close_and_lock);
            else if (Dm.truthy(malfhack) || Dm.truthy(Dm.bitand(machine_stat, Dm.bitor(BROKEN, EMAGGED))))
                context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.remove_damaged_board);
            else
                context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.remove_board);
        }

        else if (Dm.eq(held_item.tool_behaviour, TOOL_SCREWDRIVER))
        {
            if (opened == APC_COVER_CLOSED)
                context[SCREENTIP_CONTEXT_LMB] = Dm.truthy(panel_open) ? I18n.T(Tx.unexpose_wires) : I18n.T(Tx.expose_wires);
            else if (cell != null && opened == APC_COVER_OPENED)
                context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.remove_cell);
            else if (has_electronics == APC_ELECTRONICS_INSTALLED)
                context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.fasten_the_board);
            else if (has_electronics == APC_ELECTRONICS_SECURED)
                context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.unfasten_the_board);
        }

        else if (Dm.eq(held_item.tool_behaviour, TOOL_WIRECUTTER))
        {
            if (terminal != null && opened == APC_COVER_OPENED)
                context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.dismantle_wire_terminal);
        }

        else if (Dm.eq(held_item.tool_behaviour, TOOL_WELDER))
        {
            if (opened == APC_COVER_OPENED && !Dm.truthy(has_electronics))
                context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.disassemble_the_apc);
        }

        else if (held_item is obj_item_stock_parts_power_store_battery && opened == APC_COVER_OPENED)
            context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.insert_battery);

        else if (held_item is obj_item_stack_cable_coil && opened == APC_COVER_OPENED)
            context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.create_wire_terminal);

        else if (held_item is obj_item_electronics_apc && opened == APC_COVER_OPENED)
            context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.insert_board);

        else if (held_item is obj_item_electroadaptive_pseudocircuit && opened == APC_COVER_OPENED)
        {
            if (!Dm.truthy(has_electronics))
                context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.insert_an_apc_board);
            else if (cell == null)
                context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.insert_a_battery);
        }

        else if (held_item is obj_item_wallframe_apc)
            context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.replace_damaged_frame);

        return CONTEXTUAL_SCREENTIP_SET;
    }
}
