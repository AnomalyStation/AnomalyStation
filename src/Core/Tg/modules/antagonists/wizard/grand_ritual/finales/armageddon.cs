// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/wizard/grand_ritual/finales/armageddon.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.Kernel;
using Anomaly.Core.DmShim;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.GlobalProcs;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_wizard_grand_ritual_finales_armageddon;

namespace Anomaly.Core.Tg;

public partial class datum_grand_finale_armageddon : datum_grand_finale
{
    // tg: code/modules/antagonists/wizard/grand_ritual/finales/armageddon.dm:31
    public override async DmTask trigger(mob_living invoker)
    {
        var words = Dm.list(I18n.T(Tx.flames_and_ruin), I18n.T(Tx.dooooooooom), I18n.T(Tx.hahahahahaha_ahahahahahahahahaa),
            I18n.T(Tx.hee_hee_hee_hoo_hoo_hoo_ha), I18n.T(Tx.ohohohohohoho), I18n.T(Tx.cower_in_fear_puny_mortals),
            I18n.T(Tx.tremble_before_my_glory), I18n.T(Tx.pick_a_god_and_pray), I18n.T(Tx.its_no_use),
            I18n.T(Tx.if_the_gods_wanted_you_to_live), I18n.T(Tx.god_stays_in_heaven_out_of_fear),
            I18n.T(Tx.ruination_is_come), I18n.T(Tx.all_of_creation_bend_to_my_will));
        priority_announce(Dm.pick(words), sound: "sound/effects/magic/voidblink.ogg", sender_override: I18n.Verbatim(invoker.real_name as string), color_override: "purple");
        var location = get_turf(invoker);
        await invoker.gib(DROP_ALL_REMAINS);
        var options = doom_options(SSmapping.is_planetary());
        await unleash_doom(Dm.pick(options), location);
    }

    public DmList doom_options(object planetary)
    {
        var options = Dm.list("singularity", "tesla");
        if (!Dm.truthy(planetary))
            options.Add("meteors");
        return options;
    }

    public DmTask unleash_doom(object option, turf location)
    {
        switch (option)
        {
            case "singularity":
                Dm.@new<obj_singularity>(location).energy = 300;
                break;
            case "tesla":
                Dm.@new<obj_energy_ball>(location).energy = 200;
                break;
            case "meteors":
                GLOB.meteor_mode ??= Dm.@new<datum_meteor_mode_controller>();
                GLOB.meteor_mode.meteordelay = 0;
                GLOB.meteor_mode.start_meteor();
                priority_announce(I18n.T(Tx.meteors_have_been_detected_on_collision), I18n.T(Tx.meteor_alert), ANNOUNCER_METEORS);
                break;
        }
        return DmTask.CompletedTask;
    }
}
