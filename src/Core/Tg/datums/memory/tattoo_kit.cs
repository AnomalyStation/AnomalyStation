// Translated from tgstation (snapshot 1d99bd7f): code/datums/memory/tattoo_kit.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_memory_tattoo_kit;

namespace Anomaly.Core.Tg;

// The whole file: the tattoo kit engraves one of the artist's memories onto the selected limb of the target (the tattoo
// component, datums/components/tattoo.cs), one use of ink a tattoo, refilled from a toner cartridge. The var block is generated.

// tg: code/datums/memory/tattoo_kit.dm:1
public partial class obj_item_tattoo_kit : obj_item
{
    // tg: code/datums/memory/tattoo_kit.dm:12
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        register_context();
        return dot;
    }

    // tg: code/datums/memory/tattoo_kit.dm:16
    public override object add_context(atom source = null, DmList context = null, obj_item held_item = null, mob user = null)
    {
        object dot = base.add_context(source, context, held_item, user);
        if (istype(held_item, typeof(obj_item_toner)))
        {
            context[SCREENTIP_CONTEXT_LMB] = I18n.T(Tx.refill);
            return CONTEXTUAL_SCREENTIP_SET;
        }
        return dot;
    }

    // tg: code/datums/memory/tattoo_kit.dm:22
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        if (uses == 0)
            Dm.append(ref dot, span_warning(I18n.T(Tx.this_kit_has_no_uses_left)));
        else
            Dm.append(ref dot, span_notice(I18n.T(Tx.this_kit_has_enough_ink_for_use, uses)));
        Dm.append(ref dot, span_boldnotice(I18n.T(Tx.you_can_use_a_toner_cartridge_to)));
        return dot;
    }

    // tg: code/datums/memory/tattoo_kit.dm:30
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (tool is not obj_item_toner ink_cart)
            return NONE;
        float added_amount = round(ink_cart.charges / 5);
        if (added_amount == 0)
        {
            balloon_alert(user, I18n.T(Tx.none_left));
            return ITEM_INTERACT_BLOCKING;
        }
        if (uses >= max_uses)
        {
            balloon_alert(user, I18n.T(Tx.already_full));
            return ITEM_INTERACT_BLOCKING;
        }

        // tg adds the capped total (uses + added) to uses rather than setting it, so a refill can overfill the kit: kept
        added_amount = min(uses + added_amount, max_uses);
        uses += min(max_uses, added_amount);
        qdel(ink_cart);
        balloon_alert(user, I18n.T(Tx.added_tattoo_ink));
        await DmTask.CompletedTask;
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/datums/memory/tattoo_kit.dm:47
    public override async DmTask<object> attack__proc(mob_living target_mob = null, mob_living user = null, DmList modifiers = null, object attack_modifiers = null, params object[] __extra)
    {
        mob_living tattoo_holder = target_mob;
        mob_living tattoo_artist = user;
        object dot = await base.attack__proc(target_mob, user, modifiers, attack_modifiers, __extra);
        if (Dm.truthy(dot))
            return TRUE;
        if (tattoo_artist.mind == null || Dm.truthy(tattoo_artist.combat_mode))
            return dot;
        if (uses == 0)
        {
            balloon_alert(tattoo_artist, I18n.T(Tx.not_enough_ink));
            return dot;
        }
        datum_mind artist_mind = (datum_mind)tattoo_artist.mind;
        if (!Dm.truthy(length(artist_mind.memories)))
        {
            balloon_alert(tattoo_artist, I18n.T(Tx.nothing_memorable_to_engrave));
            return dot;
        }
        string selected_zone = tattoo_artist.zone_selected;
        obj_item_bodypart tattoo_target = tattoo_holder.get_bodypart(selected_zone) as obj_item_bodypart;
        if (tattoo_target == null)
        {
            balloon_alert(tattoo_artist, I18n.T(Tx.no_limb_to_tattoo));
            return dot;
        }
        if (HAS_TRAIT_FROM(tattoo_target, TRAIT_NOT_ENGRAVABLE, ENGRAVED_TRAIT))
        {
            balloon_alert(tattoo_artist, I18n.T(Tx.bodypart_already_tattooed));
            return dot;
        }
        if (HAS_TRAIT(tattoo_target, TRAIT_NOT_ENGRAVABLE))
        {
            balloon_alert(tattoo_artist, I18n.T(Tx.bodypart_cannot_be_tattooed));
            return dot;
        }
        datum_memory memory_to_tattoo = await artist_mind.select_memory("tattoo") as datum_memory;
        if (memory_to_tattoo == null || !Dm.truthy(await tattoo_artist.Adjacent(tattoo_holder)) || tattoo_holder.get_bodypart(selected_zone) == null)
            return dot;

        tattoo_artist.visible_message(span_notice(I18n.T(Tx.begins_to_tattoo_something_onto_of, tattoo_artist, tattoo_target, tattoo_holder)));
        if (!Dm.truthy(await do_after(tattoo_artist, 5 * SECONDS, tattoo_holder)))
            return dot;
        if (tattoo_holder.get_bodypart(selected_zone) == null)
            return dot;
        await tattoo_target.AddComponent(typeof(datum_component_tattoo), memory_to_tattoo.generate_story(STORY_TATTOO));
        //prevent this memory from being used again this round
        memory_to_tattoo.memory_flags = Dm.bitor(memory_to_tattoo.memory_flags, MEMORY_FLAG_ALREADY_USED);
        // tg never spends a use of ink (uses is only read): kept
        return dot;
    }
}
