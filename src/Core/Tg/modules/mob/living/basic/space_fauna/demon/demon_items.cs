// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/demon/demon_items.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_space_fauna_demon_demon_items;

namespace Anomaly.Core.Tg;

// The whole file: the demon heart, the slaughter demon's loot, which grants a blood crawl to whoever eats it. The var blocks
// (the heart's and the pile of viscera's) are generated.

/// The loot from killing a slaughter demon - can be consumed to allow the user to blood crawl
// tg: code/modules/mob/living/basic/space_fauna/demon/demon_items.dm:2
public partial class obj_item_organ_heart_demon : obj_item_organ_heart
{
    // tg: code/modules/mob/living/basic/space_fauna/demon/demon_items.dm:9
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        Waiting.NoSleep(AddElement(typeof(datum_element_update_icon_blocker)));
        return base.Initialize(mapload, __extra);
    }

    // tg: code/modules/mob/living/basic/space_fauna/demon/demon_items.dm:13
    public override async DmTask<object> attack__proc(mob_living M = null, mob_living user_living = null, DmList modifiers = null, object attack_modifiers = null, params object[] __extra)
    {
        mob_living_carbon user = user_living as mob_living_carbon;
        if (M != user)
            return await base.attack__proc(M, user_living, modifiers, attack_modifiers, __extra);

        user.visible_message(
            span_warning(I18n.T(Tx.raises_to_mouth_and_tears_into_it, user, this, user.p_their(), user.p_their())),
            span_danger(I18n.T(Tx.an_unnatural_hunger_consumes_you_you_rai, this)));
        playsound(user, Dm.resource("sound/effects/magic/demon_consume.ogg"), 50, TRUE);

        if (Dm.locate_type(typeof(datum_action_cooldown_spell_jaunt_bloodcrawl), user.actions) != null)
        {
            to_chat(user, span_warning(I18n.T(Tx.and_you_dont_feel_any_different)));
            qdel(this);
            return null;
        }

        user.visible_message(
            span_warning(I18n.T(Tx.s_eyes_flare_a_deep_crimson, user)),
            span_userdanger(I18n.T(Tx.you_feel_a_strange_power_seep_into)));

        await user.temporarilyRemoveItemFromInventory(this, TRUE);
        await Insert(user); //Consuming the heart literally replaces your heart with a demon heart. H A R D C O R E
        return null;
    }

    // tg: code/modules/mob/living/basic/space_fauna/demon/demon_items.dm:35
    public override async DmTask<object> on_mob_insert(mob_living_carbon heart_owner = null, float? special = null, object movement_flags = null)
    {
        object dot = await base.on_mob_insert(heart_owner, special, movement_flags);
        // Gives a non-eat-people crawl to the new owner
        var crawl = Dm.@new<datum_action_cooldown_spell_jaunt_bloodcrawl>(heart_owner) as datum_action_cooldown_spell_jaunt_bloodcrawl;
        await crawl.Grant(heart_owner);
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/demon/demon_items.dm:41
    public override async DmTask on_mob_remove(object organ_owner = null, float? special = null, object movement_flags = null)
    {
        mob_living_carbon heart_owner = organ_owner as mob_living_carbon;
        await base.on_mob_remove(organ_owner, special, movement_flags);
        var crawl = Dm.locate_type(typeof(datum_action_cooldown_spell_jaunt_bloodcrawl), heart_owner?.actions) as datum_action_cooldown_spell_jaunt_bloodcrawl;
        qdel(crawl);
    }

    // tg: code/modules/mob/living/basic/space_fauna/demon/demon_items.dm:46
    public override object Stop()
    {
        return FALSE; // Always beating.
    }
}
