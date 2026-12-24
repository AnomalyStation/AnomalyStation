using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Anomaly.Core.DmShim;
using Anomaly.Core.Locale;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Anomaly.Tools.Locale;

/// <summary>
/// The small English words the game's code puts into its sentences (docs/ai/specs/localization.md 4.5): the word files
/// kept up to the types' data (<c>words</c>), and the list of the messages that take such words (<c>pieces</c>).
/// </summary>
public static class Words
{
    // The variables and parameters that hold attack verbs, and those of a touch, a push and a hit an animal gets, by the code's names for them.
    const string Verbs = @"\w*attack_verbs?(?:_\w+)?|(?:current_)?atk_verb|hitverb|blobbernaut_message|alt_continuous|alt_simple|response_(?:help|disarm|harm)_(?:continuous|simple)";
    // Phrases of the types' data that sentences take: how a wound happens, looks and is treated, what a magazine's rounds are called, how a thrown thing bounces off a beast.
    const string Phrases = "occur_text|examine_desc|(?:simple_|homemade_)?treat_text|treat_text_short|simple_desc|casing_phrasing|throw_blocked_message|throw_message";
    // Where a thing was put on a person ("in your backpack").
    static readonly Regex Places = new(@"\bLOCATION_\w+ = (?<list>""[^""]*"")", RegexOptions.Compiled);
    const string Quoted = @"""(?:[^""\\]|\\.)*""";
    // A value of theirs: a list of literals or one literal, set directly or given to Dm.named("attack_verb_simple_on", ...).
    static Regex Values(string names) => new($@"\b(?:{names})""?\s*(?:=|,)\s*(?:string_list\(\s*)?(?:Dm\.list\((?<list>(?:[^()""]|{Quoted}|\((?:[^()""]|{Quoted})*\))*)\)|(?<list>{Quoted}))", RegexOptions.Compiled);
    // A job's title, its superiors, the job on an ID card: these names mean other things in other types.
    static readonly Regex JobFiles = new(@"[\\/](datum\.(job|id_trim)\.g\.cs|modules[\\/]jobs[\\/].*|id_trim[\\/].*)$", RegexOptions.Compiled);
    // The verbs of a say line, on a thing, its tongue or a mob's own; a radio channel's name is a constant.
    const string Says = @"verb_(?:say|ask|exclaim|whisper|sing|yell)|(?:temp_)?say_mod|speak_emote";
    static readonly Regex Channels = new(@"\bRADIO_CHANNEL_\w+ = (?<list>""[^""]*"")", RegexOptions.Compiled);
    // Whole lines that mobs without a player say, and the emotes they do: an animal's, a restaurant robot's, a trader's, a bot's.
    const string Speech = @"speak|emote_(?:see|hear)|BB_EMOTE_(?:SAY|SEE|HEAR)\]?|BB_speech_lines|(?:found_seat|cant_find_seat|wait_for_food|leave_happy|leave_mad|say)_lines"
        + "|(?:friendly_pull|wrong_item|first_warning|second_warning|self_defense|summon)_line|bane_quotes|emotion_list|fat_facts|say_phrases|rampant_speeches|cry_(?:alone|still)_messages|toysay|vend_reply|BB_(?:eat_)?emotes|speech_list|winlines";
    // An emote's texts: "message" means other things in other files. %t is what the emote is aimed at.
    const string EmoteTexts = @"message(?:_mime|_alien|_larva|_robot|_AI|_monkey|_animal_or_basic|_param)?";
    static readonly Regex EmoteFiles = new(@"[\\/](datum\.emote[^\\/]*\.g|emotes?|imaginary_friend)\.cs$", RegexOptions.Compiled);
    // Whole messages of the types' data that a player is sent as they are: a client finds them by their English.
    const string Sent = "gain_text|lose_text|text_(?:gain|lose)_indication|(?:de)?activate_message|(?:de)?active_msg|chosen_message|unlock_text|mix_message|harvest_message_(?:low|med|high)|playstyle_string|you_are_text|flavour_text";
    static readonly Regex MoodFiles = In(@"datum\.mood_event\.g");
    // a message whole in one span is known by what is in it
    static readonly Regex Span = new(@"^<span[^>]*>((?:(?!</?span).)*)</span>$", RegexOptions.Compiled);
    // A trader's lines: each kind of them is a list of its own.
    static readonly Regex TraderLines = new(@"\bDm\.kv\(""(?:\w+_PHRASE|TRADER_\w+)"", Dm\.list\((?<list>[^;]*?)\)\)", RegexOptions.Compiled);
    static readonly Regex TraderFiles = In(@"datum\.trader_data\.g|datum\.g|trader[\\/].*");
    static readonly Regex Literal = new(@"""((?:[^""\\]|\\.)*)""", RegexOptions.Compiled);

