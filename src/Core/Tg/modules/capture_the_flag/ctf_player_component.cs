// Translated from tgstation (snapshot 1d99bd7f): code/modules/capture_the_flag/ctf_player_component.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file. The var block is generated, except `team`: the generator types it Type, tg keeps the team's name (a text) in it.

///A component added to the mind of anyone who is playing in an ongoing CTF match. Any player specific CTF functionality should be implemented here. (someone should implement score tracking here)
// tg: code/modules/capture_the_flag/ctf_player_component.dm:2
public partial class datum_component_ctf_player : datum_component
{
    ///The team that this player is associated with.
    // tg: code/modules/capture_the_flag/ctf_player_component.dm:4  (hand-written: see the note above)
    public object team;

    // tg: code/modules/capture_the_flag/ctf_player_component.dm:16
    [DmParams("team", "ctf_game", "death_drop")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        await DmTask.CompletedTask;
        team = Dm.arg(__extra, 0);
        ctf_game = Dm.arg(__extra, 1) as datum_ctf_controller;
        death_drop = Dm.arg(__extra, 2) as Type;
        if (!(parent is datum_mind))
            return COMPONENT_INCOMPATIBLE;
        datum_mind true_parent = parent as datum_mind;
        player_mob = true_parent.current as mob_living;
        ckey_reference = player_mob.ckey;
        register_mob();
        return null;
    }

    // tg: code/modules/capture_the_flag/ctf_player_component.dm:26
    public override async DmTask<object> PostTransfer(datum new_parent = null)
    {
        await DmTask.CompletedTask;
        if (!(new_parent is datum_mind))
            return COMPONENT_INCOMPATIBLE;
        datum_mind true_parent = new_parent as datum_mind;
        player_mob = true_parent.current as mob_living;
        register_mob();
        return null;
    }

    /// Called when we get a new player mob, register signals and set up the mob.
    // tg: code/modules/capture_the_flag/ctf_player_component.dm:34
    public virtual void register_mob()
    {
        RegisterSignal(player_mob, COMSIG_MOB_AFTER_APPLY_DAMAGE, nameof(damage_type_check));
        RegisterSignal(player_mob, COMSIG_MOB_GHOSTIZED, nameof(ctf_dust));
        ADD_TRAIT(player_mob, TRAIT_PERMANENTLY_MORTAL, CTF_TRAIT);
    }

    ///Stamina and oxygen damage will not dust a player by themself.
    // tg: code/modules/capture_the_flag/ctf_player_component.dm:40
    [SignalHandler]
    public virtual void damage_type_check(datum source = null, object damage = null, object damage_type = null, params object[] __extra)
    {
        if (!Dm.eq(damage_type, STAMINA) && !Dm.eq(damage_type, OXY))
            ctf_dust();
    }

    ///Dusts the player and starts a respawn countdown.
    // tg: code/modules/capture_the_flag/ctf_player_component.dm:46
    [SignalHandler]
    public virtual void ctf_dust(params object[] __extra)
    {
        if (player_mob.stat != DEAD && player_mob.client != null)
            return;
        UnregisterSignal(player_mob, Dm.list(COMSIG_MOB_AFTER_APPLY_DAMAGE, COMSIG_MOB_GHOSTIZED));
        turf death_turf = get_turf(player_mob);
        Waiting.NoSleep(player_mob.dust());
        player_mob = null;
        can_respawn = FALSE;
        _addtimer(Dm.@new<datum_callback>(this, nameof(allow_respawns)), ctf_game.respawn_cooldown, TIMER_UNIQUE, file: "code/modules/capture_the_flag/ctf_player_component.dm", line: 55);
        if (death_drop != null)
            Dm.@new(death_drop, death_turf);
    }

    ///Called after a period of time pulled from ctf_game, allows the player to respawn in CTF.
    // tg: code/modules/capture_the_flag/ctf_player_component.dm:60
    [DmCallable]
    public virtual void allow_respawns()
    {
        can_respawn = TRUE;
        send_message(span_notice("You can now respawn in CTF!"));
    }

    ///Sends a message to the player.
    // tg: code/modules/capture_the_flag/ctf_player_component.dm:65
    public virtual void send_message(object message = null)
    {
        to_chat(GLOB.directory[ckey_reference], message);
    }

    ///Called when the associated CTF game ends or their associated team is deleted, dusts the player and deletes this component to ensure no data from it is carried over to future games.
    // tg: code/modules/capture_the_flag/ctf_player_component.dm:70
    public virtual void end_game()
    {
        if (player_mob != null)
        {
            foreach (obj_item_ctf_flag flag in Dm.each<obj_item_ctf_flag>(player_mob.contents))
                Waiting.NoSleep(player_mob.dropItemToGround(flag));
            Waiting.NoSleep(player_mob.dust());
        }
        qdel(this);
    }

    // tg: code/modules/capture_the_flag/ctf_player_component.dm:77
    public override object Destroy(float? force = null)
    {
        if (player_mob != null)
            UnregisterSignal(player_mob, Dm.list(COMSIG_MOB_AFTER_APPLY_DAMAGE, COMSIG_MOB_GHOSTIZED));
        return base.Destroy(force);
    }
}
