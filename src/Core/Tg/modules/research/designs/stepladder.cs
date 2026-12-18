// The port's own code (DV1443): the autolathe design of the folding stepladder. Not a translation.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Defines;

[assembly: DmPortType(typeof(Anomaly.Core.Tg.datum_design_stepladder))]

namespace Anomaly.Core.Tg;

/// <summary>DEVIATION(DV1443): the autolathe prints a folded stepladder from four sheets of iron, in the engineering tools.</summary>
[DmPath("/datum/design/stepladder")]
public partial class datum_design_stepladder : datum_design
{
    public datum_design_stepladder()
    {
        name = "Folding Stepladder";
        build_type = AUTOLATHE;
        build_path = typeof(obj_item_stepladder);
        materials = Dm.list(Dm.kv(typeof(datum_material_iron), SHEET_MATERIAL_AMOUNT * 4));
        category = Dm.list("initial", "/Tools/Engineering Tools");
        departmental_flags = DEPARTMENT_BITFLAG_ENGINEERING;
    }
}

// DEVIATION(DV1443): the starter "Construction" node (tg's engi_nodes.dm) unlocks the stepladder with the other engineering tools.
public partial class datum_techweb_node_construction : datum_techweb_node
{
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        unlocked_designs[typeof(datum_design_stepladder)] = TRUE; // as _techweb_node.New keys its list
    }
}
