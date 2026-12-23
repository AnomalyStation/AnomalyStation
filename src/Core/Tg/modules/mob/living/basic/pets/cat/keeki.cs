// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/pets/cat/keeki.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_pets_cat_keeki;

namespace Anomaly.Core.Tg;

// The cake cat Keeki: she regenerates, feeds whoever bites her, and decorates the donuts beside her when she spins; a cake cat crafted
// from a brain with a mind in it is played by that mind. The var block is generated (D111).

// tg: code/modules/mob/living/basic/pets/cat/keeki.dm:1
public partial class mob_living_basic_pet_cat_cak : mob_living_basic_pet_cat
{
    // tg: code/modules/mob/living/basic/pets/cat/keeki.dm:27
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_regenerator), Dm.named("regeneration_delay", 1 * SECONDS), Dm.named("brute_per_second", 5f), Dm.named("outline_colour", COLOR_PINK)));
        DmList on_consume = TgState.Current.mob_living_basic_pet_cat_cak__on_consume ??= Dm.list(
            Dm.kv(typeof(datum_reagent_consumable_nutriment), 0.4f),
            Dm.kv(typeof(datum_reagent_consumable_nutriment_vitamin), 0.4f));
        Waiting.NoSleep(AddElement(typeof(datum_element_consumable_mob), on_consume));
        return dot;
    }

    // tg: code/modules/mob/living/basic/pets/cat/keeki.dm:40
    public override void add_cell_sample()
    {
    }

    // tg: code/modules/mob/living/basic/pets/cat/keeki.dm:43
    public override async DmTask on_craft_completion(DmList components = null, datum_crafting_recipe current_recipe = null, atom crafter = null)
    {
        await base.on_craft_completion(components, current_recipe, crafter);
        obj_item_organ_brain candidate = Dm.locate<obj_item_organ_brain>(contents);
        if (candidate?.brainmob?.mind == null)
            return;
        datum_mind candidate_mind = candidate.brainmob.mind;
        await candidate_mind.transfer_to(this);
        candidate_mind.grab_ghost();
        to_chat(this, I18n.T(Tx.youre_a_harmless_cat_cake_hybrid_that, span_boldbig(I18n.T(Tx.you_are_a_cak))));
        object default_name = Dm.initial(this, (mob_living_basic_pet_cat_cak p) => p.name);
        object new_name = await sanitize_name(reject_bad_text(await tgui_input_text(this, I18n.T(Tx.you_are_would_you_like_to_change, this), I18n.T(Tx.name_change), default_name, MAX_NAME_LEN)), cap_after_symbols: FALSE);
        if (Dm.truthy(new_name))
        {
            to_chat(this, span_notice(I18n.T(Tx.your_name_is_now, new_name)));
            name = Dm.str(new_name);
        }
    }

    // tg: code/modules/mob/living/basic/pets/cat/keeki.dm:62
    public override void spin(object spintime = null, object speed = null)
    {
        base.spin(spintime, speed);
        foreach (obj_item_food_donut target in Dm.each<obj_item_food_donut>(oview(1, this)))
        {
            if (!Dm.truthy(target.is_decorated))
                Waiting.NoSleep(target.decorate_donut());
        }
    }
}

public sealed partial class TgState
{
    internal DmList mob_living_basic_pet_cat_cak__on_consume;
}
