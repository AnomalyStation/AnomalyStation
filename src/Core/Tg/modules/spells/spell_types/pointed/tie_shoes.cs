// Translated from tgstation (snapshot 1d99bd7f): code/modules/spells/spell_types/pointed/tie_shoes.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_spells_spell_types_pointed_tie_shoes;

namespace Anomaly.Core.Tg;

// tg: code/modules/spells/spell_types/pointed/tie_shoes.dm:3
public partial class datum_action_cooldown_spell_pointed_untie_shoes : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/spells/spell_types/pointed/tie_shoes.dm:26
    [DmParams("Target")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        invocation = pick("Acetato!", "Agaletto!");
    }

    // tg: code/modules/spells/spell_types/pointed/tie_shoes.dm:31
    public override async DmTask<object> level_spell(float? bypass_cap = null)
    {
        var result = await base.level_spell(bypass_cap);
        // DEVIATION(DV1027): a refused upgrade (at the cap) gives none of the spell's own extras; tg goes on after the refusal.
        if (!Dm.truthy(result))
            return result;
        if (Dm.eq(spell_level, 2))
        {
            bypass_tie_status = TRUE;
            to_chat(owner, span_notice(I18n.T(Tx.you_will_now_summon_laces_on_laceless)));
        }
        if (Dm.eq(spell_level, 3))
        {
            summons_shoes = TRUE;
            to_chat(owner, span_notice(I18n.T(Tx.you_will_now_summon_shoes_if_your)));
        }
        if (Dm.eq(spell_level, 4))
        {
            invocation_type = INVOCATION_NONE;
            to_chat(owner, span_boldnotice(I18n.T(Tx.your_invocations_are_now_silent)));
        }
        return result;
    }

    // tg: code/modules/spells/spell_types/pointed/tie_shoes.dm:45
    public override DmTask<object> is_valid_target(atom cast_on = null) =>
        DmTask<object>.FromResult(isliving(cast_on) ? TRUE : FALSE);

    // tg: code/modules/spells/spell_types/pointed/tie_shoes.dm:49
    public override async DmTask<object> before_cast(atom cast_on = null) =>
        Dm.bitor(await base.before_cast(cast_on), SPELL_NO_IMMEDIATE_COOLDOWN);

    // tg: code/modules/spells/spell_types/pointed/tie_shoes.dm:52
    public override async DmTask<object> cast(atom cast_on = null)
    {
        var result = await base.cast(cast_on);
        var target = (mob_living)cast_on;
        if (Dm.truthy(target.can_block_magic(antimagic_flags)))
        {
            to_chat(owner, span_warning(I18n.T(Tx.the_spell_had_no_effect)));
            return FALSE;
        }
        if (isanimal_or_basicmob(target))
        {
            await target.add_movespeed_modifier(typeof(datum_movespeed_modifier_magic_ties));
            _addtimer(Dm.@new<datum_callback>(target, nameof(mob_living.remove_movespeed_modifier), typeof(datum_movespeed_modifier_magic_ties)),
                3 * SECONDS * spell_level, Dm.num(Dm.bitor(TIMER_UNIQUE, TIMER_OVERRIDE)));
            to_chat(owner, span_warning(I18n.T(Tx.you_tie_with_weak_magic_laces, target)));
            if (!Dm.eq(invocation_type, INVOCATION_NONE))
                target.balloon_alert_to_viewers(I18n.T(Tx.magically_tied));
            else
                target.balloon_alert(owner, I18n.T(Tx.magically_tied));
            playsound(target, Dm.resource("sound/effects/magic/summonitems_generic.ogg"), 50, TRUE);
            return TRUE;
        }

        var shoe_to_cast = typeof(obj_item_clothing_shoes_sneakers_random);
        if (HAS_TRAIT(owner, TRAIT_CHUUNIBYOU))
            shoe_to_cast = typeof(obj_item_clothing_shoes_sneakers_marisa);
        if (HAS_TRAIT(owner, TRAIT_SPLATTERCASTER))
            shoe_to_cast = typeof(obj_item_clothing_shoes_laceup);

        var shoes_to_tie = target.get_item_by_slot(ITEM_SLOT_FEET) as obj_item_clothing_shoes;
        if (shoes_to_tie == null)
        {
            if (!Dm.truthy(summons_shoes))
            {
                to_chat(owner, span_warning(I18n.T(Tx.isnt_wearing_any_shoes, target)));
                return FALSE;
            }
            shoes_to_tie = (obj_item_clothing_shoes)Dm.@new(shoe_to_cast, target);
            if (!Dm.truthy(await target.equip_to_slot_or_del(shoes_to_tie, ITEM_SLOT_FEET)))
            {
                to_chat(owner, span_warning(I18n.T(Tx.couldnt_equip_shoes_on, target)));
                return FALSE;
            }
            if (!Dm.eq(invocation_type, INVOCATION_NONE))
                playsound(target, Dm.resource("sound/effects/magic/summonitems_generic.ogg"), 50, TRUE);
        }

        if (Dm.eq(shoes_to_tie.tied, SHOES_TIED))
        {
            if (Dm.eq(shoes_to_tie.fastening_type, SHOES_SLIPON))
            {
                if (Dm.truthy(bypass_tie_status))
                {
                    to_chat(owner, span_warning(I18n.T(Tx.you_magically_grant_laces_to_s_shoes, target)));
                    target.balloon_alert(owner, I18n.T(Tx.laced));
                    shoes_to_tie.fastening_type = SHOES_LACED;
                    if (!Dm.eq(invocation_type, INVOCATION_NONE))
                        playsound(target, Dm.resource("sound/effects/magic/summonitems_generic.ogg"), 50, TRUE);
                    return TRUE;
                }
                to_chat(owner, span_warning(I18n.T(Tx.is_wearing_laceless_shoes, target)));
                target.balloon_alert(owner, I18n.T(Tx.laceless));
                return FALSE;
            }
            to_chat(owner, span_warning(I18n.T(Tx.you_untie_s_shoes, target)));
            target.balloon_alert(owner, I18n.T(Tx.untied));
            shoes_to_tie.adjust_laces(SHOES_UNTIED, force_lacing: TRUE);
        }
        else if (Dm.eq(shoes_to_tie.tied, SHOES_UNTIED))
        {
            to_chat(owner, span_warning(I18n.T(Tx.you_knot_s_laces, target)));
            target.balloon_alert(owner, I18n.T(Tx.knotted));
            shoes_to_tie.adjust_laces(SHOES_KNOTTED, force_lacing: TRUE);
        }
        else if (Dm.eq(shoes_to_tie.tied, SHOES_KNOTTED))
        {
            to_chat(owner, span_warning(I18n.T(Tx.s_laces_are_already_knotted, target)));
            return FALSE;
        }
        return result;
    }

    // tg: code/modules/spells/spell_types/pointed/tie_shoes.dm:118
    public override async DmTask after_cast(atom cast_on = null)
    {
        await base.after_cast(cast_on);
        var extra_time = 0f;
        if (!Dm.eq(cast_on.z, owner.z) || get_dist(cast_on, owner) > 7)
            extra_time += Dm.num(cooldown_time) * 10;
        StartCooldown(Dm.num(cooldown_time) + extra_time);
    }

    // tg: code/modules/spells/spell_types/pointed/tie_shoes.dm:126
    public override string get_spell_title() => spell_level switch
    {
        2 => I18n.T(Tx.laceless_2),
        3 => I18n.T(Tx.pranksters),
        4 => I18n.T(Tx.sneakerly),
        5 => I18n.T(Tx.clowns_own),
        _ => "",
    };
}
