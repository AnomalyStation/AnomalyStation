// Translated from tgstation (snapshot 1d99bd7f): code/modules/capture_the_flag/medieval_sim/medisim_game.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the medieval simulation shuttle's spawner. The knight and archer outfits, the flags and the team spawners
// (medisim_classes.dm and the rest of this file) only set vars, so they stay generated. The var blocks are generated.

///Variant of the CTF spawner used for the medieval simulation shuttle.
// tg: code/modules/capture_the_flag/medieval_sim/medisim_game.dm:8
public partial class obj_machinery_ctf_spawner_medisim : obj_machinery_ctf_spawner
{
    // tg: code/modules/capture_the_flag/medieval_sim/medisim_game.dm:13
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ctf_game.setup_rules(victory_rejoin_text: "Teams have been cleared. The next game is starting automatically. Rejoin a team if you wish!", auto_restart: TRUE);
        return dot;
    }

    // tg: code/modules/capture_the_flag/medieval_sim/medisim_game.dm:17
    public override async DmTask post_machine_initialize()
    {
        await base.post_machine_initialize();
        ctf_game.start_ctf();
    }

    // tg: code/modules/capture_the_flag/medieval_sim/medisim_game.dm:21
    public override async DmTask<mob_living_carbon_human> spawn_team_member(client new_team_member = null, datum_component_ctf_player ctf_player_component = null)
    {
        mob_living_carbon_human human_knight = await base.spawn_team_member(new_team_member, ctf_player_component);
        if (human_knight == null)
            return null;
        await randomize_human_normie(human_knight);
        await human_knight.dna.add_mutation(typeof(datum_mutation_medieval), MUTATION_SOURCE_MEDIEVAL_CTF);
        object oldname = human_knight.name;
        string title = "error";
        if (Dm.eq(human_knight.gender, MALE))
            title = Dm.str(pick(Dm.list("Sir", "Lord")));
        else if (Dm.eq(human_knight.gender, FEMALE))
            title = Dm.str(pick(Dm.list("Dame", "Lady")));
        else
            title = "Noble";
        human_knight.real_name = Dm.text("[] []", title, oldname);
        human_knight.name = Dm.str(human_knight.real_name);
        return human_knight;
    }
}