    // Values of the types' data that the server's windows show as they are, and what separates several in one text:
    // a program's name and what it does, a research node, a circuit component, a crate's group, an access, a design's categories, a wire, a
    // vending machine's shelves and what it advertises.
    static readonly (Regex Files, Regex Values, char Separator)[] Labels =
    [
        (In(@"datum\.computer_file\.g|file_system[\\/].*"), Values("filedesc|extended_desc"), '\0'),
        (In(@"datum\.techweb_node\.g"), Values("display_name|description"), '\0'),
        (In(@"obj\.item\.circuit_component\.g"), Values("display_name|category"), '\0'),
        (In(@"datum\.supply_pack\.g"), Values("group"), '\0'),
        (In(@"id_access"), new(@"\bdesc_by_access\[\w+\] = (?<list>""[^""]*"")", RegexOptions.Compiled), '\0'),
        (In(@"research_categories\.g"), new(@"\bRND_\w+ = (?<list>""/?[A-Z][^""]*"")", RegexOptions.Compiled), '/'),
        (In(@"wires\.g"), new(@"\bWIRE_\w+ = (?<list>""[^""]*"")", RegexOptions.Compiled), '\0'),
        (In(@"obj\.machinery\.vending\.g|vending[\\/].*"), Values("product_slogans|product_ads"), ';'),
        // a window's choices (code compares the answer with them, so they are not keyed in the code), a circuit component's ports
        (new(@"^(?!.*[\\/](?:admin|debug|Generated)[\\/])", RegexOptions.Compiled), new(@"\btgui_(?:alert|input_list)\((?:[^;""]|""(?:[^""\\]|\\.)*"")*?\bDm\.list\((?<list>(?:""(?:[^""\\]|\\.)*""(?:, )?)+)\)", RegexOptions.Compiled), '\0'),
        (In(@"wiremod[\\/].*"), new(@"\badd_(?:input|output|option)_port\((?<list>""[^""]*"")", RegexOptions.Compiled), '\0'),
        // what the money is called, and what the rows of the status panel begin with
        (In(@"economy\.g"), Values(@"MONEY_\w+"), '\0'),
        (In(@"statpanel|overmind|ai|robot|simple_animal|mob"), new(@"(?:ref dot, |global_data\.Add\(|Dm\.list\(|\n\s+)Dm\.text\((?<list>""[^""\[]+: \[[^""]*"")", RegexOptions.Compiled), ':'),
        // the tabs of the status panel that hold verbs
        (In(@"datum\.verb_metadata\.g"), new(@"\bcategory = (?<list>""(?!Admin|Debug|Event)[^""]*"")", RegexOptions.Compiled), '\0'),
        (In(@"obj\.machinery\.vending\.g|vending[\\/].*"), new(@"\bDm\.kv\(""name"", (?<list>""[^""]*"")\)", RegexOptions.Compiled), '\0'),
    ];

    // Texts of the types' data that a window, an examine box, a paper or a chat line shows whole: what a reagent, a bounty, an experiment, a gene or a
    // job is, what a slime extract or an implant does, the pages of a skill book, papers and consoles found in ruins, medical records, the
    // stages of a disease, a heretic's paths, the weather.
    const string Shown = "effect_desc|remarks|default_raw_text|content|medical_record_text|medical_symptom_text|transmute_text|report_message|threshold_descs|symptoms"
        + "|catalog_description|menu_description|tips|pros|cons|explanation_text|helptext|passive_descriptions|(?:pos|neg)_gameplay_desc|implant_info|implant_lore|applied_desc"
        + "|(?:no|has)_tool_description|deep_scan_description|discovery_log|possible_answers|performance_hint|important_text|harvested_desc|withdrawal_stage_messages|stage[1-5]"
        + "|emp_message|cooldown_message|desc_controls|added_info|possible_objectives|notice|mood_message|(?:weather|telegraph|end)_message|(?:en|dis)able_text|cultist_desc|effectdesc"
        + "|analyzerdesc(?:damage|effect)|skill_description|cure_text|upperinfo|venus_flavor_text|guardian_fluff|creator_desc|bonus_desc|threshold_desc|messages|extended_desc|steps|command_desc|special_faces|dream_messages|qualities|advisory_report|shuttle_transit_text";
    // Names that no type's own name gives: a crate's, a harvested plant's, a skin's, a sign's, a surgery's as a console lists it.
    const string OtherNames = "crate_name|harvested_name|preview_name|sign_change_name|rnd_name|skill_name|command_name|full_name|gps_name|atmos_chambers|variant_name";
    // Names that sentences take as a value: a stack's single piece, a plant.
    const string Things = "singular_name|plantname";
    // What is said of a value of the types' data inside a sentence.
    const string SaidOf = "scan_desc|decorated_adjective|prompt_name|ability_action|penlight_message|breath_noise|beat_noise|taste";
    static readonly Regex NotAdmin = new(@"^(?!.*(?:[\\/](?:admin|debug|unit_tests)[\\/]|datum\.(?:admin_verb|map_template|lazy_template|round_event_control|verb_metadata|outfit|unit_test)))", RegexOptions.Compiled);
    static readonly Regex Described = In(@"datum\.(?:reagent[\w.]*|bounty|experiment|plant_gene|job|keybinding|techweb_node)\.g|datum\.g");

