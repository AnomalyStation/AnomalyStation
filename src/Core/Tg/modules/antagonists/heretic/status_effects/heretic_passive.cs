// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/status_effects/heretic_passive.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The base passive every path's starting knowledge grants, and the Path of Ash's Vow of Destruction. The passives of the other
// paths come with their paths.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:6
public partial class datum_status_effect_heretic_passive : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:1-3  #define HERETIC_LEVEL_START, HERETIC_LEVEL_UPGRADE, HERETIC_LEVEL_FINAL
    private const float HERETIC_LEVEL_START = 1;
    private const float HERETIC_LEVEL_UPGRADE = 2;
    private const float HERETIC_LEVEL_FINAL = 3;

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:26
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        heretic_datum = GET_HERETIC(owner);
        if (heretic_datum == null)
            return FALSE;
        RegisterSignal(heretic_datum, COMSIG_HERETIC_PASSIVE_UPGRADE_FIRST, nameof(heretic_level_upgrade));
        RegisterSignal(heretic_datum, COMSIG_HERETIC_PASSIVE_UPGRADE_FINAL, nameof(heretic_level_final));

        // Just in case of shenanigans, assume the antag datum is correct about our level
        if (Dm.num(heretic_datum.passive_level) == 3)
        {
            heretic_level_final();
            return dot;
        }
        if (Dm.num(heretic_datum.passive_level) == 2)
        {
            heretic_level_upgrade();
            return dot;
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:42
    public override async DmTask<object> on_remove()
    {
        if (heretic_datum != null)
            UnregisterSignal(heretic_datum, Dm.list(COMSIG_HERETIC_PASSIVE_UPGRADE_FIRST, COMSIG_HERETIC_PASSIVE_UPGRADE_FINAL));
        heretic_datum = null;
        return await base.on_remove();
    }

    /// Gives our first upgrade
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:51
    [SignalHandler]
    public virtual void heretic_level_upgrade(datum source = null)
    {
        passive_level = HERETIC_LEVEL_UPGRADE;
        heretic_datum.passive_level = HERETIC_LEVEL_UPGRADE;
        Waiting.NoSleep(heretic_datum.update_data_for_all_viewers());
        if (!Dm.truthy(heretic_datum.unlimited_blades))
            Waiting.NoSleep(heretic_datum.disable_blade_breaking());
    }

    /// Gives our final upgrade
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:61
    [SignalHandler]
    public virtual void heretic_level_final(datum source = null)
    {
        if (passive_level == HERETIC_LEVEL_START)
            heretic_level_upgrade();
        passive_level = HERETIC_LEVEL_FINAL;
        heretic_datum.passive_level = HERETIC_LEVEL_FINAL;
        Waiting.NoSleep(heretic_datum.update_data_for_all_viewers());
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:70
    public virtual void recharge_spells()
    {
        owner.balloon_alert(owner, I18n.T("spells recharged"));
        DmList main_path_knowledge = Dm.list();
        DmList side_path_knowledge = Dm.list();
        foreach (object k in Dm.each<object>(heretic_datum.get_researched_knowledge_by_category(HERETIC_KNOWLEDGE_TREE)))
            Dm.append(main_path_knowledge, k);
        foreach (object k in Dm.each<object>(heretic_datum.get_researched_knowledge_by_category(HERETIC_KNOWLEDGE_START)))
            Dm.append(main_path_knowledge, k);
        foreach (object k in Dm.each<object>(heretic_datum.get_researched_knowledge_by_category(HERETIC_KNOWLEDGE_DRAFT)))
            Dm.append(side_path_knowledge, k);
        foreach (object k in Dm.each<object>(heretic_datum.get_researched_knowledge_by_category(HERETIC_KNOWLEDGE_SHOP)))
            Dm.append(side_path_knowledge, k);

        foreach (datum_heretic_knowledge_spell spell in Dm.each<datum_heretic_knowledge_spell>(main_path_knowledge))
            Waiting.NoSleep(spell.add_charges(ceil(spell.max_charges * spell.path_recharge_amount), spell.path_recharge_can_surpass_cap));
        foreach (datum_heretic_knowledge_spell spell in Dm.each<datum_heretic_knowledge_spell>(side_path_knowledge))
            Waiting.NoSleep(spell.add_charges(ceil(spell.max_charges * spell.path_recharge_amount * 0.5f)));
    }
}

//---- Ash Passage
// Level 1 grants heat and ash storm immunity
// Level 2 grants lava immunity
// Level 3 grants resistance to high pressure
// tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:87
public partial class datum_status_effect_heretic_passive_ash : datum_status_effect_heretic_passive
{
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:97
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        owner.add_traits(Dm.list(TRAIT_RESISTHEAT, TRAIT_ASHSTORM_IMMUNE), REF(this));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:101
    public override void heretic_level_upgrade(datum source = null)
    {
        base.heretic_level_upgrade(source);
        ADD_TRAIT(owner, TRAIT_LAVA_IMMUNE, REF(this));
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:105
    public override void heretic_level_final(datum source = null)
    {
        base.heretic_level_final(source);
        owner.add_traits(Dm.list(TRAIT_RESISTHIGHPRESSURE, TRAIT_RESISTLOWPRESSURE), REF(this));
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:109
    public override async DmTask<object> on_remove()
    {
        owner.remove_traits(Dm.list(TRAIT_RESISTHEAT, TRAIT_ASHSTORM_IMMUNE, TRAIT_LAVA_IMMUNE, TRAIT_RESISTHIGHPRESSURE, TRAIT_RESISTLOWPRESSURE), REF(this));
        return await base.on_remove();
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:113
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        object dot = await base.tick(seconds_between_ticks);
        float seconds = Dm.num(seconds_between_ticks);
        float seconds_gained = 0;
        foreach (mob_living nearby_guy in Dm.each<mob_living>(oview(3, owner)))
        {
            if (Dm.eq(nearby_guy.stat, DEAD) || !Dm.truthy(nearby_guy.on_fire))
                continue;
            if (ismonkey(nearby_guy) && nearby_guy.mind == null)
                continue;

            seconds_gained += seconds;
            if (seconds_gained >= 6)
                break;
        }

        seconds_of_fire += seconds_gained;
        if (seconds_of_fire < 30)
            return dot;

        seconds_of_fire = 0;
        recharge_spells();
        return dot;
    }
}

//---- Void Passive
// Level 1 Cold and Low pressure resist
// Level 2 No breathe
// Level 3 No slip on water/ice
// tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:689
public partial class datum_status_effect_heretic_passive_void : datum_status_effect_heretic_passive
{
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:701
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        owner.add_traits(Dm.list(TRAIT_RESISTCOLD, TRAIT_RESISTLOWPRESSURE), REF(this));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:705
    public override void heretic_level_upgrade(datum source = null)
    {
        base.heretic_level_upgrade(source);
        ADD_TRAIT(owner, TRAIT_NOBREATH, REF(this));
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:709
    public override void heretic_level_final(datum source = null)
    {
        base.heretic_level_final(source);
        owner.add_traits(Dm.list(TRAIT_NO_SLIP_WATER, TRAIT_NO_SLIP_ICE, TRAIT_NO_SLIP_SLIDE), REF(this));
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:713
    public override async DmTask<object> on_remove()
    {
        owner.remove_traits(Dm.list(TRAIT_RESISTCOLD, TRAIT_RESISTLOWPRESSURE, TRAIT_NOBREATH, TRAIT_NO_SLIP_WATER, TRAIT_NO_SLIP_ICE, TRAIT_NO_SLIP_SLIDE), REF(this));
        return await base.on_remove();
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:717
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        object dot = await base.tick(seconds_between_ticks);
        float seconds = Dm.num(seconds_between_ticks);
        float seconds_gained = 0;
        foreach (mob_living nearby_guy in Dm.each<mob_living>(oview(4, owner)))
        {
            // -75c required - easily achievable with void chill but can also be achieved via spacing (even on icebox)
            if (Dm.eq(nearby_guy.stat, DEAD) || Dm.num(nearby_guy.bodytemperature) > T0C - 75)
                continue;
            if (ismonkey(nearby_guy) && nearby_guy.mind == null)
                continue;

            seconds_gained += seconds;
            if (seconds_gained >= 6)
                break;
        }

        seconds_of_cold += seconds_gained;
        if (seconds_of_cold < 30)
            return dot;

        seconds_of_cold = 0;
        recharge_spells();
        return dot;
    }
}
