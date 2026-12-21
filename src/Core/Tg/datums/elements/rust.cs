// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/rust.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The rust element (hydrogen peroxide rusting a wall or plating: the rust overlay, the examine line, burned off with a welder or
// scraped off, washed off by space cola, no floor tiles on it) and the heretic's rust (its corruption of whoever walks on it).
// The var block is generated.

/**
 * Adding this element to an atom will have it automatically render an overlay.
 * The overlay can be specified in new as the first paramter; if not set it defaults to rust_overlay's rust_default
 */
// tg: code/datums/elements/rust.dm:5
public partial class datum_element_rust : datum_element
{
    // tg: code/datums/elements/rust.dm:11
    [DmParams("target", "rust_icon", "rust_icon_state")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object rust_icon = Dm.arg(__extra, 0) ?? Dm.resource("icons/effects/rust_overlay.dmi");
        object rust_icon_state = Dm.arg(__extra, 1) ?? "rust_default";
        object dot = await base.Attach(target, __extra);
        if (!isatom(target))
            return ELEMENT_INCOMPATIBLE;
        var target_atom = (atom)target;
        if (rust_overlay == null)
            rust_overlay = image(rust_icon, rust_icon_state);
        ADD_TRAIT(target_atom, TRAIT_RUSTY, ELEMENT_TRAIT(type));
        RegisterSignal(target_atom, COMSIG_ATOM_UPDATE_OVERLAYS, nameof(apply_rust_overlay));
        RegisterSignal(target_atom, COMSIG_ATOM_EXAMINE, nameof(handle_examine));
        RegisterSignal(target_atom, COMSIG_ATOM_ITEM_INTERACTION, nameof(on_interaction));
        RegisterSignals(target_atom, Dm.list(COMSIG_ATOM_SECONDARY_TOOL_ACT(TOOL_WELDER), COMSIG_ATOM_SECONDARY_TOOL_ACT(TOOL_RUSTSCRAPER)), nameof(secondary_tool_act));
        RegisterSignal(target_atom, COMSIG_ATOM_EXPOSE_REAGENT, nameof(on_reagent_expose));
        // Unfortunately registering with parent sometimes doesn't cause an overlay update
        target_atom.update_appearance();
        return dot;
    }

    // tg: code/datums/elements/rust.dm:26
    public override object Detach(datum source = null, params object[] __extra)
    {
        object dot = base.Detach(source, __extra);
        var source_atom = (atom)source;
        UnregisterSignal(source_atom, COMSIG_ATOM_UPDATE_OVERLAYS);
        UnregisterSignal(source_atom, COMSIG_ATOM_EXAMINE);
        UnregisterSignal(source_atom, COMSIG_ATOM_ITEM_INTERACTION);
        UnregisterSignal(source_atom, Dm.list(COMSIG_ATOM_SECONDARY_TOOL_ACT(TOOL_WELDER), COMSIG_ATOM_SECONDARY_TOOL_ACT(TOOL_RUSTSCRAPER)));
        UnregisterSignal(source_atom, COMSIG_ATOM_EXPOSE_REAGENT);
        REMOVE_TRAIT(source_atom, TRAIT_RUSTY, ELEMENT_TRAIT(type));
        source_atom.update_appearance();
        return dot;
    }

    // tg: code/datums/elements/rust.dm:36
    [SignalHandler]
    public virtual void handle_examine(datum source = null, mob user = null, DmList examine_text = null)
    {
        Dm.append(ref examine_text, span_notice(I18n.T("[] is very rusty, you could probably <i>burn</i> or <i>scrape</i> it off, hell maybe even pour some <i>space cola</i> on it to remove the rust.", source)));
    }

    // tg: code/datums/elements/rust.dm:41
    [SignalHandler]
    public virtual void apply_rust_overlay(atom parent_atom = null, DmList overlays = null)
    {
        if (rust_overlay != null)
            Dm.append(ref overlays, rust_overlay);
    }

    /// Because do_after sleeps we register the signal here and defer via an async call
    // tg: code/datums/elements/rust.dm:48
    [SignalHandler]
    public virtual object secondary_tool_act(atom source = null, mob user = null, obj_item item = null)
    {
        Waiting.Detach(handle_tool_use(source, user, item)); // INVOKE_ASYNC(src, PROC_REF(handle_tool_use), source, user, item)
        return ITEM_INTERACT_BLOCKING;
    }

