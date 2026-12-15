// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/crafting/guncrafting.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

//Gun crafting parts til they can be moved elsewhere

// PARTS //
// tg: code/datums/components/crafting/guncrafting.dm:4
public partial class obj_item_weaponcrafting : obj_item
{
    // tg: code/datums/components/crafting/guncrafting.dm:7
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(create_slapcraft_component());
        return dot;
    }

    // tg: code/datums/components/crafting/guncrafting.dm:11
    public virtual async DmTask create_slapcraft_component()
    {
        return;
    }
}

// tg: code/datums/components/crafting/guncrafting.dm:14
public partial class obj_item_weaponcrafting_receiver : obj_item_weaponcrafting
{
    // tg: code/datums/components/crafting/guncrafting.dm:21
    public override async DmTask create_slapcraft_component()
    {
        // tg: code/datums/components/crafting/guncrafting.dm:22  var/static/list/slapcraft_recipe_list
        DmList slapcraft_recipe_list = TgState.Current.obj_item_weaponcrafting_receiver__create_slapcraft_component__slapcraft_recipe_list ??= Dm.list(typeof(datum_crafting_recipe_pipegun));

        await AddElement(
            typeof(datum_element_slapcrafting),
            Dm.named("slapcraft_recipes", slapcraft_recipe_list));
    }
}

// tg: code/datums/components/crafting/guncrafting.dm:29
public partial class obj_item_weaponcrafting_stock : obj_item_weaponcrafting
{
    // tg: code/datums/components/crafting/guncrafting.dm:37
    public override async DmTask create_slapcraft_component()
    {
        // tg: code/datums/components/crafting/guncrafting.dm:38  var/static/list/slapcraft_recipe_list
        DmList slapcraft_recipe_list = TgState.Current.obj_item_weaponcrafting_stock__create_slapcraft_component__slapcraft_recipe_list ??= Dm.list(typeof(datum_crafting_recipe_smoothbore_disabler), typeof(datum_crafting_recipe_laser_musket));

        await AddElement(
            typeof(datum_element_slapcrafting),
            Dm.named("slapcraft_recipes", slapcraft_recipe_list));
    }
}

// tg: code/datums/components/crafting/guncrafting.dm:45
public partial class obj_item_weaponcrafting_giant_wrench : obj_item_weaponcrafting
{
    // tg: code/datums/components/crafting/guncrafting.dm:51
    public override async DmTask create_slapcraft_component() // slappycraft
    {
        // tg: code/datums/components/crafting/guncrafting.dm:52  var/static/list/slapcraft_recipe_list
        DmList slapcraft_recipe_list = TgState.Current.obj_item_weaponcrafting_giant_wrench__create_slapcraft_component__slapcraft_recipe_list ??= Dm.list(typeof(datum_crafting_recipe_giant_wrench));

        await AddElement(
            typeof(datum_element_slapcrafting),
            Dm.named("slapcraft_recipes", slapcraft_recipe_list));
    }
}

// The gun kits (guncrafting.dm:64-139) declare only vars: they get no slapcraft component, the kit is slapped onto the gun.

public sealed partial class TgState
{
    internal DmList obj_item_weaponcrafting_receiver__create_slapcraft_component__slapcraft_recipe_list;
    internal DmList obj_item_weaponcrafting_stock__create_slapcraft_component__slapcraft_recipe_list;
    internal DmList obj_item_weaponcrafting_giant_wrench__create_slapcraft_component__slapcraft_recipe_list;
}
