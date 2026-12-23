// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/structures/lock_final.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The tear to the Labyrinth's heart that the Path of Knock's ascension opens, and the eldritch monsters ghosts become through it.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_structures_lock_final;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/structures/lock_final.dm:1
public partial class obj_structure_lock_tear : obj_structure
{
    /// A static list of heretic summons we cam create, automatically populated from heretic monster subtypes
    // tg: code/modules/antagonists/heretic/structures/lock_final.dm:19
    private static DmList monster_types
    {
        get => TgState.Current.obj_structure_lock_tear__monster_types;
        set => TgState.Current.obj_structure_lock_tear__monster_types = value;
    }

    /// A static list of heretic summons which we should not create
    // tg: code/modules/antagonists/heretic/structures/lock_final.dm:21
    private static DmList monster_types_blacklist => TgState.Current.obj_structure_lock_tear__monster_types_blacklist ??= Dm.list(
        typeof(mob_living_basic_heretic_summon_armsy),
        typeof(mob_living_basic_heretic_summon_star_gazer));

    // tg: code/modules/antagonists/heretic/structures/lock_final.dm:26
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        var ascendant_mind = Dm.arg(__extra, 0) as datum_mind;
        object dot = base.Initialize(mapload, __extra);
        transform = Dm.@new<matrix>(transform).Scale(3);
        if (monster_types == null)
            monster_types = Dm.sub(subtypesof(typeof(mob_living_basic_heretic_summon)), monster_types_blacklist) as DmList;
        if (ascendant_mind != null)
        {
            ascendee = ascendant_mind;
            RegisterSignals(ascendant_mind.current, Dm.list(COMSIG_LIVING_DEATH, COMSIG_QDELETING), nameof(end_madness));
        }
        Waiting.NoSleep(SSpoints_of_interest.make_point_of_interest(this));
        Waiting.Detach(poll_ghosts());
        return dot;
    }

    /// Ask ghosts if they want to make some noise
    // tg: code/modules/antagonists/heretic/structures/lock_final.dm:38
    public virtual async DmTask poll_ghosts()
    {
        var candidates = await SSpolling.poll_ghost_candidates(
            I18n.T(Tx.would_you_like_to_be_a_random, span_notice(I18n.T(Tx.eldritch_monster))),
            check_jobban: ROLE_SENTIENCE,
            role: ROLE_SENTIENCE,
            poll_time: 10 * SECONDS,
            ignore_category: POLL_IGNORE_HERETIC_MONSTER,
            alert_pic: this,
            role_name_text: I18n.T(Tx.eldritch_monster)) as DmList;
        while (Dm.num(LAZYLEN(candidates)) > 0)
        {
            var candidate = pick_n_take(candidates) as mob_dead_observer;
            await ghost_to_monster(candidate, should_ask: FALSE);
        }
        gathering_candidates = FALSE;
    }

    /// Destroy the rift if you kill the heretic
    // tg: code/modules/antagonists/heretic/structures/lock_final.dm:46
    [SignalHandler]
    public virtual void end_madness(datum former_master = null)
    {
        var our_turf = get_turf(this);
        playsound(our_turf, Dm.resource("sound/effects/magic/castsummon.ogg"), 100, TRUE);
        visible_message(span_boldwarning(I18n.T(Tx.the_rip_in_space_spasms_and_disappears)));
        UnregisterSignal(former_master, Dm.list(COMSIG_LIVING_DEATH, COMSIG_QDELETING)); // Just in case they die THEN delete
        Dm.@new<obj_effect_temp_visual_destabilising_tear>(our_turf);
        qdel(this);
    }

    // tg: code/modules/antagonists/heretic/structures/lock_final.dm:55
    public override async DmTask<object> attack_ghost(mob_dead_observer user = null)
    {
        object dot = await base.attack_ghost(user);
        if (Dm.truthy(dot) || Dm.truthy(gathering_candidates))
            return dot;
        await ghost_to_monster(user);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/structures/lock_final.dm:60
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        var result = await base.examine(user, __extra) as DmList;
        if (!isobserver(user) || Dm.truthy(gathering_candidates))
            return result;
        Dm.append(result, span_notice(I18n.T(Tx.you_can_use_this_to_enter_the)));
        return result;
    }

    /// Turn a ghost into an 'orrible beast
    // tg: code/modules/antagonists/heretic/structures/lock_final.dm:67
    public virtual async DmTask<object> ghost_to_monster(mob_dead_observer user = null, object should_ask = null)
    {
        if (should_ask == null || Dm.truthy(should_ask))
        {
            object ask = await tgui_alert(user, I18n.T(Tx.become_a_monster), I18n.T(Tx.ascended_rift), Dm.list(I18n.T(Tx.yes), I18n.T(Tx.no)));
            if (!Dm.eq(ask, I18n.T(Tx.yes)) || QDELETED(this) || QDELETED(user))
                return FALSE;
        }
        var monster_type = pick(monster_types) as Type;
        var monster = Dm.@new(monster_type, loc) as mob_living;
        monster.PossessByPlayer(user.key);
        monster.set_name();
        ADD_TRAIT(monster, TRAIT_HERETIC_SUMMON, INNATE_TRAIT);
        var woohoo_free_antag = Dm.@new<datum_antagonist_heretic_monster>(this);
        await monster.mind.add_antag_datum(woohoo_free_antag);
        if (ascendee != null)
        {
            // SET_FACTION_AND_ALLIES_FROM (__DEFINES/mobfactions.dm:119)
            monster.set_faction(ascendee.current.get_faction());
            monster.set_allies(LAZYLISTDUPLICATE(ascendee.current.allies));
            await woohoo_free_antag.set_owner(ascendee);
        }
        var kill_all_your_friends = Dm.@new<datum_objective>();
        kill_all_your_friends.owner = monster.mind;
        kill_all_your_friends.explanation_text = I18n.T(Tx.the_stations_crew_must_be_culled);
        kill_all_your_friends.completed = TRUE;
        Dm.append(woohoo_free_antag.objectives, kill_all_your_friends);
        return null;
    }

    // tg: code/modules/antagonists/heretic/structures/lock_final.dm:91
    public override async DmTask<object> move_crushed(atom_movable pusher = null, float? force = null, object direction = null)
    {
        await DmTask.CompletedTask;
        return FALSE;
    }

    // tg: code/modules/antagonists/heretic/structures/lock_final.dm:94
    public override object Destroy(float? force = null)
    {
        if (ascendee != null)
            ascendee = null;
        return base.Destroy(force);
    }
}

// tg: code/modules/antagonists/heretic/structures/lock_final.dm:99
public partial class obj_effect_temp_visual_destabilising_tear : obj_effect_temp_visual
{
    // tg: code/modules/antagonists/heretic/structures/lock_final.dm:108
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        transform = Dm.@new<matrix>(transform).Scale(3);
        animate(this, Dm.named("transform", new matrix().Scale(3.2f)), Dm.named("time", 0.15f * SECONDS));
        animate(Dm.named("transform", new matrix().Scale(0.2f)), Dm.named("time", 0.75f * SECONDS));
        animate(Dm.named("transform", new matrix().Scale(3, 0)), Dm.named("time", 0.1f * SECONDS));
        animate(this, Dm.named("color", COLOR_WHITE), Dm.named("time", 0.25f * SECONDS), Dm.named("flags", ANIMATION_PARALLEL));
        animate(Dm.named("color", COLOR_VOID_PURPLE), Dm.named("time", 0.3f * SECONDS));
        return dot;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/heretic/structures/lock_final.dm:19
    internal DmList obj_structure_lock_tear__monster_types;
    // tg: code/modules/antagonists/heretic/structures/lock_final.dm:21
    internal DmList obj_structure_lock_tear__monster_types_blacklist;
}
