// The port's own code (DV1443): the folding stepladder. Not a translation; tg has no stepladder. It stands on tg's pieces: the two-handed
// component (datums/components/twohanded.dm, as the potted plant), the deployable component (datums/components/deployable.dm), simple
// rotation (datums/elements/rotation.dm), the ladder's timed climb (structures/ladders.dm start_travelling) and open space's fall blocking
// (BLOCK_Z_IN_DOWN, turfs/open/_open.dm zPassIn).
using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

[assembly: DmPortType(typeof(Anomaly.Core.Tg.obj_item_stepladder))]
[assembly: DmPortType(typeof(Anomaly.Core.Tg.obj_structure_stepladder))]

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV1443): the folded stepladder, carried in both hands (it cannot be held in one). Used in hand it unfolds into
/// <see cref="obj_structure_stepladder"/> on the tile in front of the user, facing the user's way.
/// </summary>
[DmPath("/obj/item/stepladder")]
public partial class obj_item_stepladder : obj_item
{
    public obj_item_stepladder()
    {
        name = "stepladder";
        desc = "A folding two-sided stepladder. Unfold it under an opening to climb to the deck above.";
        icon = Dm.resource("icons/obj/custom/stepladder.dmi");
        icon_state = "stepladder_folded";
        inhand_icon_state = "stepladder_folded";
        lefthand_file = Dm.resource("icons/obj/custom/stepladder_inhand.dmi");
        righthand_file = Dm.resource("icons/obj/custom/stepladder_inhand.dmi");
        w_class = WEIGHT_CLASS_HUGE;
        force = 8;
        throwforce = 10;
        throw_range = 2;
        attack_verb_continuous = Dm.list("bashes", "whacks");
        attack_verb_simple = Dm.list("bash", "whack");
    }

    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_two_handed), Dm.named("require_twohands", TRUE)));
        // the deployed ladder's own unfolding is its animation, so the deploy itself is short
        Waiting.NoSleep(AddComponent(typeof(datum_component_deployable), Dm.named("deploy_time", 0.5f * SECONDS), Dm.named("thing_to_be_deployed", typeof(obj_structure_stepladder))));
        return dot;
    }
}

/// <summary>
/// DEVIATION(DV1443): the unfolded stepladder. Dense, pullable and rotatable. Its platform reaches the floor of the level above, so it is
/// climbed only into open space over it, and only from its two step sides (its dir and the opposite one); the climb takes
/// <see cref="climb_time"/> and is announced as a ladder's is (DV371), so the clients draw the climber going up its steps. Open space over it
/// holds whoever stands there (BLOCK_Z_IN_DOWN); a mob standing there reaches the ladder under its feet to climb down (DV425 reaches up only).
/// Right click folds it back into <see cref="obj_item_stepladder"/>, which drops to the floor.
/// </summary>
[DmPath("/obj/structure/stepladder")]
public partial class obj_structure_stepladder : obj_structure
{
    /// <summary>The unfold and fold animations' length (the model's clips), deciseconds.</summary>
    public const float fold_time = 1 * SECONDS;

    /// <summary>A climb up or down, deciseconds.</summary>
    public const float climb_time = 2 * SECONDS;

    /// <summary>The icon states the client's model plays its clips by: unfolding, standing open, folding.</summary>
    public const string state_unfolding = "stepladder_unfolding", state_open = "stepladder", state_folding = "stepladder_folding";

    /// <summary>How high over the floor the folded item appears before it drops (pixels, 32 a level: half the folded ladder's height).</summary>
    public const float drop_lift = 16;

    /// <summary>True while it unfolds or folds: it cannot be climbed or folded then.</summary>
    public bool busy;

    /// <summary>Climbs going on now.</summary>
    public int climbers;

