// The port's own code (DV1757): a display case with a random prize. Not a translation; it stands on tg's display case (displaycase.cs).
using Anomaly.Core.DmShim;

[assembly: DmPortType(typeof(Anomaly.Core.Tg.obj_structure_displaycase_prize))]

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV1757): a display case that picks its showpiece from <see cref="prizes"/> when it is made, so each round shows another one. tg's
/// cases start with the one item their type or the map names, and its trophy case shows holograms that vanish when taken. The rest is tg's case: a map sets who may open it with <c>req_access</c>, and
/// without that any ID does.
/// </summary>
[DmPath("/obj/structure/displaycase/prize")]
public partial class obj_structure_displaycase_prize : obj_structure_displaycase
{
    /// <summary>The items it picks from, each as likely as the others.</summary>
    public DmList prizes;

    public obj_structure_displaycase_prize()
    {
        prizes = Dm.list(
            typeof(obj_item_storage_belt_champion),
            typeof(obj_item_bikehorn_golden),
            typeof(obj_item_instrument_violin_golden),
            typeof(obj_item_clothing_head_costume_crown_fancy),
            typeof(obj_item_clothing_head_collectable_petehat),
            typeof(obj_item_bedsheet_cosmos),
            typeof(obj_item_toy_spinningtoy),
            typeof(obj_item_toy_nuke),
            typeof(obj_item_reagent_containers_cup_glass_trophy_gold_cup),
            typeof(obj_item_stack_sheet_mineral_diamond_five),
            typeof(obj_item_stack_spacecash_c1000),
            typeof(obj_item_melee_skateboard_pro));
    }

    public override object Initialize(object mapload = null, params object[] __extra)
    {
        start_showpiece_type = Dm.pick(prizes) as Type;
        return base.Initialize(mapload, __extra);
    }
}
