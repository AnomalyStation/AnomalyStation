// Translated from tgstation (snapshot 1d99bd7f): code/modules/spells/spell_types/shapeshift/wolf.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The wolf form spell and its hood are data only.
// tg: code/modules/spells/spell_types/shapeshift/wolf.dm:12
public partial class obj_item_clothing_neck_cloak_wolf_coat : obj_item_clothing_neck_cloak
{
    // tg: code/modules/spells/spell_types/shapeshift/wolf.dm:26
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(
            typeof(datum_component_toggle_attached_clothing),
            Dm.named("deployable_type", typeof(obj_item_clothing_head_hooded_wolf_coat_hoodie)),
            Dm.named("equipped_slot", ITEM_SLOT_HEAD),
            Dm.named("action_name", "Toggle Hood"),
            Dm.named("on_created", Dm.@new<datum_callback>(this, nameof(on_hood_created)))));
        return dot;
    }

    // tg: code/modules/spells/spell_types/shapeshift/wolf.dm:35
    public override object Destroy(float? force = null)
    {
        hood = null;
        return base.Destroy(force);
    }

    /// Called when the hood is instantiated
    // tg: code/modules/spells/spell_types/shapeshift/wolf.dm:40
    public virtual void on_hood_created(obj_item_clothing_head_hooded hood = null)
    {
        this.hood = hood;
        RegisterSignal(hood, COMSIG_QDELETING, nameof(on_hood_deleted));
    }

    /// Called when hood is deleted
    // tg: code/modules/spells/spell_types/shapeshift/wolf.dm:46
    [SignalHandler]
    public virtual void on_hood_deleted()
    {
        hood = null;
    }
}