    /// We call this from secondary_tool_act because we sleep with do_after
    // tg: code/datums/elements/rust.dm:55
    public virtual async DmTask handle_tool_use(atom source = null, mob user = null, obj_item item = null)
    {
        object sw__1 = item.tool_behaviour;
        if (Dm.eq(sw__1, TOOL_WELDER))
        {
            if (!Dm.truthy(item.tool_start_check(user as mob_living, amount: 1)))
                return;
            user.balloon_alert(user, I18n.T("burning off rust..."));

            if (!Dm.truthy(await item.use_tool(source, user as mob_living, 5 * SECONDS)))
                return;
            user.balloon_alert(user, I18n.T("burned off rust"));
            Detach(source);
            return;
        }
        else if (Dm.eq(sw__1, TOOL_RUSTSCRAPER))
        {
            if (!Dm.truthy(item.tool_start_check(user as mob_living)))
                return;
            user.balloon_alert(user, I18n.T("scraping off rust..."));
            if (!Dm.truthy(await item.use_tool(source, user as mob_living, 2 * SECONDS)))
                return;
            user.balloon_alert(user, I18n.T("scraped off rust"));
            Detach(source);
            return;
        }
    }

    ///Immediately removes rust if exposed to space cola.
    // tg: code/datums/elements/rust.dm:81
    [SignalHandler]
    public virtual void on_reagent_expose(atom source = null, datum_reagent reagent_splashed = null, object reac_volume = null, object methods = null)
    {
        if (!istype(reagent_splashed, typeof(datum_reagent_consumable_space_cola)))
            return;
        if (Dm.truthy(Dm.bitand(methods, INHALE)))
            return;
        Detach(source);
    }

    /// Prevents placing floor tiles on rusted turf
    // tg: code/datums/elements/rust.dm:90
    [SignalHandler]
    public virtual object on_interaction(datum source = null, mob user = null, obj_item tool = null, object modifiers = null)
    {
        if (istype(tool, typeof(obj_item_stack_tile)) || istype(tool, typeof(obj_item_stack_rods)))
        {
            user.balloon_alert(user, I18n.T("floor too rusted!"));
            return ITEM_INTERACT_BLOCKING;
        }
        return null;
    }
}

/// For rust applied by heretics
// tg: code/datums/elements/rust.dm:97
public partial class datum_element_rust_heretic : datum_element_rust
{
    // tg: code/datums/elements/rust.dm:99
    [DmParams("target", "rust_icon", "rust_icon_state")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);
        if (Dm.eq(dot, ELEMENT_INCOMPATIBLE))
            return dot;
        RegisterSignal(target, COMSIG_ATOM_ENTERED, nameof(on_entered));
        RegisterSignal(target, COMSIG_ATOM_EXITED, nameof(on_exited));
        return dot;
    }

    // tg: code/datums/elements/rust.dm:106
    public override object Detach(datum source = null, params object[] __extra)
    {
        object dot = base.Detach(source, __extra);
        UnregisterSignal(source, COMSIG_ATOM_ENTERED);
        UnregisterSignal(source, COMSIG_ATOM_EXITED);
        foreach (obj_effect_glowing_rune rune_to_remove in Dm.each<obj_effect_glowing_rune>(source))
            qdel(rune_to_remove);
        foreach (mob_living victim in Dm.each<mob_living>(source))
            victim.remove_status_effect(typeof(datum_status_effect_rust_corruption));
        return dot;
    }

    // tg: code/datums/elements/rust.dm:115
    [SignalHandler]
    public virtual void on_entered(turf source = null, atom_movable entered = null, atom old_loc = null, params object[] __extra)
    {
        if (HAS_TRAIT(entered, TRAIT_RUSTIMMUNE) || HAS_TRAIT(entered, TRAIT_MAGICALLY_PHASED) || Dm.truthy(Dm.bitand(entered.movement_type, Dm.bitor(MOVETYPES_NOT_TOUCHING_GROUND, VENTCRAWLING))))
            return;

        if (entered is obj_vehicle_sealed_mecha victim_mecha)
        {
            Waiting.NoSleep(victim_mecha.take_damage(20, armour_penetration: 100));
            return;
        }
        if (entered is not mob_living victim)
            return;
        if (IS_HERETIC(victim))
            return;
        if (Dm.truthy(victim.can_block_magic(MAGIC_RESISTANCE)))
            return;
        Waiting.NoSleep(victim.apply_status_effect(typeof(datum_status_effect_rust_corruption)));
    }

    // tg: code/datums/elements/rust.dm:134
    [SignalHandler]
    public virtual void on_exited(turf source = null, atom_movable gone = null, params object[] __extra)
    {
        if (gone is not mob_living leaver)
            return;
        leaver.remove_status_effect(typeof(datum_status_effect_rust_corruption));
    }
}
