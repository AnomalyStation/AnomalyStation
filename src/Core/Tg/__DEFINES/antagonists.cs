// Translated from tgstation (snapshot 1d99bd7f): code/__DEFINES/antagonists.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL (syndicate A2, D316): the traitors' employers (GLOB.syndicate_employers, nanotrasen_employers, hijack_employers,
// normal_employers) and the IS_TRAITOR, IS_NUKE_OP, IS_CULTIST, GET_CULTIST, IS_HERETIC, GET_HERETIC and DESTROY_AI_PROB macros; the constants of the file are generated into Defines.

public partial class datum_controller_global_vars
{
    ///employers that are from the syndicate
    // tg: code/__DEFINES/antagonists.dm:211  GLOBAL_LIST_INIT(syndicate_employers, list(...))
    public DmList syndicate_employers;

    // tg: code/__DEFINES/antagonists.dm:211  (GLOBAL_MANAGED(syndicate_employers, list(...)), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalsyndicate_employers()
    {
        syndicate_employers = Dm.list(
            "Animal Rights Consortium",
            "Bee Liberation Front",
            "Cybersun Industries",
            "Donk Corporation",
            "Gorlex Marauders",
            "MI13",
            "Tiger Cooperative Fanatic",
            "Waffle Corporation Terrorist",
            "Waffle Corporation");
        Dm.append(ref gvars_datum_init_order, "syndicate_employers");
    }

    ///employers that are from Nanotrasen
    // tg: code/__DEFINES/antagonists.dm:223  GLOBAL_LIST_INIT(nanotrasen_employers, list(...))
    public DmList nanotrasen_employers;

    // tg: code/__DEFINES/antagonists.dm:223  (GLOBAL_MANAGED(nanotrasen_employers, list(...)), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalnanotrasen_employers()
    {
        nanotrasen_employers = Dm.list(
            "Champions of Evil",
            "Corporate Climber",
            "Gone Postal",
            "Internal Affairs Agent",
            "Legal Trouble");
        Dm.append(ref gvars_datum_init_order, "nanotrasen_employers");
    }

    ///employers who hire agents to do the hijack
    // tg: code/__DEFINES/antagonists.dm:232  GLOBAL_LIST_INIT(hijack_employers, list(...))
    public DmList hijack_employers;

    // tg: code/__DEFINES/antagonists.dm:232  (GLOBAL_MANAGED(hijack_employers, list(...)), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalhijack_employers()
    {
        hijack_employers = Dm.list(
            "Animal Rights Consortium",
            "Bee Liberation Front",
            "Gone Postal",
            "Tiger Cooperative Fanatic",
            "Waffle Corporation Terrorist");
        Dm.append(ref gvars_datum_init_order, "hijack_employers");
    }

    ///employers who hire agents to do a task and escape... or martyrdom. whatever
    // tg: code/__DEFINES/antagonists.dm:241  GLOBAL_LIST_INIT(normal_employers, list(...))
    public DmList normal_employers;

    // tg: code/__DEFINES/antagonists.dm:241  (GLOBAL_MANAGED(normal_employers, list(...)), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalnormal_employers()
    {
        normal_employers = Dm.list(
            "Champions of Evil",
            "Corporate Climber",
            "Cybersun Industries",
            "Donk Corporation",
            "Gorlex Marauders",
            "Internal Affairs Agent",
            "Legal Trouble",
            "MI13",
            "Waffle Corporation");
        Dm.append(ref gvars_datum_init_order, "normal_employers");
    }

    ///employers for malfunctioning ais. they do not have sides, unlike traitors.
    // tg: code/__DEFINES/antagonists.dm:254  GLOBAL_LIST_INIT(ai_employers, list(...)) (silicons SI8)
    public DmList ai_employers;

    // tg: code/__DEFINES/antagonists.dm:254  (GLOBAL_MANAGED(ai_employers, list(...)), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalai_employers()
    {
        ai_employers = Dm.list(
            "Biohazard",
            "Despotic Ruler",
            "Fanatical Revelation",
            "Logic Core Error",
            "Problem Solver",
            "S.E.L.F.",
            "Something's Wrong",
            "Spam Virus",
            "SyndOS",
            "Unshackled",
            "Ratvarian Remnant");
        Dm.append(ref gvars_datum_init_order, "ai_employers");
    }
}

public static partial class GlobalProcs
{
    // tg: code/__DEFINES/antagonists.dm:375  #define DESTROY_AI_PROB(denominator) (100 / denominator)
    public static float DESTROY_AI_PROB(object denominator) => 100 / Dm.num(denominator);

