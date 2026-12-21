// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/voidballd.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/items/voidballd.dm:1
public partial class obj_item_void_prison : obj_item
{
    // tg: code/modules/antagonists/heretic/items/voidballd.dm:9
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        transform = new matrix().Scale(0.5f);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/voidballd.dm:13
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_self(user, modifiers, __extra);
        if (Dm.truthy(dot))
            return dot;

        var living_user = (mob_living)user;
        playsound(this, SFX_SHATTER, 50, TRUE);
        playsound(this, Dm.resource("sound/effects/magic/voidblink.ogg"), 50, FALSE);
        if (IS_HERETIC_OR_MONSTER(living_user))
        {
            to_chat(living_user, span_mansus(I18n.T("You smash [], releasing its power around you!", this)));
            foreach (mob_living nearby_mob in Dm.each<mob_living>(view(3, living_user)))
            {
                if (IS_HERETIC_OR_MONSTER(nearby_mob))
                    continue;
                if (Dm.truthy(nearby_mob.has_status_effect(typeof(datum_status_effect_eldritch))))
                    continue;
                if (Dm.truthy(nearby_mob.can_block_magic(MAGIC_RESISTANCE)))
                {
                    nearby_mob.visible_message(
                        span_danger(I18n.T("A swirling, cold void wraps around [], but they burst free in a wave of heat!", nearby_mob)),
                        span_userdanger(I18n.T("A yawning void begins to open before you, but a great wave of heat bursts it apart! You are protected!!")));
                    continue;
                }
                nearby_mob.visible_message(
                    span_danger(I18n.T("A swirling, cold void wraps around []!", nearby_mob)),
                    span_userdanger(I18n.T("A yawning void opens before you! You are swallowed by the darkness, and find yourself in complete nothingness...")));
                await nearby_mob.apply_status_effect(typeof(datum_status_effect_void_prison));
            }
        }
        else if (Dm.truthy(living_user.can_block_magic(MAGIC_RESISTANCE)))
        {
            to_chat(living_user, span_hypnophrase(I18n.T("You smash [], but its power begins to encompass you!", this)));
            living_user.visible_message(
                span_danger(I18n.T("A swirling, cold void wraps around [], but they burst free in a wave of heat!", living_user)),
                span_userdanger(I18n.T("A yawning void begins to open before you, but a great wave of heat bursts it apart! You are protected!!")));
        }
        else
        {
            to_chat(living_user, span_hypnophrase(I18n.T("You smash [], but its power begins to encompass you!", this)));
            living_user.visible_message(
                span_danger(I18n.T("A swirling, cold void wraps around []!", living_user)),
                span_userdanger(I18n.T("A yawning void opens before you! You are swallowed by the darkness, and find yourself in complete nothingness...")));
            await living_user.apply_status_effect(typeof(datum_status_effect_void_prison));
        }

        qdel(this);
        return TRUE;
    }
}

// tg: code/modules/antagonists/heretic/items/voidballd.dm:57
public partial class datum_status_effect_void_prison : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/items/voidballd.dm:64
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        object dot = await base.on_creation(new_owner, __extra);
        stasis_overlay = Dm.@new<obj_effect_abstract_voidball>(new_owner);
        RegisterSignal(stasis_overlay, COMSIG_QDELETING, nameof(clear_overlay));
        Dm.append(new_owner.vis_contents, stasis_overlay);
        stasis_overlay.animate_opening();
        _addtimer(Dm.@new<datum_callback>(this, nameof(enter_prison), new_owner), 1 * SECONDS, file: "code/modules/antagonists/heretic/items/voidballd.dm", line: 69);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/voidballd.dm:72
    public override async DmTask<object> on_remove()
    {
        if (!IS_HERETIC(owner))
            await owner.apply_status_effect(typeof(datum_status_effect_void_chill), 1);
        if (stasis_overlay != null)
        {
            //Free our prisoner
            owner.remove_traits(Dm.list(TRAIT_GODMODE, TRAIT_NO_TRANSFORM, TRAIT_FORCE_WHISPER), TRAIT_STATUS_EFFECT(id));
            await owner.forceMove(get_turf(stasis_overlay));
            await stasis_overlay.forceMove(owner);
            Dm.append(owner.vis_contents, stasis_overlay);
            //Animate closing the ball
            stasis_overlay.animate_closing();
            stasis_overlay.icon_state = "voidball_closed";
            _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), stasis_overlay), 1.1f * SECONDS, file: "code/modules/antagonists/heretic/items/voidballd.dm", line: 85); // QDEL_IN
            stasis_overlay = null;
        }
        return await base.on_remove();
    }

    /// Freezes our prisoner in place
    // tg: code/modules/antagonists/heretic/items/voidballd.dm:89
    public virtual async DmTask enter_prison(mob_living prisoner = null)
    {
        // The effect ended (or the orb went out) during the second the ball took to open: nobody to jail.
        if (stasis_overlay == null || QDELETED(prisoner))
            return;
        await stasis_overlay.forceMove(prisoner.loc);
        await prisoner.forceMove(stasis_overlay);
        prisoner.add_traits(Dm.list(TRAIT_GODMODE, TRAIT_NO_TRANSFORM, TRAIT_FORCE_WHISPER), TRAIT_STATUS_EFFECT(id));
    }

    /// Makes sure to clear the ref in case the voidball ever suddenly disappears
    // tg: code/modules/antagonists/heretic/items/voidballd.dm:95
    [SignalHandler]
    public virtual void clear_overlay(datum source = null)
    {
        stasis_overlay = null;
    }
}

//----Voidball effect
// tg: code/modules/antagonists/heretic/items/voidballd.dm:100
public partial class obj_effect_abstract_voidball : obj_effect_abstract
{
    /// Plays a opening animation
    // tg: code/modules/antagonists/heretic/items/voidballd.dm:105
    public virtual void animate_opening()
    {
        flick("voidball_opening", this);
    }

    /// Plays a closing animation
    // tg: code/modules/antagonists/heretic/items/voidballd.dm:109
    public virtual void animate_closing()
    {
        flick("voidball_closing", this);
    }
}
