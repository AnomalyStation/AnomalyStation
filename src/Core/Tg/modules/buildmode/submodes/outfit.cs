// Translated from tgstation (snapshot 1d99bd7f): code/modules/buildmode/submodes/outfit.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_buildmode_submodes_outfit;

namespace Anomaly.Core.Tg;

// The whole file. dressuptime holds what the dress shop gave: "Naked", an outfit type, or a custom outfit object (the generated var is typed as an outfit).

// tg: code/modules/buildmode/submodes/outfit.dm:1
public partial class datum_buildmode_mode_outfit : datum_buildmode_mode
{
    public object dressuptime;

    // tg: code/modules/buildmode/submodes/outfit.dm:2
    public datum_buildmode_mode_outfit()
    {
        key = "outfit";
    }

    // tg: code/modules/buildmode/submodes/outfit.dm:5
    public override object Destroy(float? force = null)
    {
        dressuptime = null;
        return base.Destroy(force);
    }

    // tg: code/modules/buildmode/submodes/outfit.dm:9
    public override void show_help(client builder = null)
    {
        to_chat(builder, span_purple(boxed_message(
            I18n.T(Tx.right_mouse_button_on_buildmode_button_l,
                span_bold(I18n.T(Tx.select_outfit_to_equip)), span_bold(I18n.T(Tx.equip_the_selected_outfit)), span_bold(I18n.T(Tx.strip_and_delete_current_outfit))))));
    }

    // tg: code/modules/buildmode/submodes/outfit.dm:16
    public override void Reset()
    {
        base.Reset();
        dressuptime = null;
    }

    // tg: code/modules/buildmode/submodes/outfit.dm:20
    public override async DmTask change_settings(client c = null)
    {
        dressuptime = await c.robust_dress_shop();
    }

    // tg: code/modules/buildmode/submodes/outfit.dm:23
    public override async DmTask<object> handle_click(client c = null, object @params = null, object @object = null)
    {
        DmList modifiers = params2list(@params);

        if (!ishuman(@object))
            return null;
        var dollie = (mob_living_carbon_human)@object;

        if (Dm.truthy(LAZYACCESS(modifiers, LEFT_CLICK)))
        {
            if (dressuptime == null)
            {
                to_chat(c, span_warning(I18n.T(Tx.pick_an_outfit_first)));
                return null;
            }

            foreach (object item in Dm.each(dollie.get_equipped_items(INCLUDE_POCKETS)).ToList())
                qdel(item);
            if (!Dm.eq(dressuptime, "Naked"))
                await dollie.equipOutfit(dressuptime);
        }

        if (Dm.truthy(LAZYACCESS(modifiers, RIGHT_CLICK)))
        {
            foreach (object item in Dm.each(dollie.get_equipped_items(INCLUDE_POCKETS)).ToList())
                qdel(item);
        }
        return null;
    }
}
