// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/corrupted_organ.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_elements_corrupted_organ;

namespace Anomaly.Core.Tg;

/// Component applying shared behaviour by cursed organs granted when sacrificed by a heretic
/// Mostly just does something spooky when it is removed
// tg: code/datums/elements/corrupted_organ.dm:3
public partial class datum_element_corrupted_organ : datum_element
{
    // tg: code/datums/elements/corrupted_organ.dm:5
    [DmParams("target", "add_color")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object add_color = Dm.arg<object>(__extra, 0) ?? TRUE;
        object dot = await base.Attach(target, Dm.forward(__extra, add_color));
        if (target is not obj_item_organ organ || Dm.truthy(Dm.bitand(organ.organ_flags, ORGAN_EXTERNAL)))
            return ELEMENT_INCOMPATIBLE;

        RegisterSignal(target, COMSIG_ORGAN_SURGICALLY_REMOVED, nameof(on_removed));

        atom atom_parent = organ;
        if (Dm.truthy(add_color))
            await atom_parent.add_atom_colour(COLOR_VOID_PURPLE, FIXED_COLOUR_PRIORITY);

        atom_parent.add_filter(name: "ray", priority: 1, @params: Dm.list(
            Dm.kv("type", "rays"),
            Dm.kv("size", 12),
            Dm.kv("color", COLOR_VOID_PURPLE),
            Dm.kv("density", 12)));
        object ray_filter = atom_parent.get_filter("ray");
        Dm.animate(ray_filter, Dm.named("offset", 100), Dm.named("time", 2 * MINUTES), Dm.named("loop", -1), Dm.named("flags", ANIMATION_PARALLEL)); // Absurdly long animate so nobody notices it hitching when it loops
        Dm.animate(Dm.named("offset", 0), Dm.named("time", 2 * MINUTES)); // I sure hope duration of animate doesnt have any performance effect
        return dot;
    }

    // tg: code/datums/elements/corrupted_organ.dm:26
    public override object Detach(datum source = null, params object[] __extra)
    {
        UnregisterSignal(source, Dm.list(COMSIG_ORGAN_SURGICALLY_REMOVED));
        return base.Detach(source, __extra);
    }

    /// When we're taken out of someone, do something spooky
    // tg: code/datums/elements/corrupted_organ.dm:31
    [SignalHandler]
    public virtual void on_removed(atom organ = null, mob_living remover = null, mob_living_carbon loser = null)
    {
        if (Dm.truthy(loser?.has_reagent(typeof(datum_reagent_water_holywater))) || Dm.truthy(loser?.can_block_magic(Dm.bitor(MAGIC_RESISTANCE, MAGIC_RESISTANCE_HOLY))) || prob(20))
            return;
        if (prob(75))
        {
            Waiting.NoSleep(organ.AddComponent(typeof(datum_component_haunted_item),
                Dm.named("haunt_color", "#00000000"),
                Dm.named("aggro_radius", 4),
                Dm.named("spawn_message", span_revenwarning(I18n.T(Tx.hovers_ominously_into_the_air_pulsating, organ))),
                Dm.named("despawn_message", span_revenwarning(I18n.T(Tx.falls_motionless_to_the_ground, organ)))));
            return;
        }
        turf origin_turf = get_turf(organ);
        playsound(organ, Dm.resource("sound/effects/magic/forcewall.ogg"), vol: 100);
        Waiting.NoSleep(Dm.new_async<obj_effect_temp_visual_curse_blast>(origin_turf));
        organ.visible_message(span_revenwarning(I18n.T(Tx.explodes_in_a_burst_of_dark_energy, organ)));
        foreach (mob_living target in Dm.each<mob_living>(range(1, origin_turf)))
        {
            object armor = target.run_armor_check(attack_flag: BOMB);
            Waiting.NoSleep(target.apply_damage(30, damagetype: BURN, blocked: Dm.num(armor), spread_damage: TRUE));
        }
        qdel(organ);
    }
}

// tg: code/datums/elements/corrupted_organ.dm:53
public partial class obj_effect_temp_visual_curse_blast : obj_effect_temp_visual
{
    // tg: code/datums/elements/corrupted_organ.dm:60
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Dm.animate(this, Dm.named("transform", matrix().Scale(0.2f)), Dm.named("time", 0), Dm.named("flags", ANIMATION_PARALLEL));
        Dm.animate(Dm.named("transform", matrix().Scale(2)), Dm.named("time", duration), Dm.named("easing", Dm.bitor(QUAD_EASING, EASE_IN)));

        Dm.animate(this, Dm.named("alpha", 255), Dm.named("time", 0), Dm.named("flags", ANIMATION_PARALLEL));
        Dm.animate(Dm.named("alpha", 255), Dm.named("time", 0.2f * SECONDS));
        Dm.animate(Dm.named("alpha", 0), Dm.named("time", 0.1f * SECONDS));
        return dot;
    }
}