    static readonly Regex HandNamed = In(@"(?:negative|neutral|positive)_quirks[\\/].*|research[\\/]designs[\\/].*|language[\\/]common|species_types[\\/].*");

    static readonly (string Group, Regex Files, Regex Values)[] Whole =
    [
        ("misc/descriptions", NotAdmin, Values(Shown)),
        ("misc/descriptions", Described, Values("description")),
        ("misc/names", NotAdmin, Values(OtherNames)),
        // types whose name and description hand-written code gives
        ("misc/names", HandNamed, Values("name")), ("misc/descriptions", HandNamed, Values("desc")),
        ("misc/things", NotAdmin, Values(Things)),
        ("misc/tastes", NotAdmin, Values("taste_description|tastes")),
        ("misc/tastes", In(@"datum\.reagent\.consumable\.g"), Values("data")),
        ("misc/phrases", NotAdmin, Values(SaidOf)),
        // the parts of names that code puts together: what a door being built will be, a slime extract's effect and colour, a fantasy weapon's prefix and suffix
        // what an export is counted in and what is said after it in the cargo report
        ("misc/phrases", In(@"datum\.export\.g"), Values("unit_name|message|prefix")),
        ("misc/phrases", In(@"obj\.structure\.g"), Values("base_name")),
        ("misc/phrases", In(@"obj\.effect\.decal\.g"), Values("base_name|base_suffix|dry_prefix")), // a pool or a trail of blood
        ("misc/phrases", In(@"obj\.item\.slimecross\.g"), Values("effect")),
        ("misc/phrases", In(@"slimes\.g"), new(@"\bSLIME_TYPE_\w+ = (?<list>""[^""]*"")", RegexOptions.Compiled)),
        ("misc/phrases", In(@"fantasy[\\/](?:prefixes|suffixes)"), Values(@"(?:good|bad)(?:Pre|Suf)fixes")),
        ("misc/phrases", In(@"fantasy[\\/](?:prefixes|suffixes)"), new(@"\bpick\((?<list>""[^)]*)\)", RegexOptions.Compiled)),
        // what a hallucination notices about others and about oneself, what a report of animals with a mind rests on
        ("misc/phrases", In(@"hallucination[\\/]fake_message|ghost_role[\\/]sentience"), new(@"\bpick\((?<list>""[^)]*)\)", RegexOptions.Compiled)),
        // phobias, the places a parcel is sorted to, layers of ducts and cables, colors of pipes; how large a dish put together by hand is, how many scoops an ice cream has
        ("misc/phrases", In(@"phobias|lists[\\/](?:disposals|plumbing|piping_colors_lists)"), new(@"\w = (?:\(DmList\)sort_list\()?Dm\.list\((?<list>[^;]*);", RegexOptions.Compiled)),
        ("misc/phrases", In(@"power\.g"), new(@"\bCABLE_LAYER_\d_NAME = (?<list>""[^""]*"")", RegexOptions.Compiled)),
        ("misc/phrases", In("ingredients_holder"), new(@"\breturn (?<list>""[a-z]+"");", RegexOptions.Compiled)),
        ("misc/phrases", In("maths"), new(@"make_tuple__one_to_nine => [^;]*?Dm\.list\((?<list>[^;]*);", RegexOptions.Compiled)),
        // a slot machine's name, a boxer's blows, the word on a smoke bomb, what a fang shouts, what the dead hate, what a cleaning robot is called after an officer, a changeling's reasons, a maintenance pill's name
        ("misc/phrases", NotAdmin, Values("slot_adjectives|slot_nouns|first_word_strike|second_word_strike|bruh_moment|things_to_hate")),
        ("misc/phrases", In(@"trophies_fauna|cleanbot|pill"), new(@"\b(?:comic_phrases|job_titles|names) => [^;]*?Dm\.list\((?<list>[^;]*);", RegexOptions.Compiled)),
        ("misc/phrases", In("void_adaption"), new(@"active_reasons, (?<list>""[^""]*"")", RegexOptions.Compiled)),
        ("misc/descriptions", In("pill"), new(@"\bdescs => [^;]*?Dm\.list\((?<list>[^;]*);", RegexOptions.Compiled)),
        // what a ban is from: the server, or roles that are no jobs
        ("misc/phrases", In(@"sql_ban_system\.panels"), new(@"(?:\bbanned_from = is_server_ban \? |roles_to_ban\.Add\(|""Abstract"", new List<string> \{ )(?<list>""[^""]*""(?:, ""[^""]*"")*)", RegexOptions.Compiled)),
        ("misc/phrases", In(@"role_preferences\.g"), new(@"\bROLE_\w+ = (?<list>""[^""]*"")", RegexOptions.Compiled)),
        // an energy gun's mode, a school of magic, an organ's place
        ("misc/phrases", In(@"obj\.item\.ammo_casing\.g"), Values("select_name")),
        ("misc/phrases", In(@"magic\.g|organ_movement\.g|surgery\.g|DNA\.g|dna\.g"), new(@"\b(?:SCHOOL|ORGAN_SLOT)_\w+ = (?<list>""[^""_]*"")", RegexOptions.Compiled)),
        // a food's quality, the size of a robot customer's serving, the sides of a coin, how a first-aid analyzer cheers up, why prices rise, what a drone is said to lack
        ("misc/phrases", In(@"__DEFINES[\\/]food"), new(@"\bFOOD_QUALITY_\w+, (?<list>""[^""]*"")", RegexOptions.Compiled)),
        ("misc/phrases", NotAdmin, Values("serving_sizes|sideslist|encouragements|poss_reasons|faux_gadgets|faux_problems")),
        // what one does with food and drink; about somebody else the sentence adds an "s"
        ("misc/verbs", NotAdmin, new(@"\beat_?verbs?(?:"",| =)[^;""]*?(?:pick|Dm\.list)\((?<list>(?:[^()""]|" + Quoted + @"|\((?:[^()""]|" + Quoted + @")*\))*)\)", RegexOptions.Compiled)),
        ("misc/speech", NotAdmin, Values("inherent")), // laws, which the core finds as it does a mob's line
        // a parrot's own words, before it learns any; the prefix that names a radio channel is not said
        ("misc/speech", In(@"parrot[\\/](?:_parrot|poly)"), new(@"(?:default_phrases \?\?= Dm\.list|phrases_to_return, (?:Dm\.list|pick))\((?<list>(?:[^()""]|" + Quoted + @"|\((?:[^()""]|" + Quoted + @")*\))*)\)", RegexOptions.Compiled)),
    ];

