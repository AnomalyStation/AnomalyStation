// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/manse_link.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/manse_link.dm:2
public partial class datum_action_cooldown_spell_pointed_manse_link : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/antagonists/heretic/magic/manse_link.dm:25
    [DmParams("Target")]
    public override async DmTask New(params object[] __extra)
    {
        object Target = Dm.arg(__extra, 0);
        await base.New(__extra);
        if (!(Target is datum_component_mind_linker))
        {
            stack_trace(Dm.text("[] ([]) was instantiated on a non-mind_linker target, this doesn't work.", name, type), "code/modules/antagonists/heretic/magic/manse_link.dm", 27);
            qdel(this);
        }
    }

    // tg: code/modules/antagonists/heretic/magic/manse_link.dm:30
    public override async DmTask<object> is_valid_target(atom cast_on = null)
    {
        object dot = await base.is_valid_target(cast_on);
        if (!Dm.truthy(dot))
            return FALSE;

        return isliving(cast_on) ? TRUE : FALSE;
    }

    // tg: code/modules/antagonists/heretic/magic/manse_link.dm:37
    public override async DmTask<object> before_cast(atom cast_on = null)
    {
        object dot = await base.before_cast(cast_on);
        if (Dm.truthy(Dm.bitand(dot, SPELL_CANCEL_CAST)))
            return dot;

        // If we fail to link, cancel the spell.
        if (!Dm.truthy(await do_linking(cast_on as mob_living)))
            return Dm.bitor(dot, SPELL_CANCEL_CAST);
        return dot;
    }

    /**
     * The actual process of linking [linkee] to our network.
     */
    // tg: code/modules/antagonists/heretic/magic/manse_link.dm:48
    public virtual async DmTask<object> do_linking(mob_living linkee = null)
    {
        var linker = target as datum_component_mind_linker;
        if (linkee.stat == DEAD)
        {
            to_chat(owner, span_warning(I18n.T("They're dead!")));
            return FALSE;
        }

        to_chat(owner, span_notice(I18n.T("You begin linking []'s mind to yours...", linkee)));
        to_chat(linkee, span_warning(I18n.T("You feel your mind being pulled somewhere... connected... intertwined with the very fabric of reality...")));

        if (!Dm.truthy(await do_after(owner as atom_movable, link_time, linkee, cog_icon: null)))
        {
            to_chat(owner, span_warning(I18n.T("You fail to link to []'s mind.", linkee)));
            to_chat(linkee, span_warning(I18n.T("The foreign presence leaves your mind.")));
            return FALSE;
        }

        if (QDELETED(this) || QDELETED(owner) || QDELETED(linkee))
            return FALSE;

        if (!Dm.truthy(linker.link_mob(linkee)))
        {
            to_chat(owner, span_warning(I18n.T("You can't seem to link to []'s mind.", linkee)));
            to_chat(linkee, span_warning(I18n.T("The foreign presence leaves your mind.")));
            return FALSE;
        }

        return TRUE;
    }
}
