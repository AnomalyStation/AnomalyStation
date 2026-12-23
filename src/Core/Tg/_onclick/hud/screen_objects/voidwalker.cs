// Translated from tgstation (snapshot 1d99bd7f): code/_onclick/hud/screen_objects/voidwalker.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts._onclick_hud_screen_objects_voidwalker;

namespace Anomaly.Core.Tg;

// The whole file: the voidwalker's HUD buttons, the space camouflage toggle and the nebula vomit tracker that jumps a space-diving
// voidwalker from one nebula vomit on the station to the next. The var blocks and the combat toggle are generated.

// tg: code/_onclick/hud/screen_objects/voidwalker.dm:5
public partial class atom_movable_screen_space_camo : atom_movable_screen
{
    // tg: code/_onclick/hud/screen_objects/voidwalker.dm:14
    public override async DmTask<object> Click(object location = null, object control = null, object @params = null)
    {
        if (!isliving(usr))
            return null;

        invisibility_toggle = Dm.truthy(invisibility_toggle) ? FALSE : TRUE;
        update_appearance();

        if (Dm.truthy(invisibility_toggle))
            REMOVE_TRAIT(usr, TRAIT_INVISIBILITY_BLOCKED, GetType());
        else
            ADD_TRAIT(usr, TRAIT_INVISIBILITY_BLOCKED, GetType());
        return null;
    }

    // tg: code/_onclick/hud/screen_objects/voidwalker.dm:26
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        icon_state = "camo_toggle" + (Dm.truthy(invisibility_toggle) ? "" : "_off"); // initial(icon_state)
        return await base.update_icon_state(__extra);
    }
}

// tg: code/_onclick/hud/screen_objects/voidwalker.dm:30
public partial class atom_movable_screen_vomit_jump : atom_movable_screen
{
    // tg: code/_onclick/hud/screen_objects/voidwalker.dm:38
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        // nebula::random_icon_states written out (mess.dm:228): Dm.initial reads a list var as null
        icon vomit_overlay = Dm.icon(Dm.initial(typeof(obj_effect_decal_cleanable_vomit_nebula), (obj_effect_decal_cleanable_vomit_nebula p) => p.icon),
            pick(Dm.list("vomitnebula_1", "vomitnebula_2", "vomitnebula_3", "vomitnebula_4")));
        add_overlay(vomit_overlay);
        return dot;
    }

    // tg: code/_onclick/hud/screen_objects/voidwalker.dm:44
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);

        DmList vomits = get_valid_vomits();

        Dm.append(ref dot, span_notice(I18n.T(Tx.tracks_all_of_the_nebula_vomits_generate)));
        Dm.append(ref dot, span_notice(I18n.T(Tx.left_click_while_in_space_dive_to)));
        Dm.append(ref dot, span_notice(I18n.T(Tx.current_nebula_vomits, Dm.length(vomits))));
        return dot;
    }

    // tg: code/_onclick/hud/screen_objects/voidwalker.dm:54
    public virtual DmList get_valid_vomits()
    {
        DmList valid_vomits = Dm.list();

        foreach (atom_movable vomit in Dm.each<atom_movable>(GLOB.nebula_vomits))
        {
            if (!Dm.truthy(is_station_level(vomit.z)))
                continue;

            Dm.append(ref valid_vomits, vomit);
        }
        return valid_vomits;
    }

    // tg: code/_onclick/hud/screen_objects/voidwalker.dm:63
    public override async DmTask<object> Click(object location = null, object control = null, object @params = null)
    {
        DmList modifiers = params2list(@params);
        if (Dm.truthy(LAZYACCESS(modifiers, RIGHT_CLICK)) || Dm.truthy(LAZYACCESS(modifiers, SHIFT_CLICK)))
        {
            usr.examinate(this);
            return null;
        }

        if (!isliving(usr))
            return null;

        if (!istype(usr.loc, typeof(obj_effect_dummy_phased_mob_space_dive)))
        {
            usr.balloon_alert(usr, I18n.T(Tx.must_be_space_diving));
            return null;
        }

        DmList vomits = get_valid_vomits();

        if (Dm.length(vomits) == 0)
        {
            usr.balloon_alert(usr, I18n.T(Tx.no_nebula_vomits));
            return null;
        }

        var holder = (obj_effect_dummy_phased_mob_space_dive)usr.loc;

        index = (Dm.num(index) % Dm.length(vomits)) + 1;

        await holder.forceMove(get_step(vomits[(int)Dm.num(index)] as atom, Dm.num(pick(GLOB.alldirs))));
        usr.playsound_local(usr, Dm.resource("sound/effects/phasein.ogg"), 50, FALSE);
        return null;
    }
}
