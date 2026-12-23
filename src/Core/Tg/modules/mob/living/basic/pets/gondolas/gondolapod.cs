// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/pets/gondolas/gondolapod.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_pets_gondolas_gondolapod;

namespace Anomaly.Core.Tg;

// tg: code/modules/mob/living/basic/pets/gondolas/gondolapod.dm:1
public partial class mob_living_basic_pet_gondola_gondolapod : mob_living_basic_pet_gondola
{
    ///Static list of actions the gondola is given on creation, and taken away when it successfully delivers.
    // tg: code/modules/mob/living/basic/pets/gondolas/gondolapod.dm:22
    public static DmList gondola_delivering_actions => TgState.Current.mob_living_basic_pet_gondola_gondolapod__gondola_delivering_actions;

    // tg: code/modules/mob/living/basic/pets/gondolas/gondolapod.dm:28
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object pod = Dm.arg(__extra, 0);
        linked_pod = (pod as obj_structure_closet_supplypod_centcompod) ?? Dm.@new<obj_structure_closet_supplypod_centcompod>(this);
        name = linked_pod.name;
        desc = linked_pod.desc;
        if (!Dm.truthy(linked_pod.stay_after_drop) || !Dm.truthy(linked_pod.opened))
            grant_actions_by_list(gondola_delivering_actions);
        return base.Initialize(mapload, __extra);
    }

    // tg: code/modules/mob/living/basic/pets/gondolas/gondolapod.dm:36
    public override async DmTask<object> death(object gibbed = null, params object[] __extra)
    {
        QDEL_NULL(ref linked_pod); //Will cause the open() proc for the linked supplypod to be called with the "broken" parameter set to true, meaning that it will dump its contents on death
        return await base.death(gibbed, __extra);
    }

    // tg: code/modules/mob/living/basic/pets/gondolas/gondolapod.dm:40
    public override void create_gondola()
    {
    }

    // tg: code/modules/mob/living/basic/pets/gondolas/gondolapod.dm:43
    public override async DmTask<object> update_overlays(params object[] __extra)
    {
        var overlays = (DmList)await base.update_overlays(__extra);
        if (Dm.truthy(opened))
            overlays.Add(icon_state + "_open");
        return overlays;
    }

    // tg: code/modules/mob/living/basic/pets/gondolas/gondolapod.dm:48
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        var dot = (DmList)await base.examine(user, __extra);
        if (contents.len != 0)
            dot.Add(span_notice(I18n.T(Tx.it_looks_like_it_hasnt_made_its)));
        else
            dot.Add(span_notice(I18n.T(Tx.it_looks_like_it_has_already_made)));
        return dot;
    }

    // tg: code/modules/mob/living/basic/pets/gondolas/gondolapod.dm:55
    public override void set_opened()
    {
        opened = TRUE;
        layer = TABLE_LAYER;
        update_appearance();
        _addtimer(Dm.@new<datum_callback>(this, nameof(set_closed)), 5 * SECONDS, file: "code/modules/mob/living/basic/pets/gondolas/gondolapod.dm", line: 59);
    }

    // tg: code/modules/mob/living/basic/pets/gondolas/gondolapod.dm:61
    public override void set_closed()
    {
        opened = FALSE;
        layer = LOW_MOB_LAYER;
        update_appearance();
    }
}

///Opens the gondola pod and delivers its package, one-time use as it removes all delivery-related actions.
// tg: code/modules/mob/living/basic/pets/gondolas/gondolapod.dm:68
public partial class datum_action_innate_deliver_gondola_package : datum_action_innate
{
    // tg: code/modules/mob/living/basic/pets/gondolas/gondolapod.dm:75
    public override async DmTask<object> Trigger(mob clicker = null, object trigger_flags = null, params object[] __extra)
    {
        object dot = await base.Trigger(clicker, trigger_flags, __extra);
        if (!Dm.truthy(dot))
            return dot;

        var gondola_owner = owner as mob_living_basic_pet_gondola_gondolapod;
        await gondola_owner.linked_pod.open_pod(gondola_owner, forced: TRUE);
        foreach (datum_action actions in Dm.each<datum_action>(gondola_owner.actions))
        {
            if (Dm.@in(actions.GetType(), mob_living_basic_pet_gondola_gondolapod.gondola_delivering_actions))
                await actions.Remove(gondola_owner);
        }
        return TRUE;
    }
}

///Checks the contents of the gondola and lets them know what they're holding.
// tg: code/modules/mob/living/basic/pets/gondolas/gondolapod.dm:87
public partial class datum_action_innate_check_gondola_contents : datum_action_innate
{
    // tg: code/modules/mob/living/basic/pets/gondolas/gondolapod.dm:94
    public override async DmTask<object> Trigger(mob clicker = null, object trigger_flags = null, params object[] __extra)
    {
        object dot = await base.Trigger(clicker, trigger_flags, __extra);
        if (!Dm.truthy(dot))
            return dot;

        var gondola_owner = owner as mob_living_basic_pet_gondola_gondolapod;
        int total = (int)gondola_owner.contents.len;
        if (total != 0)
            to_chat(gondola_owner, span_notice(I18n.T(Tx.you_detect_object_within_your_incredibly, total)));
        else
            to_chat(gondola_owner, span_notice(I18n.T(Tx.a_closer_look_inside_yourself_reveals_no)));
        return TRUE;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/mob/living/basic/pets/gondolas/gondolapod.dm:22  var/static/list/gondola_delivering_actions (rules 10.6)
    internal DmList mob_living_basic_pet_gondola_gondolapod__gondola_delivering_actions = Dm.list(
        typeof(datum_action_innate_deliver_gondola_package),
        typeof(datum_action_innate_check_gondola_contents));
}
