// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/easily_fragmented.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_elements_easily_fragmented;

namespace Anomaly.Core.Tg;

/// An element for making tools fragile, giving them a chance of "snapping into tiny pieces" after they've been used.
// tg: code/datums/elements/easily_fragmented.dm:6
public partial class datum_element_easily_fragmented : datum_element
{
    // tg: code/datums/elements/easily_fragmented.dm:12
    [DmParams("target", "break_chance")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);
        if (!isitem(target))
            return ELEMENT_INCOMPATIBLE;

        this.break_chance = Dm.arg(__extra, 0);

        RegisterSignal(target, COMSIG_ITEM_AFTERATTACK, nameof(on_afterattack));
        RegisterSignal(target, COMSIG_ITEM_TOOL_ACTED, nameof(on_tool_use));
        return dot;
    }

    // tg: code/datums/elements/easily_fragmented.dm:22
    public override object Detach(datum source = null, params object[] __extra)
    {
        object dot = base.Detach(source, __extra);
        UnregisterSignal(source, Dm.list(COMSIG_ITEM_AFTERATTACK, COMSIG_ITEM_TOOL_ACTED));
        return dot;
    }

    // tg: code/datums/elements/easily_fragmented.dm:26
    [SignalHandler]
    public virtual void on_afterattack(datum source = null, atom target = null, mob user = null, DmList modifiers = null)
    {
        Waiting.NoSleep(try_break(source as obj_item, user));
    }

    // tg: code/datums/elements/easily_fragmented.dm:30
    [SignalHandler]
    public virtual void on_tool_use(datum source = null, atom target = null, mob user = null, object tool_type = null, object result = null)
    {
        Waiting.NoSleep(try_break(source as obj_item, user));
    }

    // tg: code/datums/elements/easily_fragmented.dm:34
    public virtual async DmTask try_break(obj_item source = null, mob user = null)
    {
        if (prob(Dm.num(break_chance)))
        {
            user.visible_message(span_danger(I18n.T(Tx.s_snap_into_tiny_pieces_in_hand, user, source.name, source.p_s(), user.p_their())));
            await source.deconstruct(disassembled: FALSE);
        }
    }
}
