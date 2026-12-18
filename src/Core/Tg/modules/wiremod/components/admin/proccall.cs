// Translated from tgstation (snapshot 1d99bd7f): code/modules/wiremod/components/admin/proccall.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file; its ProcCallMenu window is the client's ProcCallMenu. The var block is generated.

/**
 * # Proc Call Component
 *
 * A component that calls a proc on an object and outputs the return value
 */
// tg: code/modules/wiremod/components/admin/proccall.dm:11
public partial class obj_item_circuit_component_proccall : obj_item_circuit_component
{
    // tg: code/modules/wiremod/components/admin/proccall.dm:1-2  #define COMP_PROC_GLOBAL, COMP_PROC_OBJECT
    private const string COMP_PROC_GLOBAL = "Global";
    private const string COMP_PROC_OBJECT = "Object";

    // tg: code/modules/wiremod/components/admin/proccall.dm:36
    public override async DmTask ui_perform_action(mob user = null, object action = null)
    {
        if (Dm.eq(action, "configure"))
            await interact(user);
    }

    // tg: code/modules/wiremod/components/admin/proccall.dm:40
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        ui = await SStgui.try_update_ui(user, this, ui) as datum_tgui;
        if (ui == null)
        {
            ui = Dm.@new<datum_tgui>(user, this, "ProcCallMenu", "ProcCall Configuration Menu");
            await ui.open();
            ui.set_autoupdate(FALSE);
        }
        return null;
    }

    // tg: code/modules/wiremod/components/admin/proccall.dm:47
    public override void populate_options()
    {
        proccall_options = add_option_port("Proccall Options", Dm.list(COMP_PROC_OBJECT, COMP_PROC_GLOBAL)) as datum_port_input_option;
    }

    // tg: code/modules/wiremod/components/admin/proccall.dm:55
    public override async DmTask populate_ports()
    {
        entity = add_input_port("Target", PORT_TYPE_DATUM, order: 0.5f) as datum_port_input;
        proc_name = add_input_port("Proc Name", PORT_TYPE_STRING) as datum_port_input;

        output_value = add_output_port("Output Value", PORT_TYPE_ANY) as datum_port_output;
    }

    // tg: code/modules/wiremod/components/admin/proccall.dm:61
    public override void pre_input_received(datum_port_input port = null)
    {
        if (Dm.eq(proccall_options.value, COMP_PROC_GLOBAL))
        {
            if (entity != null)
            {
                remove_input_port(entity);
                entity = null;
            }
        }
        else if (entity == null)
            entity = add_input_port("Target", PORT_TYPE_DATUM, order: 0.5f) as datum_port_input;
    }

    // tg: code/modules/wiremod/components/admin/proccall.dm:69
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList dot = Dm.list();
        DmList input_ports = Dm.list();
        foreach (datum_port_input port in Dm.each<datum_port_input>(arguments))
        {
            Dm.append(input_ports, Dm.list(Dm.list(
                Dm.kv("name", port.name),
                Dm.kv("color", port.color),
                Dm.kv("datatype", port.datatype))));
        }
        dot["input_ports"] = input_ports;

        dot["expected_output"] = output_value.datatype;
        dot["expected_output_color"] = output_value.color;

        dot["resolve_weakref"] = resolve_weakref;
        return dot;
    }

    // tg: code/modules/wiremod/components/admin/proccall.dm:85
    public override async DmTask<object> ui_static_data(mob user = null)
    {
        DmList dot = Dm.list();
        dot["possible_types"] = GLOB.wiremod_fundamental_types;
        return dot;
    }

    // tg: code/modules/wiremod/components/admin/proccall.dm:90
    public override async DmTask<object> ui_status(mob user = null, datum_ui_state state = null)
    {
        if (!Dm.truthy(check_rights_for(user.client, R_VAREDIT)))
            return UI_CLOSE;
        return UI_INTERACTIVE;
    }

    // tg: code/modules/wiremod/components/admin/proccall.dm:95
    public override void save_data_to_list(DmList component_data = null)
    {
        base.save_data_to_list(component_data);
        DmList input_ports = Dm.list();
        foreach (datum_port_input port in Dm.each<datum_port_input>(arguments))
        {
            Dm.append(input_ports, Dm.list(Dm.list(
                Dm.kv("name", port.name),
                Dm.kv("datatype", port.datatype))));
        }
        component_data["input_ports"] = input_ports;
        component_data["expected_output_type"] = output_value.datatype;
        component_data["resolve_weakref"] = resolve_weakref;
    }

    // tg: code/modules/wiremod/components/admin/proccall.dm:107
    public override async DmTask load_data_from_list(DmList component_data = null)
    {
        if (component_data["resolve_weakref"] != null)
            resolve_weakref = Dm.num(component_data["resolve_weakref"]);
        if (Dm.truthy(component_data["expected_output_type"]))
            output_value.set_datatype(component_data["expected_output_type"]);
        foreach (DmList data in Dm.each_cast<DmList>(component_data["input_ports"] as DmList))
            arguments.Add(add_input_port(data["name"], data["datatype"]));
        await base.load_data_from_list(component_data);
    }

    // tg: code/modules/wiremod/components/admin/proccall.dm:116
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(dot))
            return dot;

        dot = TRUE;
        switch (Dm.str(action))
        {
            case "set_expected_output":
            {
                object new_type = @params["datatype"];
                if (!Dm.@in(new_type, GLOB.wiremod_fundamental_types))
                    return dot;
                output_value.set_datatype(new_type);
                break;
            }
            case "resolve_weakref":
                resolve_weakref = Dm.truthy(resolve_weakref) ? FALSE : TRUE;
                break;
            case "add_argument":
                arguments.Add(add_input_port(Dm.text("Port []", length(arguments)), PORT_TYPE_ANY));
                break;
            case "remove_argument":
            {
                float index = round(Dm.num(text2num(@params["index"])));
                if (index < 1 || index > length(arguments))
                    return dot;
                remove_input_port(arguments[(int)index] as datum_port_input);
                arguments.Splice(index, index + 1);
                break;
            }
            case "rename_argument":
            {
                float index = round(Dm.num(text2num(@params["index"])));
                if (index < 1 || index > length(arguments))
                    return dot;
                var argument = arguments[(int)index] as datum_port_input;
                argument.name = Dm.str(trim(Dm.copytext(@params["name"] as string, 1, PORT_MAX_NAME_LENGTH)));
                SStgui.update_uis(parent);
                break;
            }
            case "set_argument_datatype":
            {
                float index = round(Dm.num(text2num(@params["index"])));
                if (index < 1 || index > length(arguments))
                    return dot;
                var argument = arguments[(int)index] as datum_port_input;
                object new_type = @params["datatype"];
                if (!Dm.@in(new_type, GLOB.wiremod_fundamental_types))
                    return dot;
                argument.set_datatype(new_type);
                break;
            }
        }
        return dot;
    }

    // tg: code/modules/wiremod/components/admin/proccall.dm:158
    public override object input_received(datum_port_input port = null, DmList return_values = null)
    {
        object called_on;
        if (Dm.eq(proccall_options.value, COMP_PROC_OBJECT))
            called_on = entity.value;
        else
            called_on = GLOBAL_PROC;

        if (!Dm.truthy(called_on))
            return null;

        object to_invoke = proc_name.value;
        DmList @params = Dm.list();
        foreach (datum_port_input argument_port in Dm.each<datum_port_input>(arguments))
            Dm.append(@params, Dm.list(argument_port.value));

        if (!Dm.truthy(to_invoke))
            return null;

        if (!Dm.eq(called_on, GLOBAL_PROC) && !AdminProcs.HasCall(called_on, Dm.str(to_invoke)))
            return null;

        if (Dm.truthy(resolve_weakref))
            @params = recursive_list_resolve(@params) as DmList;

        log_admin_circuit(Dm.text("[] proccalled '[]' on [] with params \\[[]\\].", parent.get_creator(), to_invoke, called_on, @params.Join(", ")));
        Waiting.Detach(do_proccall(called_on, to_invoke, @params));
        return null;
    }

    // tg: code/modules/wiremod/components/admin/proccall.dm:187
    public virtual async DmTask do_proccall(object called_on = null, object to_invoke = null, DmList @params = null)
    {
        object result = await HandleUserlessProcCall(parent.get_creator(), called_on, to_invoke, @params);
        output_value.set_output(result);
    }
}
