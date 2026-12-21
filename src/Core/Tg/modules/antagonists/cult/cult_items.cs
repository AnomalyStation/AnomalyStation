// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/cult/cult_items.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL: the cult's whetstone, the eldritch longsword and the ritual dagger; the other cult items are part b.
// The var block is generated.

// tg: code/modules/antagonists/cult/cult_items.dm:568
public partial class obj_item_sharpener_cult : obj_item_sharpener
{
    // tg: code/modules/antagonists/cult/cult_items.dm:577
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        icon_state = Dm.text("cult_sharpener[]", uses == 0 ? "_used" : "");
        return await base.update_icon_state(__extra);
    }
}

// tg: code/modules/antagonists/cult/cult_items.dm:87
public partial class obj_item_melee_cultblade : obj_item_melee
{
    // tg: code/modules/antagonists/cult/cult_items.dm:116
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_butchering),
            Dm.named("speed", 4 * SECONDS),
            Dm.named("effectiveness", 100)));
        alt_continuous = string_list(alt_continuous) as DmList;
        alt_simple = string_list(alt_simple) as DmList;
        Waiting.NoSleep(AddComponent(typeof(datum_component_alternative_sharpness), SHARP_POINTY, alt_continuous, alt_simple, -5));
        ADD_TRAIT(this, TRAIT_CONTRABAND, INNATE_TRAIT);
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:127
    public override async DmTask<object> hit_reaction(mob_living_carbon_human owner = null, atom_movable hitby = null, string attack_text = null, float? final_block_chance = null, float? damage = null, float? attack_type = null, string damage_type = null)
    {
        if (attack_type == OVERWHELMING_ATTACK)
            return FALSE;

        if (Dm.truthy(IS_CULTIST(owner)) && prob(final_block_chance ?? 0))
        {
            Dm.@new<obj_effect_temp_visual_cult_sparks>(get_turf(owner));
            owner.visible_message(span_danger(I18n.T("[] parries [] with []!", owner, attack_text, this)));
            return TRUE;
        }
        return FALSE;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:138
    public override async DmTask<object> attack__proc(mob_living target = null, mob_living user = null, DmList modifiers = null, object attack_modifiers = null, params object[] __extra)
    {
        if (!Dm.truthy(IS_CULTIST(user)) && !Dm.truthy(free_use))
        {
            await user.Paralyze(100);
            await user.dropItemToGround(this, TRUE);
            user.visible_message(span_warning(I18n.T("A powerful force shoves [] away from []!", user, target)),
                span_cult_large(I18n.T("\"You shouldn't play with sharp things. You'll poke someone's eye out.\"")));
            if (ishuman(user))
            {
                mob_living_carbon_human miscreant = user as mob_living_carbon_human;
                await miscreant.apply_damage(rand(force / 2, force), BRUTE, pick(GLOB.arm_zones));
            }
            else
                await user.adjust_brute_loss(rand(force / 2, force));
            return null;
        }
        return await base.attack__proc(target, user, modifiers, attack_modifiers, __extra);
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:513
    public override async DmTask<object> pickup(mob user = null)
    {
        await base.pickup(user);
        if (!Dm.truthy(IS_CULTIST(user)) && !Dm.truthy(free_use))
            to_chat(user, span_cult_large(I18n.T("\"I wouldn't advise that.\"")));
        return null;
    }
}

// tg: code/modules/antagonists/cult/cult_items.dm:11
public partial class obj_item_melee_cultblade_dagger : obj_item_melee_cultblade
{
    // tg: code/modules/antagonists/cult/cult_items.dm:35
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        RegisterSignal(this, COMSIG_MOVABLE_IMPACT_ZONE, nameof(on_impact_zone));
        image silicon_image = image(icon: Dm.resource("icons/effects/blood.dmi"), icon_state: null, loc: this);
        silicon_image.@override = TRUE;
        add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_silicons), "cult_dagger", silicon_image);

        string examine_text = I18n.T("Allows the scribing of blood runes of the cult of Nar'Sie.\nHitting a cult structure will unanchor or reanchor it. Cult Girders will be destroyed in a single blow.\nCan be used to scrape blood runes away, removing any trace of them.\nStriking another cultist with it will purge all holy water from them and transform it into unholy water.\nStriking a noncultist, however, will tear their flesh.");

        Waiting.NoSleep(AddComponent(typeof(datum_component_cult_ritual_item), span_cult(examine_text)));
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:50
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref boomerang_component);
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:54
    public override async DmTask<object> hit_reaction(mob_living_carbon_human owner = null, atom_movable hitby = null, string attack_text = null, float? final_block_chance = null, float? damage = null, float? attack_type = null, string damage_type = null)
    {
        string block_message = Dm.text("[] parries [] with []", owner, attack_text, this);
        if (owner.get_active_held_item() != this)
            block_message = Dm.text("[] parries [] with [] in their offhand", owner, attack_text, this);

        // The projectile clause is always true in tg (a != x || a != y), so it never blocks anything alone.
        if (Dm.truthy(IS_CULTIST(owner)) && prob(final_block_chance ?? 0) && (attack_type != PROJECTILE_ATTACK || attack_type != OVERWHELMING_ATTACK))
        {
            Dm.@new<obj_effect_temp_visual_cult_sparks>(get_turf(owner));
            owner.visible_message(span_danger(block_message));
            return TRUE;
        }
        return FALSE;
    }

    // tg: code/modules/antagonists/cult/cult_items.dm:66
    public override async DmTask<object> on_thrown(mob_living_carbon user = null, atom target = null)
    {
        object dot = await base.on_thrown(user, target);
        if (!Dm.truthy(dot))
            return dot;
        if (Dm.truthy(IS_CULTIST(user)))
        {
            if (boomerang_component != null)
            {
                REMOVE_TRAIT(this, TRAIT_UNCATCHABLE, HELD_ITEM_TRAIT);
                QDEL_NULL(ref boomerang_component);
            }
        }
        else if (boomerang_component == null)
        {
            ADD_TRAIT(this, TRAIT_UNCATCHABLE, HELD_ITEM_TRAIT);
            boomerang_component = await AddComponent(typeof(datum_component_boomerang), throw_range) as datum_component_boomerang;
        }
        return dot;
    }

    // Called when the dagger is impacting someone: it cancels if the person hit isn't the thrower, while boomeranging.
    // tg: code/modules/antagonists/cult/cult_items.dm:79
    [SignalHandler]
    public virtual object on_impact_zone(atom source = null, mob_living hitby = null, object zone = null, object blocked = null, datum_thrownthing throwingdatum = null)
    {
        mob_living thrower = throwingdatum?.get_thrower() as mob_living;
        if (boomerang_component != null && hitby != thrower)
            return MOVABLE_IMPACT_ZONE_OVERRIDE;
        return null;
    }
}
