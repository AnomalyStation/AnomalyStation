// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/equipment/abduction_outfits.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The abductors' outfits: the console link (the vest locked on, the science tool handed to the console), the baton's recall spell and
// the scientist's recall implant. The var blocks are generated.

// tg: code/modules/antagonists/abductor/equipment/abduction_outfits.dm:1
public partial class datum_outfit_abductor : datum_outfit
{
    // tg: code/modules/antagonists/abductor/equipment/abduction_outfits.dm:8
    public virtual void link_to_console(mob_living_carbon_human H = null, object team_number = null)
    {
        var A = H.mind.has_antag_datum(typeof(datum_antagonist_abductor)) as datum_antagonist_abductor;
        if (!Dm.truthy(team_number) && A != null)
            team_number = A.team.team_number;
        if (!Dm.truthy(team_number))
            team_number = 1;

        var console = get_abductor_console(team_number);
        if (console != null)
        {
            var V = Dm.locate<obj_item_clothing_suit_armor_abductor_vest>(H);
            if (V != null)
            {
                console.AddVest(V);
                ADD_TRAIT(V, TRAIT_NODROP, ABDUCTOR_VEST_TRAIT);
            }

            var B = Dm.locate<obj_item_storage_backpack>(H);
            if (B != null)
            {
                foreach (obj_item_abductor_gizmo G in Dm.each<obj_item_abductor_gizmo>(B.contents))
                    console.AddGizmo(G);
            }
        }
    }

    // tg: code/modules/antagonists/abductor/equipment/abduction_outfits.dm:28
    public override async DmTask post_equip(mob_living_carbon_human user = null, float? visuals_only = null)
    {
        await base.post_equip(user, visuals_only);
        if (Dm.truthy(visuals_only))
            return;

        if (user.mind != null)
            link_to_console(user);

        var batong = Dm.locate<obj_item_melee_baton_abductor>(user);
        if (batong != null)
        {
            var ayy_summon = await Dm.new_async<datum_action_cooldown_spell_summonitem_abductor>(user.mind ?? (object)user);
            ayy_summon.mark_item(batong);
            await ayy_summon.Grant(user);
        }
    }
}

// tg: code/modules/antagonists/abductor/equipment/abduction_outfits.dm:67
public partial class datum_outfit_abductor_scientist : datum_outfit_abductor
{
    // tg: code/modules/antagonists/abductor/equipment/abduction_outfits.dm:68
    public override async DmTask post_equip(mob_living_carbon_human user = null, float? visuals_only = null)
    {
        await base.post_equip(user, visuals_only);
        if (!Dm.truthy(visuals_only) && user.mind != null)
        {
            var beamplant = Dm.@new<obj_item_implant_abductor>(user);
            await beamplant.implant(user);
        }
    }
}
