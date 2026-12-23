// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/revenant_prison.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_components_revenant_prison;

namespace Anomaly.Core.Tg;

// The whole file: the prison a dormant revenant waits in. Its ectoplasm holds it and reforms it after a minute; scattered near a
// mirror that is a cozy revenant home, the prison moves into the mirror (which gives the revenant Mirror Talk) and lets it out when
// the mirror breaks. A round-start cursed mirror holds an empty prison that makes a new revenant when it breaks. The var block is
// generated (D111).

// tg: code/datums/components/revenant_prison.dm:1
public partial class datum_component_revenant_prison : datum_component
{
    // tg: code/datums/components/revenant_prison.dm:11
    [DmParams("revenant", "create_on_release")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        mob_living_basic_revenant revenant = Dm.arg(__extra, 0) as mob_living_basic_revenant;
        object create_on_release = Dm.arg(__extra, 1);
        if (Dm.truthy(create_on_release))
        {
            // tg: `return ..()` without setting src.create_on_release: the component's var keeps its default
            return await base.Initialize(__extra);
        }
        if (revenant == null || !isobj(parent))
            return COMPONENT_INCOMPATIBLE;
        object dot = await base.Initialize(__extra);

        this.revenant = revenant;
        revenant.dormant = TRUE;
        old_ckey = revenant.client?.ckey;
        await revenant.forceMove(parent as atom);
        return dot;
    }

    // tg: code/datums/components/revenant_prison.dm:23
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref mirror_talk);
        if (revenant?.client != null)
            revenant.ghostize(can_reenter_corpse: FALSE);
        QDEL_NULL(ref revenant);
        return base.Destroy(force);
    }

    // tg: code/datums/components/revenant_prison.dm:30
    [SignalHandler]
    public virtual void on_parent_break(obj source = null, object damage_flags = null)
    {
        source.visible_message(span_revenwarning(I18n.T(Tx.the_revenant_cackles_as_it_escapes_from, source)));
        playsound(source.loc, Dm.resource("sound/effects/chemistry/ahaha.ogg"), 100, TRUE);
        // tg calls release_revenant(source, cause = ...): the named cause wins over the positional source
        Waiting.Detach(release_revenant(cause: Dm.text("[] breaking", parent)));
    }

    // tg: code/datums/components/revenant_prison.dm:36
    [SignalHandler]
    public virtual void on_dispersed()
    {
        foreach (obj new_home in Dm.each<obj>(view(3, get_turf(parent))))
        {
            if (!HAS_TRAIT(new_home, TRAIT_COZY_REVENANT_HOME))
                continue;
            REMOVE_TRAIT(new_home, TRAIT_COZY_REVENANT_HOME, INNATE_TRAIT);
            Waiting.NoSleep(new_home.TakeComponent(this));
            new_home.visible_message(span_revenwarning(I18n.T(Tx.a_dismal_moan_echoes_as_particles_of, parent, new_home)));
            log_game(Dm.text("A revenant was trapped inside []", new_home));
            message_admins(Dm.text("A revenant was trapped inside [] []", new_home, ADMIN_JMP(new_home)));
            return;
        }
    }

    // tg: code/datums/components/revenant_prison.dm:48
    [SignalHandler]
    public virtual object on_residue_reform(obj source = null)
    {
        // a SIGNAL_HANDLER proc does not sleep: reform's async parts (the ghost poll) are detached inside it
        if (Waiting.NoSleep(release_revenant(cause: "ectoplasm reforming")))
            return COMPONENT_RESIDUE_REFORM_SUCCESS;
        return null;
    }

    // tg: code/datums/components/revenant_prison.dm:53
    public virtual async DmTask<bool> release_revenant(object cause = null)
    {
        if (Dm.truthy(create_on_release))
            revenant = Dm.@new<mob_living_basic_revenant>(get_turf(parent));
        if (mirror_talk != null)
            await mirror_talk.Remove(revenant);
        mob_living_basic_revenant our_guy = revenant;
        obj old_home = parent as obj;
        revenant = null;
        qdel(this);
        if (our_guy == null)
            return false;
        message_admins(Dm.text("[] [] has been released from [] []. Cause: []", our_guy, ADMIN_FLW(our_guy), old_home, ADMIN_JMP(old_home), cause));
        if (!await our_guy.reform(old_ckey))
        {
            message_admins(Dm.text("Failed to reform [].", our_guy));
            return false;
        }
        return true;
    }

    // tg: code/datums/components/revenant_prison.dm:70
    [SignalHandler]
    public virtual void shift_reflection(datum source = null, obj_effect_abstract reflection = null)
    {
        apply_wibbly_filters(reflection);
    }

    // tg: code/datums/components/revenant_prison.dm:74
    [SignalHandler]
    public virtual void on_parent_examine(datum source = null, mob user = null, DmList examine_list = null)
    {
        if (istype(parent, typeof(obj_structure_mirror)))
            examine_list.Add(span_revenwarning(I18n.T(Tx.the_reflection_is_shifting_and_distorted)));
    }

    // tg: code/datums/components/revenant_prison.dm:79
    public override async DmTask RegisterWithParent()
    {
        RegisterSignal(parent, COMSIG_ATOM_EXAMINE, nameof(on_parent_examine));
        RegisterSignal(parent, COMSIG_ATOM_BREAK, nameof(on_parent_break));
        RegisterSignal(parent, COMSIG_RESIDUE_DISPERSE, nameof(on_dispersed));
        RegisterSignal(parent, COMSIG_RESIDUE_REFORM, nameof(on_residue_reform));
        RegisterSignal(parent, COMSIG_REFLECTED_IMAGE_UPDATED, nameof(shift_reflection));
        await DmTask.CompletedTask;
    }

    // tg: code/datums/components/revenant_prison.dm:86
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        UnregisterSignal(parent, COMSIG_ATOM_EXAMINE);
        UnregisterSignal(parent, COMSIG_ATOM_BREAK);
        UnregisterSignal(parent, COMSIG_RESIDUE_DISPERSE);
        UnregisterSignal(parent, COMSIG_RESIDUE_REFORM);
        UnregisterSignal(parent, COMSIG_REFLECTED_IMAGE_UPDATED);
        await DmTask.CompletedTask;
    }

    // tg: code/datums/components/revenant_prison.dm:93
    public override async DmTask<object> PostTransfer(datum new_parent = null)
    {
        if (revenant == null)
            return null;
        await revenant.forceMove(new_parent as atom);
        if (istype(new_parent, typeof(obj_structure_mirror)))
        {
            mirror_talk = Dm.@new<datum_action_mirror_talk>();
            await mirror_talk.Grant(revenant);
        }
        else
        {
            // tg runtimes on a null mirror_talk here (a home that is no mirror, taken first): nothing to take away
            if (mirror_talk != null)
                await mirror_talk.Remove(revenant);
            QDEL_NULL(ref mirror_talk);
        }
        return null;
    }
}
