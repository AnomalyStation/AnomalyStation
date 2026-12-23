// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/cosmic_runes.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// Cosmic Rune: the spell keeps two linked runes; invoking one teleports the user, whoever they pull and everyone starred who stands
// on it to the other.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_cosmic_runes;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:2
public partial class datum_action_cooldown_spell_cosmic_rune : datum_action_cooldown_spell
{
    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:25
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);
        var first_rune_resolved = first_rune?.resolve() as obj_effect_cosmic_rune;
        var second_rune_resolved = second_rune?.resolve() as obj_effect_cosmic_rune;
        if (first_rune_resolved != null && second_rune_resolved != null)
        {
            var new_rune = Dm.@new<obj_effect_cosmic_rune>(get_turf(cast_on));
            Dm.@new(rune_remove_effect, get_turf(first_rune_resolved));
            QDEL_NULL(ref first_rune_resolved);
            first_rune = WEAKREF(second_rune_resolved) as datum_weakref;
            second_rune = WEAKREF(new_rune) as datum_weakref;
            second_rune_resolved.link_rune(new_rune);
            new_rune.link_rune(second_rune_resolved);
            return dot;
        }
        if (first_rune_resolved == null)
        {
            first_rune = make_new_rune(get_turf(cast_on), second_rune_resolved);
            return dot;
        }
        if (second_rune_resolved == null)
            second_rune = make_new_rune(get_turf(cast_on), first_rune_resolved);
        return dot;
    }

    /// Returns a weak reference to a new rune, linked to an existing rune if provided
    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:46
    public virtual datum_weakref make_new_rune(turf target_turf = null, obj_effect_cosmic_rune other_rune = null)
    {
        var new_rune = Dm.@new<obj_effect_cosmic_rune>(target_turf);
        if (other_rune != null)
        {
            other_rune.link_rune(new_rune);
            new_rune.link_rune(other_rune);
        }
        return WEAKREF(new_rune) as datum_weakref;
    }
}

/// A rune that allows you to teleport to the location of a linked rune.
// tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:54
public partial class obj_effect_cosmic_rune : obj_effect
{
    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:67
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        add_cosmic_silicon_image(this);
        ADD_TRAIT(this, TRAIT_MOPABLE, INNATE_TRAIT);
        DmList loc_connections = TgState.Current.obj_effect_cosmic_rune__Initialize__loc_connections ??= Dm.list(
            Dm.kv(COMSIG_ATOM_ENTERED, nameof(on_entered)),
            Dm.kv(COMSIG_ATOM_EXITED, nameof(on_exited)));
        Waiting.NoSleep(AddElement(typeof(datum_element_connect_loc), loc_connections));
        foreach (mob_living mobs in Dm.each<mob_living>(get_turf(this)?.contents))
            RegisterSignal(mobs, COMSIG_ATOM_ATTACK_HAND, nameof(on_attack_self));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:81
    public override async DmTask<object> attack_paw(mob user = null, DmList modifiers = null)
        => await attack_hand(user, modifiers);

    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:84
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_hand(user, modifiers, __extra);
        if (Dm.truthy(dot))
            return dot;
        if (linked_rune == null)
        {
            balloon_alert(user, I18n.T(Tx.no_linked_rune));
            fail_invoke();
            return null;
        }
        if (!Dm.@in(user, get_turf(this)?.contents))
        {
            balloon_alert(user, I18n.T(Tx.not_close_enough));
            fail_invoke();
            return null;
        }
        if (Dm.truthy(user.has_status_effect(typeof(datum_status_effect_star_mark))))
        {
            balloon_alert(user, I18n.T(Tx.blocked_by_star_mark));
            fail_invoke();
            return null;
        }
        await invoke(user as mob_living);
        return null;
    }

    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:101
    [SignalHandler]
    public virtual void on_entered(datum source = null, atom_movable arrived = null)
    {
        if (!isliving(arrived))
            return;
        RegisterSignal(arrived, COMSIG_ATOM_ATTACK_HAND, nameof(on_attack_self));
    }

    /// If something clicks on themselves while on top of the rune, we instead will act as if they clicked on the rune instead
    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:108
    [SignalHandler]
    public virtual object on_attack_self(datum source = null, mob_living user = null)
    {
        if (source == user)
        {
            Waiting.Detach(attack_hand(user)); // INVOKE_ASYNC
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }
        return null;
    }

    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:114
    [SignalHandler]
    public virtual void on_exited(datum source = null, object exiter = null)
    {
        UnregisterSignal(exiter as datum, COMSIG_ATOM_ATTACK_HAND);
    }

    /// For invoking the rune
    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:118
    public virtual async DmTask invoke(mob_living user = null)
    {
        var linked_rune_resolved = linked_rune?.resolve() as obj_effect_cosmic_rune;
        Dm.@new(rune_effect, get_turf(this));
        atom_movable pulled_thing = null;
        if (IS_HERETIC(user))
        {
            if (user.pulling != null)
            {
                pulled_thing = user.pulling;
                await do_teleport(user.pulling, get_turf(linked_rune_resolved), no_effects: TRUE, channel: TELEPORT_CHANNEL_MAGIC);
            }
        }
        await do_teleport(
            user,
            get_turf(linked_rune_resolved),
            no_effects: TRUE,
            channel: TELEPORT_CHANNEL_MAGIC,
            asoundin: Dm.resource("sound/effects/magic/cosmic_energy.ogg"),
            asoundout: Dm.resource("sound/effects/magic/cosmic_energy.ogg"));
        if (pulled_thing != null) // Regrab after the teleports are done
            await user.start_pulling(pulled_thing);
        foreach (mob_living person_on_rune in Dm.each<mob_living>(get_turf(this)?.contents))
        {
            if (Dm.truthy(person_on_rune.has_status_effect(typeof(datum_status_effect_star_mark))))
                await do_teleport(person_on_rune, get_turf(linked_rune_resolved), no_effects: TRUE, channel: TELEPORT_CHANNEL_MAGIC);
        }
        if (!IS_HERETIC(user))
            await user.apply_status_effect(typeof(datum_status_effect_star_mark));
        Dm.@new(rune_effect, get_turf(linked_rune_resolved));
    }

    /// For if someone failed to invoke the rune
    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:142
    public virtual void fail_invoke()
    {
        visible_message(span_warning(I18n.T(Tx.the_rune_pulses_with_a_small_flash)));
        string oldcolor = rgb(255, 255, 255);
        color = rgb(150, 50, 200);
        animate(this, Dm.named("color", oldcolor), Dm.named("time", 5));
        _addtimer(Dm.@new<datum_callback>(this, nameof(update_atom_colour)), 0.5f * SECONDS, file: "code/modules/antagonists/heretic/magic/cosmic_runes.dm", line: 148);
    }

    /// For linking a new rune
    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:151
    public virtual void link_rune(obj_effect_cosmic_rune new_rune = null)
    {
        linked_rune = WEAKREF(new_rune) as datum_weakref;
    }

    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:155
    public override object Destroy(float? force = null)
    {
        var linked_rune_resolved = linked_rune?.resolve() as obj_effect_cosmic_rune;
        if (linked_rune_resolved != null)
            linked_rune_resolved.unlink_rune();
        return base.Destroy(force);
    }

    /// Used for unlinking the other rune if this rune gets destroyed
    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:162
    public virtual void unlink_rune()
    {
        linked_rune = null;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:73
    internal DmList obj_effect_cosmic_rune__Initialize__loc_connections;
}
