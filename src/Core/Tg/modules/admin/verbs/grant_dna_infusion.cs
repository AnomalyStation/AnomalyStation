// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/verbs/grant_dna_infusion.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: Apply DNA Infusion, reached from View Variables' dropdown on a human. The verb metadata is generated.

public partial class client
{
    /*
     * Attempts to grant the target all organs from a given DNA infuser entry.area
     * Returns the entry if all organs were successfully replaced.
     * If no infusion was picked, the infusion had no organs, or if one or more organs could not be granted, returns FALSE
    */
    // tg: code/modules/admin/verbs/grant_dna_infusion.dm:6  GAME_VERB_PROC(/client, grant_dna_infusion, "Apply DNA Infusion", "Debug"): the body
    public virtual async DmTask<object> __gvb_grant_dna_infusion(DmList structured_args = null)
    {
        // VERB_ARG_TYPED(target, VERB_ARG_TYPE_MOB, VERB_ARG_SOURCE_WORLD, /mob/living/carbon/human): registered in the metadata's register_args
        mob_living_carbon_human target = structured_args?["target"] as mob_living_carbon_human;
        if (target == null)
            return FALSE;

        DmList infusions = Dm.list();
        foreach (Type path in Dm.each<Type>(sort_list(subtypesof(typeof(datum_infuser_entry)), "/proc/" + nameof(cmp_typepaths_asc)) as DmList))
        {
            string str = Dm.text("[] ([])", Dm.initial(path, (datum_infuser_entry e) => e.name), path);
            infusions[str] = path;
        }

        object picked_name = await tgui_input_list(usr, "Select infusion", "Apply DNA Infusion", infusions);

        if (picked_name == null)
            return FALSE;

        // This is necessary because list propererties are not defined until initialization
        datum_infuser_entry picked_infusion = Dm.@new((Type)infusions[picked_name]) as datum_infuser_entry;

        if (length(picked_infusion.output_organs) == 0)
            return FALSE;

        object dot = picked_infusion;
        foreach (Type infusion_organ in Dm.each<Type>(picked_infusion.output_organs))
        {
            obj_item_organ new_organ = Dm.@new(infusion_organ) as obj_item_organ;
            await new_organ.replace_into(target);
            if (new_organ.owner != target)
            {
                to_chat(usr, span_notice(Dm.text("[] is unable to carry []!", target, new_organ)));
                qdel(new_organ);
                dot = FALSE;
                continue;
            }
            log_admin(Dm.text("[] has added organ [] to []", key_name(usr), new_organ.type, key_name(target)));
            message_admins(Dm.text("[] has added organ [] to []", key_name_admin(usr), new_organ.type, ADMIN_LOOKUPFLW(target)));
        }
        return dot;
    }

    // tg: code/modules/admin/verbs/grant_dna_infusion.dm:6  the verb proc (__DEFINES/verb.dm:105): it queues the verb through SSverbs
    public virtual object grant_dna_infusion(params object[] __extra)
    {
        Waiting.Detach(SSverbs.invoke_verb(this, "/client/proc/grant_dna_infusion", Dm.list(__extra), usr));
        return null;
    }
}

public partial class datum_verb_metadata_client_grant_dna_infusion
{
    // tg: code/modules/admin/verbs/grant_dna_infusion.dm:7
    public override void register_args()
    {
        ____register_verb_arg(typeof(client), "/client/proc/__gvb_grant_dna_infusion", "target", VERB_ARG_TYPE_MOB, typeof(mob_living_carbon_human), VERB_ARG_SOURCE_WORLD);
    }
}
