// Translated from tgstation (snapshot 1d99bd7f): code/modules/spells/spell_types/pointed/mind_transfer.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_spells_spell_types_pointed_mind_transfer;

namespace Anomaly.Core.Tg;

// tg: code/modules/spells/spell_types/pointed/mind_transfer.dm:1
public partial class datum_action_cooldown_spell_pointed_mind_transfer : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/spells/spell_types/pointed/mind_transfer.dm:34
    private static ref Type[] blacklisted_mobs => ref TgState.Current.datum_action_cooldown_spell_pointed_mind_transfer__blacklisted_mobs;

    // tg: code/modules/spells/spell_types/pointed/mind_transfer.dm:41
    public override async DmTask<object> can_cast_spell(float? feedback = null)
    {
        feedback ??= TRUE;
        if (!Dm.truthy(await base.can_cast_spell(feedback)) || !isliving(owner))
            return FALSE;
        if (HAS_TRAIT(owner, TRAIT_SUICIDED))
        {
            if (Dm.truthy(feedback))
                to_chat(owner, span_warning(I18n.T(Tx.youre_killing_yourself_you_cant_concentr)));
            return FALSE;
        }
        return TRUE;
    }

    // tg: code/modules/spells/spell_types/pointed/mind_transfer.dm:53
    public override async DmTask<object> is_valid_target(atom cast_on = null)
    {
        if (!Dm.truthy(await base.is_valid_target(cast_on)))
            return FALSE;
        if (cast_on is not mob_living living_target)
        {
            to_chat(owner, span_warning(I18n.T(Tx.you_can_only_swap_minds_with_living)));
            return FALSE;
        }
        if (HAS_TRAIT(cast_on, TRAIT_MIND_TEMPORARILY_GONE))
        {
            to_chat(owner, span_warning(I18n.T(Tx.this_creatures_mind_is_somewhere_else_en)));
            return FALSE;
        }
        if (HAS_TRAIT(cast_on, TRAIT_NO_MINDSWAP))
        {
            to_chat(owner, span_warning(I18n.T(Tx.this_type_of_magic_cant_operate_on, living_target.p_their())));
            return FALSE;
        }
        if (Array.Exists(blacklisted_mobs, type => type.IsInstanceOfType(cast_on)))
        {
            var description = pick(I18n.T(Tx.powerful), I18n.T(Tx.strange), I18n.T(Tx.arcane), I18n.T(Tx.obscene));
            to_chat(owner, span_warning(I18n.T(Tx.this_creature_is_too_to_control, description)));
            return FALSE;
        }
        if (cast_on is mob_living_basic_guardian stand && stand.summoner == owner)
        {
            to_chat(owner, span_warning(I18n.T(Tx.swapping_minds_with_your_own_guardian_wo)));
            return FALSE;
        }
        if (Dm.eq(living_target.stat, DEAD))
        {
            to_chat(owner, span_warning(I18n.T(Tx.you_dont_particularly_want_to_be_dead)));
            return FALSE;
        }
        if (living_target.mind == null && Dm.truthy(target_requires_mind))
        {
            to_chat(owner, span_warning(I18n.T(Tx.nt_appear_to_have_a_mind_to, living_target.p_They(), living_target.p_do())));
            return FALSE;
        }
        if (!Dm.truthy(living_target.key) && Dm.truthy(target_requires_key))
        {
            to_chat(owner, span_warning(I18n.T(Tx.appear_to_be_catatonic_not_even_magic,
                living_target.p_They(), living_target.p_s(), living_target.p_their())));
            return FALSE;
        }
        return TRUE;
    }

    // tg: code/modules/spells/spell_types/pointed/mind_transfer.dm:93
    public override async DmTask<object> cast(atom cast_on = null)
    {
        var result = await base.cast(cast_on);
        await swap_minds(owner as mob_living, cast_on as mob_living);
        return result;
    }

    // tg: code/modules/spells/spell_types/pointed/mind_transfer.dm:97
    public virtual async DmTask<object> swap_minds(mob_living caster = null, mob_living cast_on = null)
    {
        var to_swap = (cast_on as mob_living_basic_guardian)?.summoner ?? cast_on;
        if (to_swap == null || caster?.mind == null)
            return FALSE;
        if (to_swap.mind == null && !Dm.truthy(target_requires_mind))
            await to_swap.mind_initialize();

        var mind_to_swap = to_swap.mind;
        if (Dm.truthy(to_swap.can_block_magic(antimagic_flags)) ||
            mind_to_swap == null ||
            Dm.truthy(mind_to_swap.has_antag_datum(typeof(datum_antagonist_wizard))) ||
            Dm.truthy(mind_to_swap.has_antag_datum(typeof(datum_antagonist_cult))) ||
            Dm.truthy(mind_to_swap.has_antag_datum(typeof(datum_antagonist_changeling))) ||
            Dm.truthy(mind_to_swap.has_antag_datum(typeof(datum_antagonist_rev))) ||
            IS_FAKE_KEY(mind_to_swap.key))
        {
            to_chat(caster, span_warning(I18n.T(Tx.mind_is_resisting_your_spell, to_swap.p_Their())));
            return FALSE;
        }

        var caster_mind = caster.mind;
        var to_swap_key = to_swap.key;
        await caster_mind.transfer_to(to_swap);
        await mind_to_swap.transfer_to(caster);
        if (Dm.truthy(to_swap_key))
            caster.PossessByPlayer(to_swap_key);

        await caster.Unconscious(unconscious_amount_caster);
        await to_swap.Unconscious(unconscious_amount_victim);
        Dm.output_to(caster, sound(Dm.resource("sound/effects/magic/mandswap.ogg")));
        Dm.output_to(to_swap, sound(Dm.resource("sound/effects/magic/mandswap.ogg")));
        return TRUE;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/spells/spell_types/pointed/mind_transfer.dm:34
    internal Type[] datum_action_cooldown_spell_pointed_mind_transfer__blacklisted_mobs =
    [
        typeof(mob_living_basic_demon_slaughter),
        typeof(mob_living_brain),
        typeof(mob_living_silicon_pai),
        typeof(mob_living_simple_animal_hostile_megafauna),
    ];
}