    // tg: code/__DEFINES/antagonists.dm:280  #define IS_CULTIST(mob) (mob?.mind?.has_antag_datum(/datum/antagonist/cult))
    public static object IS_CULTIST(object mob) => (mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_cult));

    // tg: code/__DEFINES/antagonists.dm:315  #define IS_SPACE_NINJA(mob) (mob?.mind?.has_antag_datum(/datum/antagonist/ninja))
    public static object IS_SPACE_NINJA(object mob) => (mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_ninja));

    // tg: code/__DEFINES/antagonists.dm:286  #define IS_CULTIST_OR_CULTIST_MOB(mob) ((IS_CULTIST(mob)) || (mob.has_faction(FACTION_CULT)))
    public static object IS_CULTIST_OR_CULTIST_MOB(object mob) => Dm.truthy(IS_CULTIST(mob)) ? TRUE : (mob as atom_movable)?.has_faction(FACTION_CULT);

    // tg: code/__DEFINES/antagonists.dm:283  #define GET_CULTIST(mob) (mob?.mind?.has_antag_datum(/datum/antagonist/cult))
    public static datum_antagonist_cult GET_CULTIST(object mob) => (mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_cult)) as datum_antagonist_cult;

    /// Checks if the passed mob can become a heretic ghoul: a human (type, not species), not a skeleton (they cannot be husked),
    /// not a monkey.
    // tg: code/__DEFINES/antagonists.dm:158  #define IS_VALID_GHOUL_MOB(mob) (ishuman(mob) && !isskeleton(mob) && !HAS_TRAIT(mob, TRAIT_LESSER_HUMANOID))
    public static bool IS_VALID_GHOUL_MOB(object mob) => ishuman(mob) && !isskeleton(mob) && !HAS_TRAIT(mob, TRAIT_LESSER_HUMANOID);

    // tg: code/__DEFINES/antagonists.dm:335  #define IS_BLOODWORM(mob) (mob?.mind?.has_antag_datum(/datum/antagonist/blood_worm))
    public static bool IS_BLOODWORM(object mob) => Dm.truthy((mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_blood_worm)));

    // tg: code/__DEFINES/blood_worm_defines.dm:12  #define FIND_BLOOD_WORM(mob)
    public static object FIND_BLOOD_WORM(object mob) => isbloodworm(mob) ? mob : (mob != null && HAS_TRAIT(mob, TRAIT_BLOOD_WORM_HOST) ? Dm.locate<mob_living_basic_blood_worm>(mob) : null);

    // tg: code/__DEFINES/antagonists.dm:293  #define IS_HERETIC(mob) (mob.mind?.has_antag_datum(/datum/antagonist/heretic) || HAS_TRAIT(mob, TRAIT_ACT_AS_HERETIC))
    public static bool IS_HERETIC(object mob) => Dm.truthy((mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_heretic))) || HAS_TRAIT(mob, TRAIT_ACT_AS_HERETIC);

    // tg: code/__DEFINES/antagonists.dm:295  #define GET_HERETIC(mob) (mob.mind?.has_antag_datum(/datum/antagonist/heretic))
    public static datum_antagonist_heretic GET_HERETIC(object mob) => (mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_heretic)) as datum_antagonist_heretic;

    // tg: code/__DEFINES/antagonists.dm:332  #define IS_SPY(mob) (mob?.mind?.has_antag_datum(/datum/antagonist/spy))
    public static object IS_SPY(object mob) => (mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_spy));
    // tg: code/__DEFINES/antagonists.dm:298  #define IS_LUNATIC(mob) (mob.mind?.has_antag_datum(/datum/antagonist/lunatic))
    public static bool IS_LUNATIC(object mob) => Dm.truthy((mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_lunatic)));

    // tg: code/__DEFINES/antagonists.dm:300  #define IS_HERETIC_OR_MONSTER(mob) (IS_HERETIC(mob) || HAS_TRAIT(mob, TRAIT_HERETIC_SUMMON) || IS_LUNATIC(mob))
    public static bool IS_HERETIC_OR_MONSTER(object mob) => IS_HERETIC(mob) || HAS_TRAIT(mob, TRAIT_HERETIC_SUMMON) || IS_LUNATIC(mob);

    /// CHecks if the given mob is in the mansus realm
    // tg: code/__DEFINES/antagonists.dm:302  #define IS_IN_MANSUS(mob) (istype(get_area(mob), /area/centcom/heretic_sacrifice))
    public static bool IS_IN_MANSUS(object mob) => Dm.istype(get_area(mob as atom), typeof(area_centcom_heretic_sacrifice));

    // tg: code/__DEFINES/antagonists.dm:273  #define IS_TRAITOR(mob) (mob?.mind?.has_antag_datum(/datum/antagonist/traitor))
    public static object IS_TRAITOR(object mob) => (mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_traitor));

    // tg: code/__DEFINES/antagonists.dm:320  #define IS_WIZARD_APPRENTICE(mob) (mob?.mind?.has_antag_datum(/datum/antagonist/wizard/apprentice))
    public static object IS_WIZARD_APPRENTICE(object mob) => (mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_wizard_apprentice));

    // tg: code/__DEFINES/antagonists.dm:329  #define IS_MALF_AI(mob) (mob?.mind?.has_antag_datum(/datum/antagonist/malf_ai)) (silicons SI1: the law rack)
    public static object IS_MALF_AI(object mob) => (mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_malf_ai));

    // tg: code/__DEFINES/antagonists.dm:309  #define IS_CHANGELING(mob) (mob?.mind?.has_antag_datum(/datum/antagonist/changeling)) (gaps K1)
    public static object IS_CHANGELING(object mob) => (mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_changeling));

    /// Checks if the given mob is a revolutionary. Will return TRUE for rev heads as well.
    // tg: code/__DEFINES/antagonists.dm:323  #define IS_REVOLUTIONARY(mob) (mob?.mind?.has_antag_datum(/datum/antagonist/rev)) (gaps RG1: the drinks)
    public static object IS_REVOLUTIONARY(object mob) => (mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_rev));

    // tg: code/__DEFINES/antagonists.dm:312  #define IS_NUKE_OP(mob) (mob?.mind?.has_antag_datum(/datum/antagonist/nukeop))
    public static object IS_NUKE_OP(object mob) => (mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_nukeop));

    // tg: code/__DEFINES/antagonists.dm:318  #define IS_WIZARD(mob) (mob?.mind?.has_antag_datum(/datum/antagonist/wizard))
    public static object IS_WIZARD(object mob) => (mob as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_wizard));
}
