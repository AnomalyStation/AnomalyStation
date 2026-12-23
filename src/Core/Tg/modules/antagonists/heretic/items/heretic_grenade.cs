// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/heretic_grenade.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The rust sower: a chem grenade that explodes into eldritch rust, which rusts turfs and wrecks borgs and mechs.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_items_heretic_grenade;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/items/heretic_grenade.dm:6
public partial class obj_item_grenade_chem_grenade_rust_sower : obj_item_grenade_chem_grenade
{
    // tg: code/modules/antagonists/heretic/items/heretic_grenade.dm:16
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        object dot = await base.update_icon_state(__extra);
        if (Dm.truthy(active))
            icon_state = Dm.text("[]_active", base_icon_state);
        else
            icon_state = base_icon_state as string;
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_grenade.dm:23
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_tool_blocker), TOOL_SCREWDRIVER, TOOL_ACT_PRIMARY));
        Waiting.NoSleep(AddElement(typeof(datum_element_tool_blocker), TOOL_WRENCH, TOOL_ACT_PRIMARY));
        Waiting.NoSleep(AddElement(typeof(datum_element_tool_blocker), TOOL_MULTITOOL, TOOL_ACT_PRIMARY));
        RegisterSignal(this, COMSIG_ITEM_ON_GRIND, nameof(on_try_grind));
        var beaker_one = Dm.@new<obj_item_reagent_containers_cup_beaker_large>(this);
        var beaker_two = Dm.@new<obj_item_reagent_containers_cup_beaker_large>(this);

        Waiting.NoSleep((beaker_one.reagents as datum_reagents).add_reagent(typeof(datum_reagent_heretic_rust), 50));
        Waiting.NoSleep((beaker_one.reagents as datum_reagents).add_reagent(typeof(datum_reagent_potassium), 50));
        Waiting.NoSleep((beaker_two.reagents as datum_reagents).add_reagent(typeof(datum_reagent_phosphorus), 50));
        Waiting.NoSleep((beaker_two.reagents as datum_reagents).add_reagent(typeof(datum_reagent_consumable_sugar), 50));

        Dm.append(ref beakers, beaker_one);
        Dm.append(ref beakers, beaker_two);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_grenade.dm:42
    public override async DmTask<object> detonate(mob_living lanced_by = null)
    {
        object dot = await base.detonate(lanced_by);
        playsound(this, Dm.resource("sound/items/weapons/rust_sower_explode.ogg"), 70, FALSE);
        qdel(this);
        return dot;
    }

    /// Returns -1 so that you cant extract the chems
    // tg: code/modules/antagonists/heretic/items/heretic_grenade.dm:48
    [SignalHandler]
    public virtual object on_try_grind()
    {
        return -1;
    }
}

// tg: code/modules/antagonists/heretic/items/heretic_grenade.dm:51
public partial class datum_reagent_heretic_rust : datum_reagent
{
    // tg: code/modules/antagonists/heretic/items/heretic_grenade.dm:60
    public override async DmTask<object> expose_atom(atom exposed_atom = null, object reac_volume = null, float? methods = null)
    {
        object dot = await base.expose_atom(exposed_atom, reac_volume, methods);
        if (ismecha(exposed_atom))
            await exposed_atom.take_damage(300, BURN);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_grenade.dm:66
    public override async DmTask expose_mob(mob_living exposed_mob = null, float? methods = null, object reac_volume = null, float? show_message = null, float? touch_protection = null, params object[] __extra)
    {
        methods ??= TOUCH;
        await base.expose_mob(exposed_mob, methods, reac_volume, show_message, touch_protection, __extra);
        if (!ishuman(exposed_mob))
        {
            if (issilicon(exposed_mob) || ismecha(exposed_mob) || isbot(exposed_mob))
                await exposed_mob.adjust_brute_loss(500);
            return;
        }
        if (IS_HERETIC(exposed_mob))
            return;
        if (Dm.truthy(exposed_mob.can_block_magic(MAGIC_RESISTANCE_HOLY)))
            return;

        var victim = (mob_living_carbon)exposed_mob;
        if (Dm.truthy(Dm.bitand(methods, Dm.bitor(Dm.bitor(TOUCH, VAPOR), INHALE))))
        {
            //check for protection
            //actually handle the pepperspray effects
            if (!Dm.truthy(victim.is_pepper_proof())) // you need both eye and mouth protection
            {
                if (prob(5))
                    await victim.emote("scream");
                await victim.emote("cry");
                await victim.set_eye_blur_if_lower(10 * SECONDS);
                await victim.adjust_temp_blindness(6 * SECONDS);
                await victim.set_confusion_if_lower(5 * SECONDS);
                await victim.Knockdown(3 * SECONDS);
                await victim.add_movespeed_modifier(typeof(datum_movespeed_modifier_reagent_pepperspray));
                _addtimer(Dm.@new<datum_callback>(victim, nameof(mob.remove_movespeed_modifier), typeof(datum_movespeed_modifier_reagent_pepperspray)), 10 * SECONDS, file: "code/modules/antagonists/heretic/items/heretic_grenade.dm", line: 87);
            }
            victim.update_damage_hud();
            victim.adjust_disgust(5);
            foreach (obj_item_bodypart robotic_limb in Dm.each<obj_item_bodypart>(victim.get_bodyparts()))
            {
                if (Dm.truthy(Dm.bitand(robotic_limb.biological_state, BIO_ROBOTIC)))
                    await robotic_limb.receive_damage(5, 5);
            }
        }
        if (Dm.truthy(Dm.bitand(methods, INGEST)))
        {
            if (!Dm.truthy(holder.has_reagent(typeof(datum_reagent_consumable_milk))))
            {
                if (prob(15))
                    to_chat(exposed_mob, span_danger(Dm.text("[]", pick(I18n.T(Tx.your_head_pounds), I18n.T(Tx.your_mouth_feels_like_its_on_fire), I18n.T(Tx.you_feel_dizzy)))));
                if (prob(10))
                    await victim.set_eye_blur_if_lower(2 * SECONDS);
                if (prob(10))
                    await victim.set_dizzy_if_lower(2 * SECONDS);
                if (prob(5))
                    await victim.vomit(VOMIT_CATEGORY_DEFAULT);
            }
        }
    }

    // tg: code/modules/antagonists/heretic/items/heretic_grenade.dm:121
    public override async DmTask<object> expose_turf(turf exposed_turf = null, object reac_volume = null)
    {
        object dot = await base.expose_turf(exposed_turf, reac_volume);
        await exposed_turf.rust_heretic_act(RUST_RESISTANCE_TITANIUM);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_grenade.dm:125
    public override async DmTask<object> on_mob_life(object affected_mob = null, object seconds_per_tick = null, object metabolization_ratio = null)
    {
        object dot = await base.on_mob_life(affected_mob, seconds_per_tick, metabolization_ratio);
        var mob = (mob_living_carbon)affected_mob;
        if (!Dm.truthy(holder.has_reagent(typeof(datum_reagent_consumable_milk))))
        {
            if (SPT_PROB(5, seconds_per_tick))
                mob.visible_message(span_warning(Dm.text("[] []", mob, pick(I18n.T(Tx.dry_heaves), I18n.T(Tx.coughs), I18n.T(Tx.splutters)))));
        }
        return dot;
    }
}
