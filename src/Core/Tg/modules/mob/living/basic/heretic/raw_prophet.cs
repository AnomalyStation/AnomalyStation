// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/heretic/raw_prophet.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System.Collections.Immutable;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * A funny little rolling guy who is great at scouting.
 * It can see through walls, jaunt, and create a psychic network to report its findings.
 * It can blind people to make a getaway, but also get stronger if it attacks the same target consecutively.
 */
// tg: code/modules/mob/living/basic/heretic/raw_prophet.dm:7
public partial class mob_living_basic_heretic_summon_raw_prophet : mob_living_basic_heretic_summon
{
    /// List of innate abilities we have to add.
    // tg: code/modules/mob/living/basic/heretic/raw_prophet.dm:21
    protected static readonly ImmutableArray<object> innate_abilities =
    [
        typeof(datum_action_cooldown_spell_jaunt_ethereal_jaunt_ash_long),
        typeof(datum_action_cooldown_spell_list_target_telepathy_eldritch),
        typeof(datum_action_innate_expand_sight),
    ];

    // tg: code/modules/mob/living/basic/heretic/raw_prophet.dm:27
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_wheel)));
        Waiting.NoSleep(AddElement(typeof(datum_element_death_drops), Dm.list(typeof(obj_effect_gibspawner_human), typeof(obj_item_bodypart_arm_left), typeof(obj_item_organ_eyes))));
        Waiting.NoSleep(AddComponent(typeof(datum_component_focused_attacker)));
        string on_link_message = I18n.T("You feel something new enter your sphere of mind... You hear whispers of people far away, screeches of horror and a huming of welcome to []'s Mansus Link.", this);
        string on_unlink_message = I18n.T("Your mind shatters as []'s Mansus Link leaves your mind.", this);
        Waiting.NoSleep(AddComponent(
            typeof(datum_component_mind_linker_active_linking),
            Dm.named("network_name", "Mansus Link"),
            Dm.named("chat_color", "#568b00"),
            Dm.named("post_unlink_callback", Dm.@new<datum_callback>(this, nameof(after_unlink))),
            Dm.named("speech_action_background_icon_state", "bg_heretic"),
            Dm.named("speech_action_overlay_state", "bg_heretic_border"),
            Dm.named("linker_action_path", typeof(datum_action_cooldown_spell_pointed_manse_link)),
            Dm.named("link_message", on_link_message),
            Dm.named("unlink_message", on_unlink_message)));

        grant_actions_by_list(get_innate_abilities());
        return dot;
    }

    /// Returns a list of abilities that we should add.
    // tg: code/modules/mob/living/basic/heretic/raw_prophet.dm:50
    public virtual DmList get_innate_abilities()
    {
        var returnable_list = Dm.list([.. innate_abilities]);
        Dm.append(ref returnable_list, Dm.list(Dm.kv(typeof(datum_action_cooldown_spell_pointed_blind_eldritch), BB_TARGETED_ACTION)));
        return returnable_list;
    }

    /*
     * Callback for the mind_linker component.
     * Stuns people who are ejected from the network.
     */
    // tg: code/modules/mob/living/basic/heretic/raw_prophet.dm:59
    public virtual void after_unlink(mob_living unlinked_mob = null)
    {
        if (QDELETED(unlinked_mob) || unlinked_mob.stat == DEAD)
            return;

        Waiting.Detach(unlinked_mob.emote("scream"));
        Waiting.NoSleep(unlinked_mob.AdjustParalyzed(0.5f * SECONDS)); //micro stun
    }

    // tg: code/modules/mob/living/basic/heretic/raw_prophet.dm:67
    public override async DmTask<object> melee_attack(atom target = null, DmList modifiers = null, float? ignore_cooldown = null)
    {
        SpinAnimation(speed: 5, loops: 1);
        if (target == this)
            return null;
        return await base.melee_attack(target, modifiers, ignore_cooldown);
    }
}

/// NPC variant with a less bullshit ability
// tg: code/modules/mob/living/basic/heretic/raw_prophet.dm:79
public partial class mob_living_basic_heretic_summon_raw_prophet_ruins : mob_living_basic_heretic_summon_raw_prophet
{
    // tg: code/modules/mob/living/basic/heretic/raw_prophet.dm:82
    public override DmList get_innate_abilities()
    {
        var returnable_list = Dm.list([.. innate_abilities]);
        Dm.append(ref returnable_list, Dm.list(Dm.kv(typeof(datum_action_cooldown_mob_cooldown_watcher_gaze), BB_TARGETED_ACTION)));
        return returnable_list;
    }
}