    // Lines of tg's strings folder that a player reads whole, by the file and the lists of it that are taken (none: all of them): tips, what a paper of junk mail or a fishing
    // tip says, a heretic's whispers, an employer's words, the drones' adventures. A line put together from picked words (@pick) has them as its values, and they are words.
    static readonly (string Group, string File, string Lists)[] Strings =
    [
        ("misc/strings", "tips.txt", null), ("misc/strings", "sillytips.txt", null), ("misc/strings", "chemistrytips.txt", null),
        ("misc/strings", "fishing_tips.txt", null), ("misc/strings", "junkmail.txt", null),
        ("misc/strings", "antagonist_flavor/heretic_influences.json", "drain_message|examine|hypnosis"),
        ("misc/phrases", "antagonist_flavor/heretic_influences.json", "prefix|postfix|drained"), // the two halves of an influence's name
        ("misc/strings", "antagonist_flavor/traitor_flavor.json", "allies|goal|introduction|uplink|roundend_report"),
        ("misc/strings", "antagonist_flavor/malfunction_flavor.json", "allies|goal|introduction|zeroth_law|roundend_report"),
        ("misc/strings", "antagonist_flavor/spy_objective.json", "objective_body"),
        ("misc/strings", "valentines.json", null), ("misc/strings", "flavor_reports.json", "reports|intern_reports"), ("misc/strings", "mother.json", "do_something|be_upset|get_reprimanded"),
        ("misc/strings", "exoadventures/*.json", "adventure_name|description|name|delay_message|deep_scan_description"),
        // what mobs of the game say
        ("misc/speech", "wisdoms.txt", null), ("misc/speech", "eigenstasium.json", null), ("misc/speech", "bane.json", null),
        // what a hallucination says, and the words it picks
        ("misc/speech", "hallucination.json", "suspicion|conversation|getout|didyouhearthat|doubt|aggressive|escape|advice|infection_advice"),
        ("misc/phrases", "hallucination.json", "greetings|people|accusations|contraband|threat|location|sublocation|help"), ("misc/phrases", "mother.json", "verb|relative"),
        // the words of an ion storm's laws (a pet's name stays as it is)
        ("misc/phrases", "ion_laws.json", "ion(?!pet)\\w+"),
        // a scar and its place; a spy's missions; a memory's story; the nonsense a damaged brain thinks
        ("misc/phrases", "wounds/*_scar_desc.json", null), ("misc/phrases", "wounds/scar_loc.json", null),
        ("misc/phrases", "antagonist_flavor/spy_objective.json", "department|location|happenings|affected|rivals|stealables|escape"),
        ("misc/strings", "memories.json", null),
        // how strange a place is to a paranormal sniffer, what a letter of junk mail calls its reader, what a red pill says
        ("misc/phrases", "spook_levels.txt", null), ("misc/phrases", "names/adjectives.txt", null), ("misc/strings", "redpill.json", null),
        ("misc/strings", "traumas.json", "brain_damage"), ("misc/phrases", "traumas.json", "mutations|george|mellens|random_gibberish|servers|create_verbs|create_nouns|bug"),
        // what a contractor's target is wanted for
        ("misc/phrases", "wanted_message.json", null),
        // trading cards: the name (of the summoned creature too), the text, the rules with their keywords as values, what a keyword means; the words of the lines about a card
        ("misc/names", "tcg/set_*.json", "name"), ("misc/descriptions", "tcg/set_*.json", "desc"), ("misc/strings", "tcg/set_*.json", "rules"), ("misc/strings", "tcg/keywords.json", null),
        ("misc/phrases", "tcg/set_*.json", "faction|cardtype|cardsubtype|rarity"),
        // the photocopier's forms, as its window lists them; what is printed on them is Forms
        ("misc/labels", "../config/blanks.json", "name|category"),
    ];

