// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/blood_worm_antag.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the blood worm's antagonist datum (its info window is AntagInfoBloodWorm, fed the team's totals) and the
// infestation variant, which is generated. The `team` var is declared by hand (the generated one reads as a path).

// tg: code/_globalvars/blood_worms.dm:1  GLOBAL_DATUM(blood_worm_team, /datum/team/blood_worm)
public partial class datum_controller_global_vars
{
    public datum_team_blood_worm blood_worm_team;

    // tg: code/_globalvars/blood_worms.dm:1  (GLOBAL_UNMANAGED(blood_worm_team), __DEFINES/__globals.dm:11)
    public virtual void InitGlobalblood_worm_team()
    {
        return;
    }
}

// tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:1
public partial class datum_antagonist_blood_worm : datum_antagonist
{
    public datum_team_blood_worm team; // tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:13

    // tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:2
    public datum_antagonist_blood_worm()
    {
        name = Dm.text("\\improper Blood Worm");
        roundend_category = "blood worms";
        antagpanel_category = "Bloody Monstrosities";
        pref_flag = "Blood Worm";
        antag_hud_name = "blood_worm";
        antag_moodlet = typeof(datum_mood_event_blood_worm);
        hijack_speed = 0.5f;
        show_to_ghosts = 1;
        stinger_sound = Dm.resource("sound/effects/magic/exit_blood.ogg");
        ui_name = "AntagInfoBloodWorm";
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:15
    public override object Destroy(float? force = null)
    {
        team = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:19
    public override async DmTask greet()
    {
        await base.greet();

        to_chat(owner, span_bold(I18n.T("A species of space-faring leech, massive in size and ferocious in hunting. Your origins are unknown to most, but to some, you are among their greatest creations. A failed Syndicate bioweapons project, snuffed out by benefactors after a \"lack of results\", and yet... here you find yourself. On a Nanotrasen space station. What a fitting habitat for you, isn't it?")));
        to_chat(owner, span_bolddanger(I18n.T("KILL, CONSUME, MULTIPLY, CONQUER.")));

        await owner.announce_objectives();
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:30
    public override async DmTask forge_objectives(params object[] __extra)
    {
        await DmTask.CompletedTask;
        objectives = Dm.bitor(objectives, team.objectives) as DmList;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:33
    public override async DmTask create_team(datum_team new_team = null)
    {
        GLOB.blood_worm_team ??= await Dm.new_async<datum_team_blood_worm>();
        team = GLOB.blood_worm_team;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:37
    public override object get_team()
    {
        return team;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:40
    public override async DmTask on_gain()
    {
        await forge_objectives();
        ADD_TRAIT(owner, TRAIT_UNCONVERTABLE, REF(this)); // No blood cultist worms or whatever the fuck
        await base.on_gain();
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:45
    public override async DmTask on_removal()
    {
        REMOVE_TRAITS_IN(owner, REF(this));
        await base.on_removal();
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:49
    public override async DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        await DmTask.CompletedTask;
        mob_living target = mob_override ?? owner.current as mob_living;

        add_team_hud(target);

        if (!(target is mob_living_basic_blood_worm))
            target.add_faction(FACTION_BLOOD_WORM);

        // Apathy and fearlessness are traits inherent to the very mind of a blood worm.
        // Being immune to hunger, withdrawals, etc. are physical traits of blood worm hosts.
        target.add_traits(Dm.list(TRAIT_APATHETIC, TRAIT_FEARLESS), REF(this));
        return null;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:62
    public override async DmTask remove_innate_effects(mob_living mob_override = null)
    {
        await DmTask.CompletedTask;
        mob_living target = mob_override ?? owner.current as mob_living;

        if (!(target is mob_living_basic_blood_worm))
            target.remove_faction(FACTION_BLOOD_WORM);

        REMOVE_TRAITS_IN(target, REF(this));
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:71
    public override async DmTask admin_add(datum_mind new_owner = null, mob admin = null)
    {
        if (new_owner.current == null)
            return;

        if (!(new_owner.current is mob_living_basic_blood_worm))
        {
            mob old_mob = new_owner.current;

            var new_worm = await Dm.new_async<mob_living_basic_blood_worm_hatchling>(get_turf(new_owner.current));
            await new_owner.transfer_to(new_worm, force_key_move: TRUE);

            qdel(old_mob);
        }

        await base.admin_add(new_owner, admin);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:84
    public override async DmTask<object> get_preview_icon()
    {
        await DmTask.CompletedTask;
        icon icon = Dm.icon(Dm.resource("icons/mob/nonhuman-player/blood_worm_32x32.dmi"), "juvenile"); // uni_icon: the port's icons are BYOND's

        icon.Crop(1, 1, 32, 32);
        icon.Shift(SOUTH, 4);
        icon.Scale(ANTAGONIST_PREVIEW_ICON_SIZE, ANTAGONIST_PREVIEW_ICON_SIZE);

        return icon;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_antag.dm:94
    public override async DmTask<object> ui_static_data(mob user = null)
    {
        DmList data = await base.ui_static_data(user) as DmList;
        DmList team_data = Dm.list();
        team_data["blood_consumed_total"] = Dm.floor(team.blood_consumed_total);
        team_data["times_reproduced_total"] = Dm.floor(team.times_reproduced_total);
        data["team"] = team_data;
        return data;
    }
}
