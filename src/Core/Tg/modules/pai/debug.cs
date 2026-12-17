// Translated from tgstation (snapshot 1d99bd7f): code/modules/pai/debug.dm (the Make pAI verb; make_pai is in game/objects/items/paiwire.cs)
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/pai/debug.dm:1  ADMIN_VERB(makepAI, R_FUN, "Make pAI", ...)
public partial class datum_admin_verb_makepAI : datum_admin_verb
{
    public override void __avd_register_args()
    {
        ____register_verb_arg(typeof(datum_admin_verb_makepAI), "/datum/admin_verb/makepAI/proc/__avd_do_verb", "target", VERB_ARG_TYPE_TURF, typeof(turf), VERB_ARG_SOURCE_VIEW);
    }

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        var target = structured_args["target"] as turf;

        DmList available = Dm.list();
        foreach (mob player in Dm.each<mob>(GLOB.player_list))
        {
            if (player.client != null && Dm.truthy(player.key))
                available.Add(player);
        }
        mob choice = await tgui_input_list(user, "Choose a player to play the pAI", "Spawn pAI", sort_names(available) as DmList) as mob;
        if (choice == null)
            return;

        // DEVIATION(DV340): BYOND's input() as text|null is tgui's text prompt
        object chosen_name = await tgui_input_text(choice, "Enter your pAI name:", "pAI Name", "Personal AI");
        if (chosen_name == null)
            return;

        if (!Dm.truthy(isobserver(choice)))
        {
            object confirm = await tgui_alert(user, Dm.text("[] isn't ghosting right now. Are you sure you want to yank them out of their body and place them in this pAI?", choice.key), "Spawn pAI Confirmation", Dm.list("Yes", "No"));
            if (!Dm.eq(confirm, "Yes"))
                return;
        }
        var card = Dm.@new<obj_item_pai_card>(target);
        var pai = Dm.@new<mob_living_silicon_pai>(card);

        pai.name = Dm.str(chosen_name);
        pai.real_name = pai.name;
        pai.PossessByPlayer(choice.key);
        card.set_personality(pai);
        if (SSpai.candidates[user.key] != null)
            Dm.remove(ref SSpai.candidates, user.key);
        BLACKBOX_LOG_ADMIN_VERB("Make pAI");
        await DmTask.CompletedTask;
    }
}