    /// <summary>The texts in <paramref name="list"/>, code of a list of literals or one literal, that a client can find as a whole: no text with a value put in or a <c>%NAME</c> replaced later.</summary>
    public static IEnumerable<string> TextsOf(string list)
    {
        foreach (Match m in Literal.Matches(list))
            if (Usable(SyntaxFactory.ParseToken(m.Value).ValueText) is { } text) yield return text;
    }

    // a text as its entry holds it, a template: "[" is escaped there; null when it cannot be found by its English
    static string Usable(string text)
    {
        text = Regex.Replace(Span.Replace(text.Trim(), "$1"), @"\\(?:im)?proper ?", "").Trim();
        return !text.Contains('\\') && !text.StartsWith('/') && !Regex.IsMatch(text, @"%[A-Z]{2,}|@pick|\[\]") && Regex.IsMatch(text, "[A-Za-z]{2}") ? text.Replace("[", "\\[") : null;
    }

    // where a line of the strings folder has a value: a word picked from another list of its file, a keyword of a trading card, a name in a memory's story (they have no closing sign)
    static readonly Regex Marks = new(@"@pick\((\D+?)\)|\{\$[^}]*\}|%(?:MEMORIZER|PROTAGONIST|SOMETHING|CREWMEMBER|STORY_TYPE)", RegexOptions.Compiled);

