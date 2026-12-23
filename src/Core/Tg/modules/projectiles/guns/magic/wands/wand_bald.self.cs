// Translated from tgstation (snapshot 1d99bd7f): code/modules/projectiles/guns/magic/wands/wand_bald.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_projectiles_guns_magic_wands_wand_bald_self;

namespace Anomaly.Core.Tg;

// tg: code/modules/projectiles/guns/magic/wands/wand_bald.dm:2
public partial class obj_item_gun_magic_wand_bald : obj_item_gun_magic_wand
{
    // tg: code/modules/projectiles/guns/magic/wands/wand_bald.dm:12
    public override async DmTask zap_self(mob_living user = null, float? suicide = null)
    {
        await base.zap_self(user, suicide);
        if (!Dm.truthy(suicide))
            visible_message(span_notice(I18n.T(Tx.gives_a_quick_shave, user, user.p_themselves())));
        var bolt = Dm.@new<obj_projectile_magic_bald>(user.drop_location());
        bolt.firer = user;
        await user.projectile_hit(bolt, BODY_ZONE_HEAD);
        qdel(bolt);
    }

    // tg: code/modules/projectiles/guns/magic/wands/wand_bald.dm:33
    public override DmTask<object> process_fire(atom target = null, mob_living user = null, float? message = null,
        object @params = null, string zone_override = null, float? bonus_spread = null)
    {
        zone_override = BODY_ZONE_HEAD; // Head only
        return base.process_fire(target, user, message, @params, zone_override, bonus_spread);
    }

    // tg: code/modules/projectiles/guns/magic/wands/wand_bald.dm:21
    public override async DmTask<object> do_suicide(mob_living user = null)
    {
        var human = (mob_living_carbon_human)user;
        var dome = human.get_bodypart(BODY_ZONE_HEAD) as obj_item_bodypart_head;
        if (dome == null || (Dm.truthy(Dm.bitand(dome.head_flags, HEAD_HAIR)) && !Dm.eq(human.hairstyle, "Bald")))
        {
            await base.do_suicide(user);
            visible_message(span_suicide(I18n.T(Tx.desperately_attempts_to_shave_in_a_cry, user, user.p_themselves())));
            return SHAME;
        }

        charges--;
        await user.apply_status_effect(typeof(datum_status_effect_bald_flare));
        await dome.dismember(wounding_type: WOUND_SLASH, silent: TRUE);
        visible_message(span_suicide(I18n.T(Tx.as_the_light_fades_it_becomes_clear, user, user.p_their())));
        return null;
    }
}

/// Mostly just handles animation
// tg: code/modules/projectiles/guns/magic/wands/wand_bald.dm:107
public partial class datum_status_effect_bald_flare : datum_status_effect
{
    // tg: code/modules/projectiles/guns/magic/wands/wand_bald.dm:104  #define BALD_RAYS_FILTER "bald_ray"
    private const string BALD_RAYS_FILTER = "bald_ray";

    // tg: code/modules/projectiles/guns/magic/wands/wand_bald.dm:112
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        owner.visible_message(span_warning(I18n.T(Tx.s_bald_head_releases_a_bright_flash, owner)));
        foreach (mob_living viewer in Dm.each<mob_living>(viewers(3, owner)))
        {
            if (viewer != owner)
                await viewer.flash_act();
        }

        float height = max(Dm.num((owner as mob_living_carbon_human)?.mob_height) - 2, 0);

        owner.add_filter(name: BALD_RAYS_FILTER, priority: 1, @params: Dm.list(
            Dm.kv("type", "rays"),
            Dm.kv("y", height),
            Dm.kv("size", 10),
            Dm.kv("color", COLOR_VERY_SOFT_YELLOW),
            Dm.kv("density", 20)));

        object ray_filter = owner.get_filter(BALD_RAYS_FILTER);
        float length = Dm.num(duration);
        Dm.animate(ray_filter, Dm.named("size", 30), Dm.named("time", length * 0.85f));
        Dm.animate(Dm.named("size", 0), Dm.named("time", length * 0.15f));
        Dm.animate(ray_filter, Dm.named("offset", 1.5f), Dm.named("time", length), Dm.named("flags", ANIMATION_PARALLEL));
        return dot;
    }

    // tg: code/modules/projectiles/guns/magic/wands/wand_bald.dm:134
    public override async DmTask<object> on_remove()
    {
        owner.remove_filter(BALD_RAYS_FILTER);
        return null;
    }
}
