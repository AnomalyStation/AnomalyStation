// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/pirate/pirate_gangs.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the nine pirate gangs that can threaten the station. Each gang names its ship from strings/pirates.json, sends a
// threat with a ransom to the communications consoles and has its lines for the station's answers and for its arrival. The light
// and the heavy gangs are two global pools; a gang leaves its pool when it is sent, so it comes once a round. The Siren Shimai
// imitate another gang's threat and reveal themselves in their answers. The var blocks are generated.

public partial class datum_controller_global_vars
{
    // global lists of all pirate gangs that can show up today. they will be taken out of the global lists as spawned so dupes cannot spawn.
    // tg: code/modules/antagonists/pirate/pirate_gangs.dm:2  GLOBAL_LIST_INIT(light_pirate_gangs, init_pirate_gangs(is_heavy = FALSE))
    public DmList light_pirate_gangs;

    // tg: code/modules/antagonists/pirate/pirate_gangs.dm:2
    public virtual void InitGloballight_pirate_gangs()
    {
        light_pirate_gangs = init_pirate_gangs(is_heavy: FALSE);
        Dm.append(ref gvars_datum_init_order, "light_pirate_gangs");
    }

    // tg: code/modules/antagonists/pirate/pirate_gangs.dm:3  GLOBAL_LIST_INIT(heavy_pirate_gangs, init_pirate_gangs(is_heavy = TRUE))
    public DmList heavy_pirate_gangs;

    // tg: code/modules/antagonists/pirate/pirate_gangs.dm:3
    public virtual void InitGlobalheavy_pirate_gangs()
    {
        heavy_pirate_gangs = init_pirate_gangs(is_heavy: TRUE);
        Dm.append(ref gvars_datum_init_order, "heavy_pirate_gangs");
    }
}

public static partial class GlobalProcs
{
    // initializes the pirate gangs glob list, adding all subtypes that can roll today.
    // tg: code/modules/antagonists/pirate/pirate_gangs.dm:6
    public static DmList init_pirate_gangs(float is_heavy)
    {
        DmList pirate_gangs = Dm.list();

        foreach (Type type in Dm.each<Type>(subtypesof(typeof(datum_pirate_gang))))
        {
            var possible_gang = Dm.@new(type) as datum_pirate_gang;
            if (!Dm.truthy(possible_gang.can_roll()))
                qdel(possible_gang);
            else if (possible_gang.is_heavy_threat == is_heavy)
                Dm.append(pirate_gangs, possible_gang);
        }
        return pirate_gangs;
    }
}

// datum for a pirate team that is spawning to attack the station.
// tg: code/modules/antagonists/pirate/pirate_gangs.dm:18
public partial class datum_pirate_gang : datum
{
    // tg: code/modules/antagonists/pirate/pirate_gangs.dm:55
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        // DEVIATION(DV1484): the global pools are made at the world's start, and a world that does not mount strings/pirates.json
        // (a test world: the game's host mounts it, TgStrings.Files) leaves the ship unnamed instead of crashing the global init
        if (!Dm.truthy(fexists(Dm.text("[]/[]", STRING_DIRECTORY, PIRATE_NAMES_FILE))))
            return;
        ship_name = pick(strings(PIRATE_NAMES_FILE, ship_name_pool));
    }

    // whether this pirate gang can roll today. this is called when the global list initializes, so
    // returning FALSE means it cannot show up at all for the entire round.
    // tg: code/modules/antagonists/pirate/pirate_gangs.dm:61
    public virtual object can_roll()
    {
        return TRUE;
    }

    // returns a new comm_message datum from this pirate gang
    // tg: code/modules/antagonists/pirate/pirate_gangs.dm:65
    public virtual async DmTask<object> generate_message(object payoff = null)
    {
        string built_threat_content = replacetext(I18n.T(threat_content), "%SHIPNAME", ship_name);
        built_threat_content = replacetext(built_threat_content, "%PAYOFF", payoff);
        return await Dm.new_async<datum_comm_message>(I18n.T(threat_title), built_threat_content, possible_answers);
    }
}

// wicked assh*le ceruleans that pretend to be a different pirate team
// tg: code/modules/antagonists/pirate/pirate_gangs.dm:206
public partial class datum_pirate_gang_siren : datum_pirate_gang
{
    // tg: code/modules/antagonists/pirate/pirate_gangs.dm:228  var/static/list/note_symbols
    private static readonly System.Collections.Immutable.ImmutableArray<string> note_symbols = ["♪", "♩", "♫"];

    private static string note() => Dm.str(pick(note_symbols[0], note_symbols[1], note_symbols[2]));

    // tg: code/modules/antagonists/pirate/pirate_gangs.dm:212
    public override async DmTask<object> generate_message(object payoff = null)
    {
        false_flag();
        object dot = await base.generate_message(payoff);
        reveal_yourself();
        return dot;
    }

    // tg: code/modules/antagonists/pirate/pirate_gangs.dm:217
    public virtual void false_flag()
    {
        // var/static/list/pirate_gangs: both pools as they stand the first time a siren gang sends its threat
        TgState.Current.datum_pirate_gang_siren__pirate_gangs ??= Dm.add(GLOB.light_pirate_gangs, GLOB.heavy_pirate_gangs) as DmList;
        DmList pirate_gangs = TgState.Current.datum_pirate_gang_siren__pirate_gangs;
        var gang_to_imitate = pick(Dm.sub(pirate_gangs, this)) as datum_pirate_gang;
        threat_title = gang_to_imitate.threat_title;
        threat_content = gang_to_imitate.threat_content;
        ship_name = pick(strings(PIRATE_NAMES_FILE, gang_to_imitate.ship_name_pool));
        possible_answers = gang_to_imitate.possible_answers;
    }

    // tg: code/modules/antagonists/pirate/pirate_gangs.dm:226
    public virtual void reveal_yourself()
    {
        ship_name = pick(strings(PIRATE_NAMES_FILE, ship_name_pool));
        response_received = I18n.T("[] Fufu~ You fell for it. We're not [] at all! [] \n[] Our next show is funded. Sayōnara! []", note(), ship_name, note(), note(), note());
        response_rejected = I18n.T("[] You must think you're so clever. [] \n[] [] seems like the perfect venue for us anyway!~ []", note(), note(), note(), station_name(), note());
        response_too_late = I18n.T("[] Surprise!~ [] \n[] ...Awh- don't worry, the autographs are free! []", note(), note(), note(), note());
        response_not_enough = I18n.T("[]Got you good!~ B-but this is hardly enough, baka! [] \n[] We'll discuss payment after the show. []", note(), note(), note(), note());
        arrival_announcement = I18n.T("[] Ready to play in the greatest performance of your life? []\n[] Ankōru suru hima wa nai! []", note(), note(), note(), note());
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/pirate/pirate_gangs.dm:218  var/static/list/pirate_gangs (a type static, rules 10.6)
    internal DmList datum_pirate_gang_siren__pirate_gangs;
}
