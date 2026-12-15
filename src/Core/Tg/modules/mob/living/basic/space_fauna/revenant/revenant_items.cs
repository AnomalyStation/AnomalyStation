// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/revenant/revenant_items.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the glimmering residue a dead revenant leaves. It holds the revenant (the revenant_prison component) and
// reforms it after a minute unless it is scattered (used in hand) or thrown; one made without a revenant is inert. The var block
// is generated (D111).

//reforming
// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_items.dm:2
public partial class obj_item_ectoplasm_revenant : obj_item_ectoplasm
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_items.dm:11
    [DmParams("mapload", "revenant")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object revenant = Dm.arg(__extra, 0);
        object dot = base.Initialize(mapload, __extra);
        inert = !Dm.truthy(revenant) ? TRUE : FALSE;
        if (Dm.truthy(revenant))
        {
            Waiting.NoSleep(AddComponent(typeof(datum_component_revenant_prison), Dm.named("revenant", revenant)));
            _addtimer(Dm.@new<datum_callback>(this, nameof(reform)), 1 * MINUTES, file: "code/modules/mob/living/basic/space_fauna/revenant/revenant_items.dm", line: 16);
        }
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_items.dm:18
    public override object Destroy(float? force = null)
    {
        return base.Destroy(force);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_items.dm:21
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        if (Dm.truthy(inert))
            return await base.attack_self(user, modifiers, __extra);
        user.visible_message(
            span_notice(I18n.T("[] scatters [] in all directions.", user, this)),
            span_notice(I18n.T("You scatter [] across the area.", this)));
        await user.dropItemToGround(this);
        SEND_SIGNAL(COMSIG_RESIDUE_DISPERSE, Dm.list(this));
        qdel(this);
        return null;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_items.dm:32
    public override object throw_impact(atom hit_atom = null, datum_thrownthing throwingdatum = null, params object[] __extra)
    {
        object dot = base.throw_impact(hit_atom, throwingdatum, __extra);
        if (Dm.truthy(inert))
            return dot;
        visible_message(span_notice(I18n.T("[] breaks into particles upon impact, which fade away to nothingness.", this)));
        SEND_SIGNAL(COMSIG_RESIDUE_DISPERSE, Dm.list(this));
        qdel(this);
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_items.dm:40
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        if (Dm.truthy(inert))
            dot = Dm.add(dot, span_revennotice(I18n.T("It seems inert.")));
        else
            dot = Dm.add(dot, span_revenwarning(I18n.T("It is shifting and distorted. It would be wise to destroy this.")));
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_items.dm:47
    public override async DmTask<object> suicide_act(mob_living user = null)
    {
        user.visible_message(span_suicide(I18n.T("[] is inhaling []! It looks like [] trying to visit the shadow realm!", user, this, user.p_theyre())));
        qdel(this);
        await DmTask.CompletedTask;
        return OXYLOSS;
    }

    /// Actually moves the revenant out of ourself
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_items.dm:53
    public virtual void reform()
    {
        if (QDELETED(this) || Dm.truthy(inert))
            return;
        if (!Dm.truthy(Dm.bitand(SEND_SIGNAL(COMSIG_RESIDUE_REFORM, Dm.list(this)), COMPONENT_RESIDUE_REFORM_SUCCESS)))
        {
            inert = TRUE;
            return;
        }
        message_admins("Revenant ectoplasm was left undestroyed for 1 minute and is reforming into a new revenant.");
        visible_message(span_revenboldnotice(I18n.T("[] suddenly rises into the air before fading away.", this)));
        qdel(this);
    }
}
