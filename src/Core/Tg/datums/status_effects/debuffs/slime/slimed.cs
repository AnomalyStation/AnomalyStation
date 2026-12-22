// Translated from tgstation (snapshot 1d99bd7f): code/datums/status_effects/debuffs/slime/slimed.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/datums/status_effects/debuffs/slime/slimed.dm:6
public partial class atom_movable_screen_alert_status_effect_slimed : atom_movable_screen_alert_status_effect
{
    // tg: code/datums/status_effects/debuffs/slime/slimed.dm:13
    public override async DmTask<object> Click(object location = null, object control = null, object @params = null)
    {
        object dot = await base.Click(location, control, @params);
        if (!Dm.truthy(dot))
            return FALSE;
        if (!Dm.truthy(can_wash()))
            return FALSE;
        Waiting.Detach(remove_slime());
        return TRUE;
    }

    /// Confirm that we are capable of washing off slime
    // tg: code/datums/status_effects/debuffs/slime/slimed.dm:23
    public virtual object can_wash()
    {
        mob_living living_owner = owner as mob_living;
        if (!Dm.truthy(living_owner.can_resist()))
            return FALSE;
        if (Dm.truthy(DOING_INTERACTION_WITH_TARGET(owner, owner)))
            return FALSE;
        if (Dm.locate<datum_status_effect_fire_handler_wet_stacks>(living_owner.status_effects) != null)
            return FALSE; // Don't double dip with washing
        return TRUE;
    }

    /// Try to get rid of it
    // tg: code/datums/status_effects/debuffs/slime/slimed.dm:34
    public virtual async DmTask remove_slime()
    {
        owner.balloon_alert(owner, I18n.T("cleaning off slime..."));
        datum_status_effect_slimed slime_effect = (owner as mob_living).has_status_effect(typeof(datum_status_effect_slimed)) as datum_status_effect_slimed;
        while (!QDELETED(this) && slime_effect != null)
        {
            if (!Dm.truthy(can_wash()))
                return;
            float clean_interval = HAS_TRAIT(owner, TRAIT_WOUND_LICKER) ? 1.2f * SECONDS : 1.5f * SECONDS;
            owner.Shake(2, 0, duration: clean_interval * 0.8f, shake_interval: 0.05f * SECONDS);
            if (!Dm.truthy(await do_after(owner, clean_interval, owner)))
                return;
            slime_effect.remove_stacks();
        }
    }
}

// tg: code/datums/status_effects/debuffs/slime/slimed.dm:47
public partial class datum_status_effect_slimed : datum_status_effect
{
    // tg: code/datums/status_effects/debuffs/slime/slimed.dm:2  #define MIN_WATER_STACKS 5
    /// The minimum amount of water stacks needed to start washing off the slime.
    private const int MIN_WATER_STACKS = 5;
    // tg: code/datums/status_effects/debuffs/slime/slimed.dm:4  #define MIN_HEALTH 10
    /// The minimum amount of health a mob has to have before the status effect is removed.
    private const int MIN_HEALTH = 10;

    // tg: code/datums/status_effects/debuffs/slime/slimed.dm:59
    [DmParams("new_owner", "slime_color", "rainbow")]
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        object slime_color = Dm.arg(__extra, 0) ?? COLOR_SLIME_GREY;
        object rainbow = Dm.arg(__extra, 1) ?? FALSE;
        this.slime_color = slime_color;
        this.rainbow = rainbow;
        return await base.on_creation(new_owner, Dm.forward(__extra, slime_color, rainbow));
    }

    // tg: code/datums/status_effects/debuffs/slime/slimed.dm:64
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        if (Dm.num(owner.get_organic_health()) <= MIN_HEALTH)
            return FALSE;
        to_chat(owner, span_userdanger(I18n.T("You have been covered in a thick layer of slime! Find a way to wash it off!")));
        return await base.on_apply(__extra);
    }

    // tg: code/datums/status_effects/debuffs/slime/slimed.dm:70
    public override async DmTask<object> on_remove()
    {
        owner.remove_shared_particles(Dm.truthy(rainbow) ? "slimed_rainbow" : Dm.text("slimed_[]", slime_color));
        return null;
    }

    // tg: code/datums/status_effects/debuffs/slime/slimed.dm:73
    public override async DmTask update_particles()
    {
        var holder = owner.add_shared_particles(Dm.truthy(rainbow) ? typeof(particles_slime_rainbow) : typeof(particles_slime),
            Dm.truthy(rainbow) ? "slimed_rainbow" : Dm.text("slimed_[]", slime_color)) as obj_effect_abstract_shared_particle_holder;
        if (!Dm.truthy(rainbow))
            ((particles)holder.particles).color = Dm.text("[]a0", slime_color);
    }

    // tg: code/datums/status_effects/debuffs/slime/slimed.dm:78
    public virtual void remove_stacks(float? stacks_to_remove = null)
    {
        stacks_to_remove ??= 1;
        slime_stacks -= stacks_to_remove.Value; // lose 1 stack per second
        if (slime_stacks <= 0)
        {
            to_chat(owner, span_notice(I18n.T("You manage to wash off the layer of slime completely.")));
            qdel(this);
            return;
        }

        if (prob(10))
            to_chat(owner, span_warning(I18n.T("The layer of slime is slowly getting thinner.")));
    }

    // tg: code/datums/status_effects/debuffs/slime/slimed.dm:88
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        float spt = Dm.num(seconds_between_ticks);
        // remove from the mob once we have dealt enough damage
        if (Dm.num(owner.get_organic_health()) <= MIN_HEALTH)
        {
            to_chat(owner, span_warning(I18n.T("You feel the layer of slime crawling off of your weakened body.")));
            qdel(this);
            return null;
        }

        // handle washing slime off
        var wetness = Dm.locate<datum_status_effect_fire_handler_wet_stacks>(owner.status_effects);
        if (wetness != null && Dm.num(wetness.stacks) > (MIN_WATER_STACKS * spt))
        {
            wetness.adjust_stacks(-5 * spt);
            remove_stacks(spt); // 1 per second
            if (slime_stacks <= 0)
                return null;
        }

        // otherwise deal brute damage
        await owner.apply_damage(rand(2, 4) * spt, damagetype: BRUTE);

        if (SPT_PROB(10, spt))
        {
            string feedback_text = pick(
                I18n.T("Your entire body screams with pain"),
                I18n.T("Your skin feels like it's coming off"),
                I18n.T("Your body feels like it's melting together")) as string;
            to_chat(owner, span_userdanger(I18n.T("[] as the layer of slime eats away at you!", feedback_text)));
        }
        return null;
    }

    // tg: code/datums/status_effects/debuffs/slime/slimed.dm:114
    public override object get_examine_text(mob examiner = null)
    {
        return span_warning(I18n.T("[] [] covered in bubbling slime!", owner.p_They(), owner.p_are()));
    }
}