    public obj_structure_stepladder()
    {
        name = "stepladder";
        desc = "A two-sided stepladder. Its platform reaches the deck above.";
        icon = Dm.resource("icons/obj/custom/stepladder.dmi");
        icon_state = state_open;
        density = TRUE;
        anchored = FALSE;
        max_integrity = 100;
        Dm.combine(ref obj_flags, BLOCK_Z_IN_DOWN);
    }

    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_simple_rotation)));
        register_context();
        if (!Dm.truthy(mapload))
        {
            busy = true;
            icon_state = state_unfolding;
            _addtimer(Dm.@new<datum_callback>(this, nameof(finish_unfold)), fold_time, file: "stepladder.cs", line: 0);
        }
        return dot;
    }

    [DmCallable]
    public virtual void finish_unfold()
    {
        busy = false;
        icon_state = state_open;
    }

    /// <summary>The turf over the ladder, where its climber arrives.</summary>
    public turf top_turf() => GET_TURF_ABOVE(get_turf(this)) as turf;

    /// <summary>Whether someone climbs it or stands on its top: it is not rotated then (rotation.cs can_be_rotated).</summary>
    public bool occupied() => climbers > 0 || top_turf() is turf top && Dm.each<mob_living>(top).Any();

    /// <summary>Whether <paramref name="user"/> stands on the turf over the ladder.</summary>
    public bool is_above(mob user) => user != null && top_turf() is turf top && get_turf(user) == top;

    /// <summary>Whether <paramref name="user"/> stands beside one of the ladder's two step sides.</summary>
    public bool at_step_side(mob user)
    {
        turf from = get_turf(user);
        if (from == null || from.z != z || get_dist(this, from) != 1)
            return false;
        float side = get_dir(this, from);
        return side == dir || side == REVERSE_DIR(dir);
    }

    // the one reach down to the level below: the mob standing on the ladder's top reaches the ladder under its feet. Here, not in Adjacent:
    // a click's and a hover's reach (IsReachableBy) asks the mob's Adjacent, never the target's, and this is the target's hook in it
    public override async DmTask<object> CheckReachableAdjacency(atom_movable reacher = null, object reacher_range = null)
    {
        if (reacher is mob m && is_above(m))
            return TRUE;
        return await base.CheckReachableAdjacency(reacher, reacher_range);
    }

    public override object add_context(atom source = null, DmList context = null, obj_item held_item = null, mob user = null)
    {
        object dot = base.add_context(source, context, held_item, user);
        if (is_above(user))
            context[SCREENTIP_CONTEXT_LMB] = "Climb down";
        else
        {
            context[SCREENTIP_CONTEXT_LMB] = "Climb up";
            context[SCREENTIP_CONTEXT_RMB] = "Fold up";
        }
        return CONTEXTUAL_SCREENTIP_SET;
    }

    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        Dm.append(ref dot, span_info(I18n.T("[] it from a step side to climb up into open space above; [] it to fold it.", EXAMINE_HINT(I18n.T("Left-click")), EXAMINE_HINT(I18n.T("Right-click")))));
        return dot;
    }

    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_hand(user, modifiers, __extra);
        if (Dm.truthy(dot))
            return dot;
        // the climb runs on by itself, as the ladder's start_travelling (INVOKE_ASYNC)
        Waiting.Detach(is_above(user) ? climb_down(user) : climb_up(user));
        return TRUE;
    }

    public override async DmTask<object> attack_hand_secondary(mob user = null, DmList modifiers = null)
    {
        object dot = await base.attack_hand_secondary(user, modifiers);
        if (Dm.eq(dot, SECONDARY_ATTACK_CANCEL_ATTACK_CHAIN))
            return dot;
        if (!is_above(user))
            await fold(user);
        return SECONDARY_ATTACK_CANCEL_ATTACK_CHAIN;
    }

    // Whether a climb may start now; says why not to the user
    private bool can_start_climb(mob user)
    {
        if (busy)
        {
            balloon_alert(user, I18n.T("not unfolded!"));
            return false;
        }
        if (Dm.truthy(DOING_INTERACTION(user, DOAFTER_SOURCE_CLIMBING_LADDER)) || Dm.truthy(user.incapacitated))
            return false;
        if (user.buckled != null)
        {
            balloon_alert(user, I18n.T("buckled to something!"));
            return false;
        }
        return true;
    }

    public virtual async DmTask climb_up(mob user)
    {
        if (!can_start_climb(user))
            return;
        if (!at_step_side(user))
        {
            balloon_alert(user, I18n.T("climb it from a step side!"));
            return;
        }
        if (!await side_open(get_turf(user)))
        {
            balloon_alert(user, I18n.T("something's in the way!"));
            return;
        }
        if (!await room_above(user))
            return;
        playsound(this, Dm.resource("sound/effects/footstep/catwalk1.ogg"), 50, TRUE);
        user.balloon_alert_to_viewers(I18n.T("climbing up..."));
        if (!await timed_climb(user, 1))
            return;
        if (!await room_above(user) || QDELETED(this))
            return;
        playsound(this, Dm.resource("sound/effects/footstep/catwalk3.ogg"), 50, TRUE);
        await user.zMove(UP, top_turf(), ZMOVE_CHECK_PULLEDBY);
        visible_message(span_notice(I18n.T("[] climbs up [].", user, this)));
    }

    public virtual async DmTask climb_down(mob user)
    {
        if (!can_start_climb(user))
            return;
        turf landing = await landing_turf(user);
        if (landing == null)
        {
            balloon_alert(user, I18n.T("no room to climb down!"));
            return;
        }
        playsound(this, Dm.resource("sound/effects/footstep/catwalk2.ogg"), 50, TRUE);
        user.balloon_alert_to_viewers(I18n.T("climbing down..."));
        if (!await timed_climb(user, -1))
            return;
        landing = await landing_turf(user);
        if (landing == null || QDELETED(this) || !is_above(user))
            return;
        playsound(this, Dm.resource("sound/effects/footstep/catwalk4.ogg"), 50, TRUE);
        await user.zMove(DOWN, landing, ZMOVE_CHECK_PULLEDBY | ZMOVE_IGNORE_OBSTACLES);
        visible_message(span_notice(I18n.T("[] climbs down [].", user, this)));
    }

    // The climb's wait, announced to the clients as a ladder's (DV371); false when it was given up
    private async DmTask<bool> timed_climb(mob user, int dz)
    {
        climbers++;
        LevelRides.Start(user, dz, climb_time);
        try
        {
            return Dm.truthy(await do_after(user, climb_time, target: this, interaction_key: DOAFTER_SOURCE_CLIMBING_LADDER));
        }
        finally
        {
            LevelRides.End(user);
            climbers--;
        }
    }

    // Open space over the ladder with nothing dense in it; says why not to the user
    private async DmTask<bool> room_above(mob user)
    {
        turf top = top_turf();
        if (top == null || !isopenspaceturf(top))
        {
            balloon_alert(user, I18n.T("no opening above!"));
            return false;
        }
        if (Dm.truthy(await top.is_blocked_turf(TRUE)))
        {
            balloon_alert(user, I18n.T("something's in the way above!"));
            return false;
        }
        return true;
    }

    /// <summary>
    /// The step side a climber from the top steps down to: the one the climber faces when it faces along the ladder, else the ladder's front;
    /// the other side when that one is blocked (a wall, a dense thing, or an edge closed by a window or railing); null when both are. The client draws the climb on the same side (LadderPull).
    /// </summary>
    public async DmTask<turf> landing_turf(mob user)
    {
        float first = user.dir == dir || user.dir == REVERSE_DIR(dir) ? user.dir : dir;
        foreach (float side in new[] { first, REVERSE_DIR(first) })
        {
            if (get_step(this, side) is turf t && !Dm.truthy(t.density) && !Dm.truthy(await t.is_blocked_turf(TRUE)) && await side_open(t))
                return t;
        }
        return null;
    }

    // Nothing on the edge between the ladder's tile and the step side's (a directional window, a railing): tg's reach rule (turf Adjacent)
    private async DmTask<bool> side_open(turf side)
        => side != null && get_turf(this) is turf here && Dm.truthy(await here.Adjacent(side));

    public virtual async DmTask fold(mob user)
    {
        if (busy || climbers > 0)
            return;
        if (!Dm.truthy(await user.can_perform_action(this)))
            return;
        busy = true;
        icon_state = state_folding;
        playsound(this, Dm.resource("sound/items/tools/ratchet.ogg"), 50, TRUE);
        user.visible_message(span_notice(I18n.T("[] folds [].", user, this)), span_notice(I18n.T("You fold [].", this)));
        _addtimer(Dm.@new<datum_callback>(this, nameof(finish_fold)), fold_time, file: "stepladder.cs", line: 0);
    }

    [DmCallable]
    public virtual void finish_fold()
    {
        if (QDELETED(this) || loc is not turf here)
            return;
        var folded = Dm.@new<obj_item_stepladder>(here);
        FlightSeam.LetFall(folded, drop_lift);
        qdel(this);
    }

    public override async DmTask<object> Moved(atom old_loc = null, object movement_dir = null, object forced = null, DmList old_locs = null, float? momentum_change = null)
    {
        object dot = await base.Moved(old_loc, movement_dir, forced, old_locs, momentum_change);
        // what stood on its top falls once it is pulled away
        if (old_loc is turf was)
            drop_from_top(GET_TURF_ABOVE(was) as turf);
        return dot;
    }

    public override object Destroy(float? force = null)
    {
        turf top = top_turf();
        obj_flags = Dm.bitand(obj_flags, ~(int)BLOCK_Z_IN_DOWN);
        drop_from_top(top);
        return base.Destroy(force);
    }

    private static void drop_from_top(turf top)
    {
        if (top == null)
            return;
        foreach (atom_movable thing in Dm.each<atom_movable>(top).ToList())
            Waiting.Detach(top.zFall(thing));
    }
}
