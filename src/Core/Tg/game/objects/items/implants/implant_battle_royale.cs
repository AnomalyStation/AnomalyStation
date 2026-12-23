// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/items/implants/implant_battle_royale.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_items_implants_implant_battle_royale;

namespace Anomaly.Core.Tg;

/// Implant used by the traitor Battle Royale objective, is not active immediately
// tg: code/game/objects/items/implants/implant_battle_royale.dm:2
public partial class obj_item_implant_explosive_battle_royale : obj_item_implant_explosive
{
    // tg: code/game/objects/items/implants/implant_battle_royale.dm:26
    public override void on_death(datum source = null, object gibbed = null)
    {
        if (!Dm.truthy(battle_started))
            return;
        base.on_death(source, gibbed);
    }

    // tg: code/game/objects/items/implants/implant_battle_royale.dm:31
    [DmParams("target", "user", "silent", "force")]
    public override async DmTask<object> implant(mob_living target = null, mob user = null, float? silent = null, float? force = null, params object[] __extra)
    {
        object dot = await base.implant(target, user, silent, force, __extra);
        if (!Dm.truthy(dot))
            return dot;
        RegisterSignal(target, COMSIG_LIVING_LIFE, nameof(on_life));
        if (!Dm.truthy(battle_started))
            return dot;
        name = I18n.Kept(Tx.text, name, imp_in.real_name);
        camera = await target.AddComponent(typeof(datum_component_simple_bodycam), "rumble royale tracker", Dm.text("Competitor []", target.real_name), BATTLE_ROYALE_CAMERA_NET, TRUE);
        await announce();
        if (Dm.truthy(area_limited))
            limit_areas();
        return dot;
    }

    // tg: code/game/objects/items/implants/implant_battle_royale.dm:47
    public override async DmTask<object> removed(mob_living target = null, float? silent = null, float? special = null)
    {
        object dot = await base.removed(target, silent, special);
        UnregisterSignal(target, Dm.list(COMSIG_LIVING_LIFE, COMSIG_ENTER_AREA));
        QDEL_NULL(ref camera);
        if (Dm.truthy(has_exploded) || QDELETED(this))
            return dot;
        if (!Dm.truthy(special) && prob(removed_explode_chance))
        {
            target.visible_message(span_boldwarning(Dm.text("[] beeps ominously.", this)));
            playsound(loc, Dm.resource("sound/items/timer.ogg"), 50, vary: FALSE);
            await explode(target);
        }
        if (target?.mind != null)
            await target.mind.remove_antag_datum(typeof(datum_antagonist_survivalist_battle_royale));
        return dot;
    }

    // tg: code/game/objects/items/implants/implant_battle_royale.dm:60
    public override async DmTask<object> emp_act(object severity = null, params object[] __extra)
    {
        removed_explode_chance = rand(0, 100);
        return await base.emp_act(severity, __extra);
    }

    // tg: code/game/objects/items/implants/implant_battle_royale.dm:64
    public override async DmTask explode(atom override_explode_target = null)
    {
        has_exploded = TRUE;
        await base.explode(override_explode_target);
    }

    /// Give a slight tell
    // tg: code/game/objects/items/implants/implant_battle_royale.dm:69
    [SignalHandler]
    public virtual void on_life(mob_living source = null, params object[] __extra)
    {
        if (prob(98))
            return;
        if (!Dm.truthy(Waiting.NoSleep(source.itch())) || prob(80))
            return;
        to_chat(source, span_boldwarning("You feel a lump which shouldn't be there."));
    }

    /// Start the battle royale
    // tg: code/game/objects/items/implants/implant_battle_royale.dm:78
    public virtual async DmTask start_battle(object target_area_name = null, DmList limited_areas = null)
    {
        if (imp_in == null)
        {
            await explode();
            return;
        }
        this.target_area_name = Dm.str(target_area_name);
        this.limited_areas = limited_areas;
        battle_started = TRUE;
        name = I18n.Kept(Tx.text, name, imp_in.real_name);
        await imp_in.AddComponent(typeof(datum_component_simple_bodycam), "rumble royale tracker", Dm.text("Competitor []", imp_in.real_name), BATTLE_ROYALE_CAMERA_NET, TRUE);
        await AddComponent(typeof(datum_component_gps), Dm.text("Rumble Royale - []", imp_in.real_name));
        playsound(loc, Dm.resource("sound/items/timer.ogg"), 50, vary: FALSE);
    }

    /// Limit the owner to the specified area
    // tg: code/game/objects/items/implants/implant_battle_royale.dm:94
    public virtual void limit_areas()
    {
        if (imp_in == null)
        {
            Waiting.Detach(explode());
            return;
        }
        area_limited = TRUE;
        RegisterSignal(imp_in, COMSIG_ENTER_AREA, nameof(check_area));
        check_area(imp_in);
    }

    /// Called when our implantee moves somewhere
    // tg: code/game/objects/items/implants/implant_battle_royale.dm:102
    [SignalHandler]
    public virtual void check_area(mob_living source = null, params object[] __extra)
    {
        if (length(limited_areas) == 0)
            return;
        if (Dm.truthy(is_type_in_list(get_area(source) as datum, limited_areas)))
            return;
        playsound(imp_in, Dm.resource("sound/items/timer.ogg"), 50, vary: FALSE);
        to_chat(imp_in, span_boldwarning(Dm.text("You are out of bounds! Get to the [] quickly!", target_area_name)));
        _addtimer(Dm.@new<datum_callback>(this, nameof(check_area_deadly)), 5 * SECONDS, TIMER_DELETE_ME, file: "code/game/objects/items/implants/implant_battle_royale.dm", line: 109);
    }

    /// After a grace period they're still out of bounds, killing time
    // tg: code/game/objects/items/implants/implant_battle_royale.dm:112
    public virtual async DmTask check_area_deadly()
    {
        if (imp_in == null || Dm.truthy(has_exploded))
            return;
        area our_area = get_area(imp_in) as area;
        if (Dm.truthy(is_type_in_list(our_area, limited_areas)))
            return;
        log_combat(this, imp_in, "exploded due to out of bounds", addition: Dm.text("target area was [], area was []", target_area_name, our_area));
        await explode();
    }

    /// Add the antag datum to our new contestant, also printing some flavour text
    // tg: code/game/objects/items/implants/implant_battle_royale.dm:122
    public virtual async DmTask announce()
    {
        datum_antagonist_survivalist_battle_royale royale = null;
        if (imp_in.mind != null)
            royale = await imp_in.mind.add_antag_datum(typeof(datum_antagonist_survivalist_battle_royale)) as datum_antagonist_survivalist_battle_royale;
        if (royale != null)
            await royale.set_target_area(target_area_name);
    }
}
