// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/hitsplat.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * Component to display hitsplats
 */
// tg: code/datums/components/hitsplat.dm:4
public partial class datum_component_hitsplat : datum_component
{
    // tg: code/datums/components/hitsplat.dm:20
    [DmParams("hitsplat_type", "only_attacks")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        Type hitsplat_type = Dm.arg(__extra, 0) as Type;
        object only_attacks = Dm.arg(__extra, 1);
        await base.Initialize(__extra);
        if (!ismob(parent))
            return COMPONENT_INCOMPATIBLE;
        if (hitsplat_type != null)
            this.hitsplat_type = hitsplat_type;
        this.only_attacks = Dm.truthy(only_attacks) ? 1 : 0;
        return null;
    }

    // tg: code/datums/components/hitsplat.dm:27
    public override async DmTask RegisterWithParent()
    {
        if (Dm.truthy(only_attacks))
        {
            RegisterSignal(parent, COMSIG_MOB_APPLY_DAMAGE, nameof(on_attacked));
            RegisterSignal(parent, COMSIG_ATOM_AFTER_ATTACKEDBY, nameof(after_attackby));
        }
        else
        {
            RegisterSignals(parent, standard_damage_signals(), nameof(on_damage_adjusted));
            RegisterSignal(parent, COMSIG_CARBON_LIMB_DAMAGED, nameof(on_limb_damage));
        }
        await DmTask.CompletedTask;
    }

    // COMSIG_LIVING_ADJUST_STANDARD_DAMAGE_TYPES (signals_mob_living.dm:95), a list literal
    private static DmList standard_damage_signals() => Dm.list(COMSIG_LIVING_ADJUST_BRUTE_DAMAGE, COMSIG_LIVING_ADJUST_BURN_DAMAGE, COMSIG_LIVING_ADJUST_OXY_DAMAGE, COMSIG_LIVING_ADJUST_TOX_DAMAGE);

    // tg: code/datums/components/hitsplat.dm:35
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        if (Dm.truthy(only_attacks))
            UnregisterSignal(parent, Dm.list(COMSIG_MOB_APPLY_DAMAGE, COMSIG_ATOM_AFTER_ATTACKEDBY));
        else
            UnregisterSignal(parent, Dm.add(Dm.list(COMSIG_CARBON_LIMB_DAMAGED), standard_damage_signals()));
        await DmTask.CompletedTask;
    }

    // tg: code/datums/components/hitsplat.dm:43
    [SignalHandler]
    public virtual object after_attackby(atom target = null, obj_item weapon = null, params object[] __extra)
    {
        if (Dm.truthy(weapon.force)) //will be handled by on_attacked
            return NONE;
        spawn_hitsplat(0);
        return null;
    }

    // tg: code/datums/components/hitsplat.dm:49
    [SignalHandler]
    public virtual object on_attacked(mob source = null, object damage_amount = null, object damagetype = null, params object[] __extra)
    {
        if (Dm.eq(damagetype, STAMINA) || Dm.num(damage_amount) < 0)
            return NONE;
        spawn_hitsplat(Dm.num(damage_amount), Dm.str(damagetype));
        return null;
    }

    // tg: code/datums/components/hitsplat.dm:56
    [SignalHandler]
    public virtual object on_damage_adjusted(mob source = null, object type = null, object amount = null, params object[] __extra)
    {
        if (Dm.eq(type, STAMINA))
            return NONE;
        spawn_hitsplat(Dm.num(amount), Dm.str(type));
        return null;
    }

    // tg: code/datums/components/hitsplat.dm:63
    [SignalHandler]
    public virtual object on_limb_damage(mob_living our_mob = null, object limb = null, object brute = null, object burn = null)
    {
        if (Dm.truthy(brute))
            spawn_hitsplat(Dm.num(brute), BRUTE);
        if (Dm.truthy(burn))
            spawn_hitsplat(Dm.num(burn), BURN);
        return null;
    }

    // tg: code/datums/components/hitsplat.dm:71
    public virtual void spawn_hitsplat(float amount = 0, string type = null)
    {
        obj_effect_overlay_vis_hitsplat new_hitsplat = Dm.@new(hitsplat_type) as obj_effect_overlay_vis_hitsplat;
        new_hitsplat.set_damage_amount(amount, type);
        add_hitsplat(new_hitsplat);
    }

    // tg: code/datums/components/hitsplat.dm:76
    public virtual void add_hitsplat(obj_effect new_hitsplat = null)
    {
        RegisterSignal(new_hitsplat, COMSIG_QDELETING, nameof(on_hitsplat_delete));
        mob living_parent = parent as mob;
        Dm.append(living_parent.vis_contents, new_hitsplat);

        foreach (object hitsplat in Dm.each(hitsplat_positions))
        {
            if (hitsplat_positions[hitsplat] != null)
                continue;
            hitsplat_positions[hitsplat] = new_hitsplat;
            new_hitsplat.pixel_w = Dm.num(((DmList)hitsplat)[1]);
            new_hitsplat.pixel_z = Dm.num(((DmList)hitsplat)[2]);
            return;
        }

        DmList first_hitsplat = hitsplat_positions[1] as DmList;
        qdel(hitsplat_positions[first_hitsplat]);
        hitsplat_positions[first_hitsplat] = new_hitsplat;
        new_hitsplat.pixel_w = Dm.num(first_hitsplat[1]);
        new_hitsplat.pixel_z = Dm.num(first_hitsplat[2]);
    }

    // tg: code/datums/components/hitsplat.dm:94
    [SignalHandler]
    public virtual object on_hitsplat_delete(datum source = null)
    {
        foreach (object hitsplat in Dm.each(hitsplat_positions))
        {
            if (hitsplat_positions[hitsplat] == source)
                hitsplat_positions[hitsplat] = null;
        }
        return null;
    }
}