    /// <summary>
    /// The lines of a file of tg's strings folder: of a text file each, of a JSON file those of the lists (or fields) that <paramref name="lists"/> names, wherever they are.
    /// A line with a word picked for it (<c>@pick(rivals)</c>) has a value there (<c>[]</c>); with <paramref name="words"/>, for a word file, it is a line for each such word.
    /// </summary>
    public static IEnumerable<string> LinesOf(string path, string lists, bool words = false)
    {
        IEnumerable<string> lines;
        if (path.EndsWith(".json", StringComparison.Ordinal))
        {
            var root = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path)).RootElement;
            lines = Leaves(root, lists == null, new Regex($"^(?:{lists})$"));
            if (words)
                lines = lines.SelectMany(line => Marks.Match(line) is { Success: true } mark && mark.Groups[1].Success
                    ? root.GetProperty(mark.Groups[1].Value).EnumerateArray().Select(word => Marks.Replace(line, word.GetString(), 1)) : [line]);
        }
        else lines = File.ReadLines(path);
        const string value = "\u0001";
        return lines.Select(line => Usable(Marks.Replace(line, value))?.Replace(value, "[]")).Where(line => line != null);
    }

    static IEnumerable<string> Leaves(System.Text.Json.JsonElement e, bool taken, Regex lists) => e.ValueKind switch
    {
        System.Text.Json.JsonValueKind.String when taken => [e.GetString()],
        System.Text.Json.JsonValueKind.Array => e.EnumerateArray().SelectMany(item => Leaves(item, taken, lists)),
        // words by their weights
        System.Text.Json.JsonValueKind.Object when taken && e.EnumerateObject().All(field => field.Value.ValueKind == System.Text.Json.JsonValueKind.Number) => e.EnumerateObject().Select(field => field.Name),
        System.Text.Json.JsonValueKind.Object => e.EnumerateObject().SelectMany(field => Leaves(field.Value, taken || lists.IsMatch(field.Name), lists)),
        _ => [],
    };

    /// <summary>The texts printed on the photocopier's forms, each run between the tags: a client translates a form by walking over it in the same way.</summary>
    public static IEnumerable<string> Forms(string path)
    {
        var texts = new List<string>();
        foreach (var form in System.Text.Json.JsonDocument.Parse(File.ReadAllText(path)).RootElement.EnumerateArray())
            LocaleHtml.Translate(string.Concat(form.GetProperty("info").EnumerateArray().Select(line => line.GetString())), _ => null, texts.Add);
        return texts.Select(Usable).Where(text => text != null);
    }

    // the name a map gives a dock or a shuttle, which consoles list
    static readonly Regex Docks = new(@"/obj/docking_port/[\w/]*\{(?:[^}""]|" + Quoted + @")*?\bname = (?<list>" + Quoted + ")", RegexOptions.Compiled);

    static Regex In(string file) => new($@"[\\/](?:{file})\.cs$", RegexOptions.Compiled);

    static IEnumerable<string> Code(string repo) =>
        Directory.EnumerateFiles(Path.Combine(repo, "src", "Core", "Tg"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !Regex.IsMatch(f, @"[\\/](obj|bin)[\\/]")).OrderBy(f => f, StringComparer.Ordinal);

    /// <summary>Adds to the word files (<c>misc/verbs</c>, <c>misc/zones</c>, <c>misc/jobs</c>, <c>misc/says</c>, <c>misc/channels</c>, <c>misc/phrases</c>), to <c>misc/speech</c>, <c>misc/messages</c> and <c>misc/emote_messages</c> of <c>locale/en</c> the values the code has and they lack, and to <c>misc/labels</c> the values windows show that no entry has; an entry that is there stays.</summary>
    public static int Collect(string repo)
    {
        var groups = new (string Name, Regex Values, Regex Files, SortedSet<string> Found)[]
        {
            ("misc/verbs", Values(Verbs), null, new(StringComparer.Ordinal)),
            ("misc/zones", Values("plaintext_zone"), null, new(StringComparer.Ordinal)),
            ("misc/jobs", Values("title|supervisors|assignment|intern_alt_name"), JobFiles, new(StringComparer.Ordinal)),
            ("misc/says", Values(Says), null, new(StringComparer.Ordinal)),
            ("misc/channels", Channels, null, new(StringComparer.Ordinal)),
            ("misc/phrases", Values(Phrases), null, new(StringComparer.Ordinal)),
            ("misc/phrases", Places, null, new(StringComparer.Ordinal)),
            ("misc/speech", Values(Speech), null, new(StringComparer.Ordinal)),
            ("misc/speech", TraderLines, TraderFiles, new(StringComparer.Ordinal)),
            ("misc/messages", Values(Sent), null, new(StringComparer.Ordinal)),
            ("misc/messages", Values("description"), MoodFiles, new(StringComparer.Ordinal)),
            ("misc/emote_messages", Values("death_message"), null, new(StringComparer.Ordinal)), // what a mob's last gasp looks like
            ("misc/emote_messages", Values(EmoteTexts), EmoteFiles, new(StringComparer.Ordinal)),
        };
        var labels = new SortedSet<string>(StringComparer.Ordinal);
        var whole = Whole.Select(w => w.Group).Concat(Strings.Select(s => s.Group)).Distinct().ToDictionary(name => name, _ => new SortedSet<string>(StringComparer.Ordinal));
        foreach (string file in Code(repo))
        {
            string text = Regex.Replace(File.ReadAllText(file), @"(?<!:)//[^\n]*", "");
            foreach (var (name, files, values) in Whole)
                if (files.IsMatch(file))
                    foreach (Match value in values.Matches(text)) whole[name].UnionWith(TextsOf(value.Groups["list"].Value)
                        .SelectMany<string, string>(t => name == "misc/speech" ? [Regex.Replace(t, "^:e ", "")] : name == "misc/verbs" ? [t, t + "s"] : [t]));
            foreach (var (files, values, separator) in Labels)
                if (files.IsMatch(file))
                    foreach (Match value in values.Matches(text))
                        foreach (Match m in Literal.Matches(value.Groups["list"].Value))
                            foreach (string label in m.Groups[1].Value.Split(separator, StringSplitOptions.TrimEntries))
                                if (!label.Contains('\\') && !label.Contains('[') && label.Any(char.IsLetter)) labels.Add(label);
            foreach (var (_, values, files, found) in groups)
                foreach (Match value in files?.IsMatch(file) == false ? [] : values.Matches(text).AsEnumerable())
                    foreach (Match m in Literal.Matches(value.Groups["list"].Value))
                        // a word with "_" is the name of a parameter in a list of names, not a value
                        if (m.Groups[1].Value is { Length: > 0 } word && !word.Contains('[') && !word.Contains('\\') && !word.Contains('_') && word.Replace("%t", "").Any(char.IsLetter)) found.Add(Span.Replace(word, "$1").Replace("%t", "[]"));
        }
        foreach (var (name, _, _, found) in groups)
        {
            if (name == "misc/messages") RemoveShown(repo, found);
            Add(repo, name, found);
        }
        RemoveShown(repo, labels);
        Add(repo, "misc/labels", labels);
        foreach (string map in Directory.EnumerateFiles(Path.Combine(repo, "maps"), "*.as3dmap", SearchOption.AllDirectories))
            foreach (Match dock in Docks.Matches(File.ReadAllText(map))) whole["misc/names"].UnionWith(TextsOf(dock.Groups["list"].Value.Replace(@"\proper ", "")));
        string strings = Path.Combine(repo, "..", "tgstation", "strings");
        foreach (var (name, file, lists) in Strings)
            foreach (string path in Directory.EnumerateFiles(Path.Combine(strings, Path.GetDirectoryName(file)), Path.GetFileName(file)).Order(StringComparer.Ordinal))
                whole[name].UnionWith(LinesOf(path, lists, FluentMessages.IsWords(name)));
        whole["misc/strings"].UnionWith(System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(strings, "tcg", "keywords.json"))).RootElement.EnumerateObject().Select(keyword => keyword.Name));
        whole["misc/strings"].UnionWith(Forms(Path.Combine(strings, "..", "config", "blanks.json")));
        // a sentence finds a word by its English alone: "orange" stays the taste, and a name with the color orange chooses by the word itself; so does what another word file has
        whole["misc/phrases"].ExceptWith(whole["misc/tastes"]);
        foreach (string other in new[] { "misc/zones", "misc/jobs", "misc/channels", "misc/things", "misc/pronouns", "misc/tastes" })
            whole["misc/phrases"].ExceptWith(TextGroup.Parse(FtlFile.ReadText(Messages.FileOf(repo, "en", other)), null).Values.Select(text => text.Template));
        foreach (var (name, found) in whole)
        {
            // the core finds a mob's line among those of misc/speech alone, and a sentence its words among the word files
            if (name != "misc/speech" && !FluentMessages.IsWords(name)) RemoveShown(repo, found);
            Add(repo, name, found);
        }
        return 0;
    }

    // Leaves the labels that no entry has. A client finds a whole text by its English: a name of a type whatever its capitals, any other text as it is.
    static void RemoveShown(string repo, SortedSet<string> labels)
    {
        string root = Path.Combine(repo, "locale", "en");
        var texts = new HashSet<string>(StringComparer.Ordinal);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string path in Directory.EnumerateFiles(root, "*.ftl", SearchOption.AllDirectories))
        {
            string group = Path.GetRelativePath(root, path).Replace('\\', '/').Replace(".ftl", "");
            if (FluentMessages.IsWords(group) && group != "misc/jobs") continue;
            foreach (var (name, text) in TextGroup.Parse(FtlFile.ReadText(path), null))
                (group.StartsWith("types/", StringComparison.Ordinal) && !name.EndsWith("--desc", StringComparison.Ordinal) ? names : texts)
                    .Add(Regex.Replace(text.Template, @"\\(im)?proper ?", ""));
        }
        labels.RemoveWhere(label => texts.Contains(label) || names.Contains(label));
    }

    static void Add(string repo, string group, SortedSet<string> words)
    {
        string path = Messages.FileOf(repo, "en", group);
        var have = File.Exists(path) ? TextGroup.Parse(FtlFile.ReadText(path), null) : new();
        var texts = have.Values.Select(v => v.Template).ToHashSet(StringComparer.Ordinal);
        var names = have.Keys.ToHashSet(StringComparer.Ordinal);
        var added = words.Where(w => !texts.Contains(w))
            .Select(w => AssignKeys.Unique(AssignKeys.Slug(w), names, AssignKeys.ClassName(group)) + " = " + Ftl.Pattern(w, out _) + "\n").ToList();
        if (added.Count > 0) FtlFile.Append(path, string.Concat(added));
        Console.WriteLine($"en/{group}: {added.Count} words added to {have.Count}");
    }

    // The code's names for values that are such a word.
    static readonly Regex WordNames = new($@"^(?:{Verbs}|{Says}|{Phrases}|plaintext_zone|body_zone|\w*preposition|prep|message_verb_\w+)$", RegexOptions.Compiled);
    static readonly Regex WordCalls = new(@"^(?:p_[A-Za-z]+|plural_s|parse_zone\w*)$", RegexOptions.Compiled);
    // Calls whose answer is their argument, or one of what it holds.
    static readonly HashSet<string> Through = new(StringComparer.Ordinal) { "str", "capitalize", "LOWER_TEXT", "lowertext", "uppertext", "pick", "list", "ToString" };

    static string NameOf(ExpressionSyntax e) => e switch
    {
        IdentifierNameSyntax id => id.Identifier.ValueText,
        MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText,
        MemberBindingExpressionSyntax bound => bound.Name.Identifier.ValueText,
        _ => "",
    };

    // set for a listing that also takes a text with a key of its own and no values as such a piece (pieces --keyed)
    static bool _keyed;

    // true when the value is a bare piece of English: no key names it, so a client shows it as it is
    static bool IsWord(ExpressionSyntax e, HashSet<string> locals) => e switch
    {
        LiteralExpressionSyntax literal => literal.IsKind(SyntaxKind.StringLiteralExpression) && literal.Token.ValueText.Any(char.IsLetter),
        ParenthesizedExpressionSyntax inner => IsWord(inner.Expression, locals),
        CastExpressionSyntax cast => IsWord(cast.Expression, locals),
        BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AsExpression) => IsWord(binary.Left, locals),
        BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.CoalesceExpression) || binary.IsKind(SyntaxKind.AddExpression)
            => IsWord(binary.Left, locals) || IsWord(binary.Right, locals),
        ConditionalExpressionSyntax choice => IsWord(choice.WhenTrue, locals) || IsWord(choice.WhenFalse, locals),
        SwitchExpressionSyntax choice => choice.Arms.Any(arm => IsWord(arm.Expression, locals)),
        ConditionalAccessExpressionSyntax access => IsWord(access.WhenNotNull, locals),
        ElementAccessExpressionSyntax element => IsWord(element.Expression, locals),
        InvocationExpressionSyntax call => IsWordCall(call, locals),
        _ => NameOf(e) is { Length: > 0 } name && (WordNames.IsMatch(name) || (e is IdentifierNameSyntax && locals.Contains(name))),
    };

    static bool IsWordCall(InvocationExpressionSyntax call, HashSet<string> locals)
    {
        string name = NameOf(call.Expression);
        var args = call.ArgumentList.Arguments;
        if (WordCalls.IsMatch(name)) return true;
        // a short text with a key of its own, put into another sentence: translated by itself, it may not fit there
        if (_keyed && args.Count == 1 && (call.Expression.ToString() == "I18n.T" || name == "EXAMINE_HINT" || name.StartsWith("span_", StringComparison.Ordinal)))
            return call.Expression.ToString() == "I18n.T" || IsWord(args[0].Expression, locals);
        if (name == "get_var") return args.Count > 1 && args[1].Expression is LiteralExpressionSyntax field && WordNames.IsMatch(field.Token.ValueText);
        if (name == "text") return args.Skip(1).Any(a => IsWord(a.Expression, locals)); // Dm.text("[]", value)
        return Through.Contains(name) && (args.Any(a => IsWord(a.Expression, locals))
            || (name == "ToString" && call.Expression is MemberAccessExpressionSyntax member && IsWord(member.Expression, locals)));
    }

    // the variables of a method that are given such a word anywhere in it
    static HashSet<string> LocalsOf(SyntaxNode method)
    {
        var given = method.DescendantNodes().OfType<VariableDeclaratorSyntax>().Where(v => v.Initializer != null)
            .Select(v => (Name: v.Identifier.ValueText, Value: v.Initializer.Value))
            .Concat(method.DescendantNodes().OfType<AssignmentExpressionSyntax>().Where(a => a.Left is IdentifierNameSyntax)
                .Select(a => (Name: NameOf(a.Left), Value: a.Right))).ToList();
        var locals = new HashSet<string>(StringComparer.Ordinal);
        for (int before = -1; before != locals.Count;)
        {
            before = locals.Count;
            foreach (var (name, value) in given) if (IsWord(value, locals)) locals.Add(name);
        }
        return locals;
    }

    /// <summary>
    /// Lists the messages whose call passes a bare piece of English as a value: a line for each such call, the key, a
    /// tab and the place in the code. What <c>draft-export --keys</c> reads.
    /// </summary>
    public static int Pieces(string repo, string output, bool keyed = false)
    {
        _keyed = keyed;
        string root = Path.Combine(repo, "src", "Core", "Tg");
        var lines = new List<string>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (string file in Code(repo))
        {
            string group = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (group.StartsWith("Generated/", StringComparison.Ordinal)) continue;
            group = group.Substring(0, group.Length - ".cs".Length);
            string text = File.ReadAllText(file), english = Messages.FileOf(repo, "en", group);
            if (!Regex.IsMatch(text, @"I18n\.(T|Kept)\(Tx\.") || !File.Exists(english)) continue;
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (FtlFile.Block entry in FtlFile.Load(english).Entries) fields.TryAdd(entry.Name.Replace('-', '_'), entry.Name);
            SyntaxNode tree = CSharpSyntaxTree.ParseText(text).GetRoot();
            var known = new Dictionary<SyntaxNode, HashSet<string>>();
            foreach (InvocationExpressionSyntax call in tree.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                var args = call.ArgumentList.Arguments;
                if (call.Expression.ToString() is not ("I18n.T" or "I18n.Kept") || args.Count < 2
                    || args[0].Expression is not MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "Tx" } } key) continue;
                SyntaxNode method = call.Ancestors().OfType<MemberDeclarationSyntax>().First();
                if (!known.TryGetValue(method, out var locals)) known[method] = locals = LocalsOf(method);
                if (!args.Skip(1).Any(a => IsWord(a.Expression, locals))) continue;
                if (!fields.TryGetValue(key.Name.Identifier.ValueText, out string name)) { Console.Error.WriteLine($"{group}: no entry for {key}"); continue; }
                keys.Add(group + "/" + name);
                lines.Add($"{group}/{name}\tsrc/Core/Tg/{group}.cs:{call.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: {Regex.Replace(call.ToString(), @"\s+", " ")}\n");
            }
        }
        FtlFile.Write(output, string.Concat(lines));
        Console.WriteLine($"{keys.Count} messages take a bare English word, in {lines.Count} calls: {output}");
        return 0;
    }
}
