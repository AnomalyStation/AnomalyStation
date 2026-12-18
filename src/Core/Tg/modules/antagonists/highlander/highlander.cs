// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/highlander/highlander.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/highlander/highlander.dm:1
public partial class datum_antagonist_highlander
{
    /// Traits we apply/remove to our target on-demand.
    // tg: code/modules/antagonists/highlander/highlander.dm:13
    public static DmList applicable_traits => TgState.Current.datum_antagonist_highlander__applicable_traits;

    // tg: code/modules/antagonists/highlander/highlander.dm:21
    public override async DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        mob_living subject = (owner.current as mob_living) ?? mob_override;
        subject.add_traits(applicable_traits, HIGHLANDER_TRAIT);
        REMOVE_TRAIT(subject, TRAIT_PACIFISM, ROUNDSTART_TRAIT);
        await DmTask.CompletedTask;
        return null;
    }

    // tg: code/modules/antagonists/highlander/highlander.dm:26
    public override async DmTask remove_innate_effects(mob_living mob_override = null)
    {
        mob_living subject = (owner.current as mob_living) ?? mob_override;
        subject.remove_traits(applicable_traits, HIGHLANDER_TRAIT);
        if (Dm.truthy(subject.has_quirk(typeof(datum_quirk_nonviolent))))
            ADD_TRAIT(subject, TRAIT_PACIFISM, ROUNDSTART_TRAIT);
        await DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/highlander/highlander.dm:32
    public override async DmTask forge_objectives(params object[] __extra)
    {
        var steal_objective = Dm.@new<datum_objective_steal>();
        steal_objective.owner = owner;
        await steal_objective.set_target(Dm.@new<datum_objective_item_steal_nukedisc>());
        objectives.Add(steal_objective);
        var elimination_objective = Dm.@new<datum_objective_elimination_highlander>();
        elimination_objective.owner = owner;
        objectives.Add(elimination_objective);
    }

    // tg: code/modules/antagonists/highlander/highlander.dm:41
    public override async DmTask on_gain()
    {
        await forge_objectives();
        await give_equipment();
        await base.on_gain();
    }

    // tg: code/modules/antagonists/highlander/highlander.dm:46
    public override async DmTask greet()
    {
        to_chat(owner, span_bolddanger(I18n.T("Your [] cries out for blood. Claim the lives of others, and your own will be restored!\nActivate it in your hand, and it will lead to the nearest target. Attack the nuclear authentication disk with it, and you will store it.", sword.name)));
        await owner.announce_objectives();
    }

    // tg: code/modules/antagonists/highlander/highlander.dm:50
    public virtual async DmTask give_equipment()
    {
        var H = owner.current as mob_living_carbon_human;
        if (H == null)
            return;

        await H.drop_everything(del_on_drop: FALSE, force: TRUE, del_if_nodrop: TRUE);

        await H.regenerate_icons();
        await H.revive(ADMIN_HEAL_ALL);
        await H.equip_to_slot_or_del(Dm.@new<obj_item_clothing_under_costume_kilt_highlander>(H), ITEM_SLOT_ICLOTHING);
        await H.equip_to_slot_or_del(Dm.@new<obj_item_radio_headset_syndicate>(H), ITEM_SLOT_EARS);
        await H.equip_to_slot_or_del(Dm.@new<obj_item_clothing_head_beret_highlander>(H), ITEM_SLOT_HEAD);
        await H.equip_to_slot_or_del(Dm.@new<obj_item_clothing_shoes_combat>(H), ITEM_SLOT_FEET);
        await H.equip_to_slot_or_del(Dm.@new<obj_item_pinpointer_nuke>(H), ITEM_SLOT_LPOCKET);
        foreach (obj_item_pinpointer_nuke P in Dm.each<obj_item_pinpointer_nuke>(H.contents))
            await P.attack_self(H);
        var W = Dm.@new<obj_item_card_id_advanced_highlander>(H);
        W.registered_name = H.real_name;
        ADD_TRAIT(W, TRAIT_NODROP, HIGHLANDER_TRAIT);
        W.update_label();
        await W.update_icon();
        await H.equip_to_slot_or_del(W, ITEM_SLOT_ID);

        sword = Dm.@new<obj_item_claymore_highlander>(H);
        if (GLOB.highlander_controller == null)
            sword.flags_1 = Dm.num(Dm.bitor(sword.flags_1, ADMIN_SPAWNED_1)); //To prevent announcing
        await sword.pickup(H); //For the stun shielding
        await H.put_in_hands(sword);

        var antiwelder = Dm.@new<obj_item_bloodcrawl>(H);
        antiwelder.name = "compulsion of honor";
        antiwelder.desc = "You are unable to hold anything in this hand until you're the last one left!";
        antiwelder.icon_state = "bloodhand_right";
        await H.put_in_hands(antiwelder);
    }
}

// tg: code/modules/antagonists/highlander/highlander.dm:88
public partial class datum_antagonist_highlander_robot
{
    // tg: code/modules/antagonists/highlander/highlander.dm:91
    public override async DmTask greet()
    {
        to_chat(owner, span_bolddanger(I18n.T("Your integrated claymore cries out for blood. Claim the lives of others, and your own will be restored!\nActivate it in your hand, and it will lead to the nearest target. Attack the nuclear authentication disk with it, and you will store it.")));
        await DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/highlander/highlander.dm:95
    public override async DmTask give_equipment()
    {
        var robotlander = owner.current as mob_living_silicon_robot;
        if (robotlander == null)
        {
            await base.give_equipment();
            return;
        }
        await robotlander.revive(ADMIN_HEAL_ALL);
        await robotlander.set_connected_ai(); //DISCONNECT FROM AI
        robotlander.laws.clear_inherent_laws();
        robotlander.laws.set_zeroth_law("THERE CAN BE ONLY ONE", force: TRUE);
        robotlander.laws.show_laws(robotlander);
        await robotlander.model.transform_to(typeof(obj_item_robot_model_syndicate_kiltborg));
        sword = Dm.locate<obj_item_claymore_highlander_robot>(robotlander.model.basic_modules);
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/highlander/highlander.dm:13  var/static/list/applicable_traits (rules 10.6)
    internal DmList datum_antagonist_highlander__applicable_traits = Dm.list(
        Defines.TRAIT_NOBREATH,
        Defines.TRAIT_NODISMEMBER,
        Defines.TRAIT_NOFIRE,
        Defines.TRAIT_NOGUNS,
        Defines.TRAIT_SHOCKIMMUNE,
        Defines.TRAIT_TOSS_GUN_HARD);
}