// tg: code/datums/components/hitsplat.dm:104
public partial class obj_effect_overlay_vis_hitsplat : obj_effect_overlay_vis
{
    // tg: code/datums/components/hitsplat.dm:120
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object result = base.Initialize(mapload, __extra);
        // QDEL_IN(src, 2 SECONDS), inline (rules 11.1 (f))
        _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), 2 * SECONDS > GC_FILTER_QUEUE ? (object)WEAKREF(this) : this), 2 * SECONDS, file: "code/datums/components/hitsplat.dm", line: 122);
        return result;
    }

    // tg: code/datums/components/hitsplat.dm:124
    public virtual void set_damage_amount(float damage_number = 0, string damage_type = null)
    {
        damage_amount = damage_number;

        if (Dm.truthy(lore_accurate))
        {
            if (damage_amount < 0)
                icon_state = Dm.text("[]_heal", base_icon_state);
            else if (damage_amount == 0)
                icon_state = Dm.text("[]_blocked", base_icon_state);
            else if (damage_type == TOX)
                icon_state = Dm.text("[]_poison", base_icon_state);
            else if (damage_type == BURN)
                icon_state = Dm.text("[]_burn", base_icon_state);
        }
        else
        {
            switch (damage_type)
            {
                case BRUTE:
                    text_color = COLOR_RED;
                    break;
                case BURN:
                    text_color = COLOR_ORANGE;
                    break;
                case TOX:
                    text_color = COLOR_GREEN;
                    break;
                case OXY:
                    text_color = COLOR_BLUE;
                    break;
                case STAMINA:
                    text_color = COLOR_YELLOW;
                    break;
            }
        }

        update_appearance(UPDATE_OVERLAYS);
    }
}

// tg: code/datums/components/hitsplat.dm:154
public partial class obj_effect_overlay_vis_hitsplat_lore_accurate : obj_effect_overlay_vis_hitsplat
{
    // tg: code/datums/components/hitsplat.dm:156
    public override async DmTask<object> update_overlays(params object[] __extra)
    {
        DmList result = await base.update_overlays(__extra) as DmList;
        float hitsplat_num = CEILING(Math.Abs(damage_amount), rounding);
        image hitsplat_text = Dm.image(loc: this, layer: layer + 0.1f);
        hitsplat_text.pixel_w = 1;
        hitsplat_text.pixel_z = 10;
        hitsplat_text.maptext = MAPTEXT(Dm.text("<span style='text-align: center; -dm-text-outline: 1px #0005'>[]</span>", hitsplat_num));
        Dm.append(ref result, hitsplat_text);
        return result;
    }
}

// tg: code/datums/components/hitsplat.dm:165
public partial class obj_effect_overlay_vis_hitsplat_debugging : obj_effect_overlay_vis_hitsplat
{
    // tg: code/datums/components/hitsplat.dm:170
    public override async DmTask<object> update_overlays(params object[] __extra)
    {
        DmList result = await base.update_overlays(__extra) as DmList;
        float hitsplat_num = CEILING(damage_amount, rounding);
        image hitsplat_text = Dm.image(loc: this, layer: layer + 0.1f);
        hitsplat_text.pixel_w = 1;
        hitsplat_text.pixel_z = 10;
        hitsplat_text.maptext = MAPTEXT(Dm.text("<span style='text-align: center; -dm-text-outline: 1px #0005'><font color='[]'>[]</font></span>", text_color, hitsplat_num));
        Dm.append(ref result, hitsplat_text);
        return result;
    }
}
