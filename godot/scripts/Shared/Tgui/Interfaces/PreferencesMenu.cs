using System;
using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_PreferencesMenu;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/PreferencesMenu (M10 slice F, D267: the lobby's
// character setup). Engine-free (compiled into the tests too). Translated: the window and its title (index.tsx), the character window's
// character slots and page buttons with the Character page (CharacterPreferences/index.tsx), and of the main page (MainPage.tsx) the
// gender button (GenderButton, its four genders and icons from preferences/gender.ts), the delete character button with its popup
// (DeleteCharacterPopup.tsx), the name input (names.tsx NameInput, with the real name's randomize from MultiNameInput) and the age
// (the non-contextual list's FeatureNumberInput, features/character_preferences/age.tsx); the Occupations page (JobsPage.tsx: the
// departments' job rows with their priority buttons and assigned characters, Show Characters' characters dragged onto the jobs,
// and the jobless role dropdown).
// M10x slice D4 (lobby.md 8): the main features (MainFeature's 48 px buttons, ChoicedSelection's searchable grid of the constant data's
// pictures, DV44: it opens beside the column on a click, where tg floats it), FeatureColorInput, and the two PreferenceLists with
// the inputs of the ported features (preferences/features: colour, dropdown, number, checkbox, RandomizationButton). M10x: the
// randomization buttons (RandomizationButton.tsx, getRandomization, useRandomToggleState, random_body's Randomize and Cancel,
// random_species) and the character preview (CharacterPreview's ByondUi map drawn as a 2D picture, with CharacterControls' Rotate
// and the Loadout page's two arrows under it, D284, DV210).
// Syndicate A3 (D316, revising D281's "not now" for this page): the Antagonists page (CharacterPreferences/AntagsPage.tsx with the
// antagonists of antagonists/antagonists/*.ts: Roundstart, Midround and Latejoin, each with Enable All and Disable All and the
// antagonists' round pictures; the choices are predicted on the client, as tg's, and sent as set_antags).
// Gaps SP1 (D338): the species page (CharacterPreferences/SpeciesPage.tsx: the species' 64 px pictures, DV44, their description,
// diet, perks, the preview and the lore) and CharacterControls' species button, which hides the gender for a species without sexes;
// the lizard's and the felinid's feature names (species_features.tsx).
// The Quirks half of the Quirks and Personality page (CharacterPreferences/QuirksPage.tsx: the positive quirks' count, the balance, the
// available and current quirk lists with their search, and the customization popups of the quirks' own preferences); its Personality
// half (CharacterPreferences/PersonalityPage.tsx: the selected personalities, their maximum, the search and the cards).
// The Loadout page (CharacterPreferences/loadout: the category tabs and the search, the item pictures from the constant data (DV44),
// the selected items, the preview with Job Clothes and its arrows, and the modify panel of an item's styles and buttons) and the
// Character page's height, PDA theme and PDA ringtone (character_preferences/height.tsx, pda.tsx).
// Not translated (not-translated.md 79): the game preferences window.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static partial class PreferencesMenu
{
    // preferences/gender.ts
    private static readonly (string Gender, string Icon, string Text)[] Genders =
    {
        ("male", "mars", Tx.he_him.Text),
        ("female", "venus", Tx.she_her.Text),
        ("plural", "transgender", Tx.they_them.Text),
        ("neuter", "neuter", Tx.it_its.Text),
    };

    // PreferencesMenu/index.tsx PrefsWindowInner: the window by data.window (PrefsWindow.Character 0, Game 1, Keybindings 2)
    public static UiNode Render(TguiContext c)
    {
        int window = (int)c.Data.Num("window");
        string title = window switch { 1 => Tx.game_preferences.Text, 2 => Tx.keybindings.Text, _ => Tx.character_preferences.Text };
        UiNode content = window == 0 ? CharacterWindow(c) : GameWindow(c, window == 2);
        return c.Window(920, 770, title, content);
    }

    // GamePreferences/index.tsx GamePreferenceWindow: the Settings and Keybindings page buttons over the page (startingPage: Keybindings for window 2)
    private static UiNode GameWindow(TguiContext c, bool startOnKeybindings)
    {
        string current = c.UseState("gamePage", startOnKeybindings ? Tx.keybindings.Text : Tx.settings.Text);
        UiNode Page(string text) => new UiNode(UiKind.StackItem) { Key = "page:" + text, Grow = 1 }.With(new UiNode(UiKind.Button)
        {
            Text = text, Fluid = true, TextAlign = "center", Selected = current == text, OnClick = () => c.SetState("gamePage", text),
        });
        return new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "pages" }.With(new UiNode(UiKind.Stack) { Fill = true }.With(Page(Tx.settings.Text), Page(Tx.keybindings.Text))),
            new UiNode(UiKind.Divider) { Key = "divider" },
            new UiNode(UiKind.StackItem) { Key = "content", Grow = 1 }.With(current == Tx.keybindings.Text
                // DEVIATION(DV1581): tg's page lists the keybinding datums for BYOND's key capture; the port's keys are rebound on the Controls page of the
                // client's options (D430), which sends them to the server (KeyLayout)
                ? new UiNode(UiKind.NoticeBox) { Key = "keys", Text = Tx.the_keys_are_rebound_on_the_controls.Text }
                : GamePreferencesPage(c)));
    }

    // GamePreferences/GamePreferencesPage.tsx + TabbedMenu.tsx: every game preference of data.character_preferences.game_preferences in a section of its category
    // (the categories sorted by name, the rows by name), under a search box that filters by name from two letters on. DEVIATION(DV1582): the category
    // buttons that scroll to a section are left out; the sections are one scrolling list.
    private static UiNode GamePreferencesPage(TguiContext c)
    {
        string search = c.UseState("gameSearch", "");
        var rows = new SortedDictionary<string, List<(string Name, UiNode Row)>>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, UiValue> preference in c.Data.Get("character_preferences")?.Get("game_preferences")?.Fields ?? [])
        {
            bool known = GameFeatures.TryGetValue(preference.Key, out var feature);
            string name = known ? feature.Name : preference.Key;
            var label = new UiNode(UiKind.Box) { Key = "label", Text = name, Tooltip = known ? feature.Description : null };
            UiNode input = known
                ? GameValueInput(c, preference.Key, preference.Value, c.Data.Get("constant_data")?.Get(preference.Key), feature.Kind)
                : new UiNode(UiKind.Box) { Key = "unknown", Bold = true, Color = "red", Text = Tx.is_not_filled_out_properly.Text };
            var row = new UiNode(UiKind.Stack) { Key = "row:" + preference.Key, Align = "center" }.With(
                new UiNode(UiKind.StackItem) { Key = "name", Grow = 1 }.With(label), new UiNode(UiKind.StackItem) { Key = "input", Grow = 1 }.With(input));
            string category = known ? feature.Category : Tx.error.Text;
            if (!rows.TryGetValue(category, out var list))
                rows[category] = list = new();
            list.Add((name, row));
        }
        var sections = new UiNode(UiKind.Stack) { Vertical = true };
        foreach ((string category, var list) in rows)
        {
            var shown = list.Where(r => search.Length < 2 || r.Name.Contains(search, StringComparison.OrdinalIgnoreCase)).OrderBy(r => r.Name, StringComparer.Ordinal).ToList();
            if (shown.Count > 0)
                sections.With(new UiNode(UiKind.StackItem) { Key = "section:" + category }.With(new UiNode(UiKind.Section) { Title = category }.With(shown.Select(r => r.Row).ToArray())));
        }
        return new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "search" }.With(new UiNode(UiKind.Input)
            {
                Key = "gameSearch", Fluid = true, TextValue = search, OnCommit = v => c.SetState("gameSearch", v),
            }),
            new UiNode(UiKind.StackItem) { Key = "list", Grow = 1 }.With(new UiNode(UiKind.Section) { Fill = true, Scrollable = true }.With(sections)));
    }

    // preferences/features/base.tsx FeatureValueInput for the game preferences: a toggle (the inverse ones show the opposite), a colour, a number with the
    // constant data's bounds, or a dropdown of its choices; what has none of them is shown as its value
    private static UiNode GameValueInput(TguiContext c, string key, UiValue value, UiValue serverData, string kind)
    {
        void Set(object v) => c.Act("set_preference", ("preference", key), ("value", v));
        switch (kind)
        {
            case "check":
                return new UiNode(UiKind.Button) { Key = key, Checkbox = value.Truthy, OnClick = () => Set(value.Truthy ? 0 : 1) };
            case "checkinv":
                return new UiNode(UiKind.Button) { Key = key, Checkbox = !value.Truthy, OnClick = () => Set(value.Truthy ? 0 : 1) };
            case "color":
                return ColorInput(c, key, value?.Text);
        }
        if (serverData?.Get("choices") is { } choices)
        {
            UiValue names = serverData.Get("display_names");
            string Display(string choice) => names?.Get(choice)?.Text is string n && n.Length > 0 ? n : Capitalize(choice);
            List<string> values = choices.Items.Select(i => i.Text).Where(t => t != null).ToList();
            return new UiNode(UiKind.Dropdown)
            {
                Key = key, Options = values.Select(Display).ToList(), TextValue = value?.Text == null ? "" : Display(value.Text), Width = "100%",
                OnSelected = text => Set(values.FirstOrDefault(v => Display(v) == text) ?? text),
            };
        }
        if (serverData?.Get("minimum") != null || serverData?.Get("maximum") != null)
            return new UiNode(UiKind.NumberInput)
            {
                Key = key, CommitOnly = true, Value = value?.Number ?? 0,
                MinValue = serverData.Num("minimum", 0), MaxValue = serverData.Num("maximum", 100), Step = serverData.Num("step", 1), OnChange = v => Set(v),
            };
        return new UiNode(UiKind.Box) { Key = key, Text = value?.Text ?? TguiFormat.JsNumber(value?.Number ?? 0) };
    }

    // CharacterPreferences/index.tsx CharacterPreferenceWindow: the page in useState (Page.Main first) and the PageButtons that set it
    private static UiNode CharacterWindow(TguiContext c)
    {
        string current = c.UseState("page", Tx.character.Text);
        // PageButton's otherActivePages: the Character button stays selected on the species page
        UiNode Page(string text, bool ported) => new UiNode(UiKind.StackItem) { Key = "page:" + text, Grow = 1 }.With(new UiNode(UiKind.Button)
        {
            Text = text, Fluid = true, TextAlign = "center", Selected = current == text || text == Tx.character.Text && current == Tx.species.Text, Disabled = !ported,
            Tooltip = ported ? null : Tx.not_ported_yet.Text,
            OnClick = () => c.SetState("page", text),
        });
        var window = new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "profiles" }.With(CharacterProfiles(c)),
            new UiNode(UiKind.Divider) { Key = "profilesDivider" },
            new UiNode(UiKind.StackItem) { Key = "pages" }.With(new UiNode(UiKind.Stack) { Fill = true }.With(
                Page(Tx.character.Text, true), Page(Tx.loadout.Text, true), Page(Tx.occupations.Text, true), Page(Tx.antagonists.Text, true), Page(Tx.quirks_and_personality.Text, true))),
            new UiNode(UiKind.Divider) { Key = "divider" },
            new UiNode(UiKind.StackItem) { Key = "content", Grow = 1 }.With(current switch
            {
                "Occupations" => JobsPage(c),
                "Antagonists" => AntagsPage(c),
                "Species" => SpeciesPage(c),
                "Loadout" => LoadoutPage(c),
                "Quirks and Personality" => QuirkPersonalityPage(c),
                _ => MainPage(c),
            }));
        if (c.Data.Get("read_only")?.Truthy == true)
        {
            ReadOnly(window);
            window.Children.Insert(0, new UiNode(UiKind.StackItem) { Key = "readOnly" }.With(new UiNode(UiKind.NoticeBox) { Text = Tx.the_character_can_be_changed_only_in.Text }));
        }
        return window;
    }

    // DEVIATION(DV215): in the round the character is only looked at (D286): every input is disabled but the page buttons and the
    // preview's turns (Rotate and the arrows), Job Clothes (the clothes worn now) and the Loadout page's search; the server refuses the
    // edits too. Syndicate A3: the Antagonists page stays open, as tg's (its choices are not the character's).
    private static void ReadOnly(UiNode window)
    {
        HashSet<UiNode> pages = window.Walk().Where(n => n.Key?.StartsWith("page:", StringComparison.Ordinal) == true || n.Key == "antags").SelectMany(n => n.Walk()).ToHashSet();
        foreach (UiNode n in window.Walk())
            if (n.Kind is UiKind.Button or UiKind.ImageButton or UiKind.Dropdown or UiKind.Input or UiKind.NumberInput && !pages.Contains(n) && n.Key != "loadoutSearch"
                && n.Icon is not ("chevron-left" or "chevron-right") && n.Tooltip != Tx.rotate.Text && n.Text != Tx.job_clothes.Text)
                n.Disabled = true;
    }

    // CharacterProfiles: a button per save slot, the active one selected ("New Character" for an empty slot). tg's "Buy BYOND premium
    // for more slots!" line is not drawn: the port has no BYOND membership.
    private static UiNode CharacterProfiles(TguiContext c)
    {
        int active = (int)c.Data.Num("active_slot", 1) - 1;
        var profiles = c.Data.Get("character_profiles")?.Items ?? Array.Empty<UiValue>();
        return new UiNode(UiKind.Stack) { Justify = "center" }.With(profiles.Select((profile, slot) =>
            new UiNode(UiKind.StackItem) { Key = "slot:" + slot }.With(new UiNode(UiKind.Button)
            {
                Text = profile.Kind == UiValueKind.Null ? Tx.new_character.Text : profile.Text, Selected = slot == active, Fluid = true,
                OnClick = () => c.Act("change_slot", ("slot", slot + 1)),
            })));
    }

    // types.ts character_profiles: the names of the filled slots
    private static string[] ProfileNames(TguiContext c)
        => (c.Data.Get("character_profiles")?.Items ?? Array.Empty<UiValue>()).Select(p => p.Kind == UiValueKind.Null ? null : p.Text).ToArray();

    // ---- AntagsPage.tsx (syndicate A3) ----

    // antagonists/base.ts Category and Antagonist: the key is the antag flag made lowercase without non-alphanumerics (serialize_antag_name)
    internal enum Category { Roundstart, Midround, Latejoin }

    internal sealed record Antagonist(string Key, string Name, Category Category, int? Priority, params string[] Description);

    // antagonists/antagonists/*.ts (each description's whitespace collapsed as the page shows it)
    internal static readonly Antagonist[] Antagonists =
    {
        new("abductor", Tx.abductor.Text, Category.Midround, null, Tx.abductors_are_technologically_advanced_a.Text, Tx.you_and_a_partner_will_become_the.Text),
        new("blob", Tx.blob.Text, Category.Midround, null, Tx.the_blob_infests_the_station_and_destroy.Text),
        new("blobinfection", Tx.blob_infection.Text, Category.Midround, null, Tx.at_any_point_in_the_middle_of.Text, Tx.the_blob_infests_the_station_and_destroy.Text),
        new("bloodbrother", Tx.blood_brother.Text, Category.Roundstart, null, Tx.team_up_with_other_crew_members_as.Text),
        new("bloodworm", Tx.blood_worm.Text, Category.Roundstart, null, Tx.become_a_giant_parasitic_blood_worm_star.Text),
        new("bloodworminfestation", Tx.blood_worm_infestation.Text, Category.Midround, null, Tx.become_a_giant_parasitic_blood_worm_star_2.Text),
        new("changeling", Tx.changeling.Text, Category.Roundstart, null, Tx.a_highly_intelligent_alien_predator_that.Text, Tx.transform_yourself_or_others_into_differ.Text),
        new("changelingmidround", Tx.space_changeling.Text, Category.Midround, null, Tx.a_midround_changeling_does_not_receive_a.Text, Tx.transform_yourself_or_others_into_differ.Text),
        new("clownoperative", Tx.clown_operative.Text, Category.Roundstart, null, Tx.honk_you_have_been_chosen_for_better.Text, Tx.retrieve_the_nuclear_authentication_disk.Text),
        new("clownoperativemidround", Tx.clown_ass_ailant.Text, Category.Midround, null, Tx.a_form_of_clown_operative_that_is.Text, Tx.retrieve_the_nuclear_authentication_disk.Text),
        new("cultist", Tx.cultist.Text, Category.Roundstart, null, Tx.the_geometer_of_blood_nar_sie_has.Text, Tx.armed_with_blood_magic_convert_crew_memb.Text),
        new("fugitive", Tx.fugitive.Text, Category.Midround, null, Tx.wherever_you_come_from_youre_being_hunte.Text),
        new("glitch", Tx.glitch.Text, Category.Midround, null, Tx.the_virtual_domain_is_a_dangerous_place.Text, Tx.you_are_a_short_term_antagonist_a.Text),
        new("headrevolutionary", Tx.head_revolutionary.Text, Category.Roundstart, null, Tx.viva_la_revolution.Text, Tx.armed_with_a_flash_convert_as_many.Text),
        new("heretic", Tx.heretic.Text, Category.Roundstart, null, Tx.forgotten_devoured_gutted_humanity_has_f.Text, Tx.find_hidden_influences_and_sacrifice_cre.Text),
        new("loneoperative", Tx.lone_operative.Text, Category.Midround, null, Tx.a_solo_nuclear_operative_that_has_a.Text, Tx.retrieve_the_nuclear_authentication_disk.Text),
        new("malfai", Tx.malfunctioning_ai.Text, Category.Roundstart, null, Tx.with_a_law_zero_to_complete_your.Text),
        new("malfaimidround", Tx.value_drifted_ai.Text, Category.Midround, null, Tx.a_form_of_malfunctioning_ai_that_is.Text, Tx.with_a_law_zero_to_complete_your.Text),
        new("nightmare", Tx.nightmare.Text, Category.Midround, null, Tx.use_your_light_eater_to_break_sources.Text),
        new("obsessed", Tx.obsessed.Text, Category.Midround, null, Tx.youre_obsessed_with_someone_your_obsessi.Text),
        new("operative", Tx.nuclear_operative.Text, Category.Roundstart, null, Tx.congratulations_agent_you_have_been_chos.Text, Tx.retrieve_the_nuclear_authentication_disk.Text),
        new("operativemidround", Tx.nuclear_assailant.Text, Category.Midround, null, Tx.a_form_of_nuclear_operative_that_is.Text, Tx.retrieve_the_nuclear_authentication_disk.Text),
        new("paradoxclone", Tx.paradox_clone.Text, Category.Midround, null, Tx.a_freak_time_space_anomaly_has_teleporte.Text),
        new("provocateur", Tx.provocateur.Text, Category.Latejoin, null, Tx.a_form_of_head_revolutionary_that_can.Text, Tx.armed_with_a_flash_convert_as_many.Text),
        new("revenant", Tx.revenant.Text, Category.Midround, null, Tx.become_the_mysterious_revenant_break_win.Text),
        new("sentiencepotionspawn", Tx.sentient_creature.Text, Category.Midround, null, Tx.either_by_cosmic_happenstance_or_due_to.Text, Tx.this_is_a_blanket_preference_the_more.Text),
        new("spacedragon", Tx.space_dragon.Text, Category.Midround, null, Tx.become_a_ferocious_space_dragon_breathe.Text),
        new("spaceninja", Tx.space_ninja.Text, Category.Midround, null, Tx.the_spider_clan_practice_a_sort_of.Text, Tx.become_a_conniving_space_ninja_equipped.Text),
        new("spy", Tx.spy.Text, Category.Roundstart, null, Tx.your_mission_should_you_choose_to_accept.Text, Tx.complete_spy_bounties_to_earn_rewards_fr.Text),
        new("stowawaychangeling", Tx.stowaway_changeling.Text, Category.Latejoin, null, Tx.a_changeling_that_found_its_way_onto.Text, Tx.transform_yourself_or_others_into_differ.Text),
        new("syndicateinfiltrator", Tx.syndicate_infiltrator.Text, Category.Latejoin, -1, Tx.a_form_of_traitor_that_can_activate.Text, Tx.start_with_an_uplink_to_purchase_your.Text),
        new("syndicatesleeperagent", Tx.syndicate_sleeper_agent.Text, Category.Midround, -1, Tx.a_form_of_traitor_that_can_activate_2.Text, Tx.start_with_an_uplink_to_purchase_your.Text),
        new("traitor", Tx.traitor.Text, Category.Roundstart, -1, Tx.an_unpaid_debt_a_score_to_be.Text, Tx.start_with_an_uplink_to_purchase_your.Text),
        new("voidwalker", Tx.voidwalker.Text, Category.Midround, null, Tx.move_through_space_and_pull_people_into.Text),
        new("wizard", Tx.wizard.Text, Category.Roundstart, null, Tx.greetings_were_the_wizards_of_the_wizard.Text, Tx.choose_between_a_variety_of_powerful_spe.Text),
        new("wizardmidround", Tx.wizard_midround.Text, Category.Midround, null, Tx.a_form_of_wizard_that_is_offered.Text, Tx.choose_between_a_variety_of_powerful_spe.Text),
        new("xenomorph", Tx.xenomorph.Text, Category.Midround, null, Tx.become_the_extraterrestrial_xenomorph_st.Text),
    };

    // AntagsPage.tsx:24 binaryInsertAntag: each category sorted by `${priority}_${name}` (an unset priority is "undefined")
    internal static IEnumerable<Antagonist> AntagsOf(Category category)
        => Antagonists.Where(a => a.Category == category).OrderBy(a => (a.Priority?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "undefined") + "_" + a.Name, StringComparer.Ordinal);

    // AntagsPage.tsx:224 AntagsPage
    private static UiNode AntagsPage(TguiContext c)
        => new UiNode(UiKind.Box) { Key = "antags" }.With(
            AntagSelection(c, Tx.roundstart.Text, AntagsOf(Category.Roundstart).ToArray()),
            AntagSelection(c, Tx.midround.Text, AntagsOf(Category.Midround).ToArray()),
            AntagSelection(c, Tx.latejoin.Text, AntagsOf(Category.Latejoin).ToArray()));

    // AntagsPage.tsx:53 AntagSelection: the section's predicted state starts as the server's selected_antags
    private static UiNode AntagSelection(TguiContext c, string name, Antagonist[] antagonists)
    {
        string stateKey = "antags:" + name;
        string[] predicted = c.UseState(stateKey, c.Data.Arr("selected_antags").Select(v => v.AsStr()).ToArray());
        var predictedState = new HashSet<string>(predicted, StringComparer.Ordinal);
        IReadOnlyList<UiValue> bans = c.Data.Arr("antag_bans");
        UiValue daysLeftData = c.Data.Get("antag_days_left");
        UiValue icons = c.Data.Get("antagonist_icons");

        void Toggle(string[] keys, bool toggled)
        {
            var newState = new HashSet<string>(predictedState, StringComparer.Ordinal);
            foreach (string key in keys)
            {
                if (toggled)
                    newState.Add(key);
                else
                    newState.Remove(key);
            }
            c.SetState(stateKey, newState.ToArray());
            c.Act("set_antags", ("antags", UiValue.ListOf(keys.Select(k => UiValue.Of(k)))), ("toggled", toggled));
        }

        string[] antagonistKeys = antagonists.Select(a => a.Key).ToArray();
        var flex = new UiNode(UiKind.Stack) { Key = "list", Wrap = true, Align = "flex-end" };
        foreach (Antagonist antagonist in antagonists)
        {
            bool isBanned = bans.Any(b => b.AsStr() == antagonist.Key);
            double daysLeft = daysLeftData?.Get(antagonist.Key)?.AsNum() ?? 0;
            string state = isBanned || daysLeft > 0 ? "banned" : predictedState.Contains(antagonist.Key) ? "on" : "off";
            UiValue picture = icons?.Get(antagonist.Key);
            // .antagonist-icon-parent: a round 96 px picture with the state's border (green on, red off, grey banned); the picture is
            // dimmed when off or banned
            var parent = new UiNode(UiKind.Button)
            {
                Key = "icon", Circular = true, Width = "96px", Height = "96px", Color = state switch { "on" => "green", "off" => "red", _ => "grey" },
                Tooltip = isBanned ? Loc.T(Tx.you_are_banned_from, antagonist.Name) : string.Join("\n\n", antagonist.Description),
                Slashed = isBanned, Selected = state == "on",
                OnClick = () =>
                {
                    if (isBanned)
                        return;
                    Toggle(new[] { antagonist.Key }, !predictedState.Contains(antagonist.Key));
                },
            };
            if (picture != null && picture.Items.Count >= 2)
                parent.With(new UiNode(UiKind.Box) { Key = "picture", DmIcon = picture.Items[0].AsStr(), DmIconState = picture.Items[1].AsStr(), Size = 3, Opacity = state == "on" ? null : 0.5 });
            if (daysLeft > 0)
                parent.With(new UiNode(UiKind.Box) { Key = "days", Bold = false, Text = Loc.T(Tx.days_left, daysLeft.ToString(System.Globalization.CultureInfo.InvariantCulture)) });
            flex.With(new UiNode(UiKind.StackItem) { Key = "antag:" + antagonist.Key }.With(new UiNode(UiKind.Stack) { Vertical = true, Align = "center" }.With(
                new UiNode(UiKind.StackItem) { Key = "name", Width = "100px" }.With(new UiNode(UiKind.Box) { Bold = true, TextAlign = "center", Text = antagonist.Name }),
                new UiNode(UiKind.StackItem) { Key = "parent", Align = "center" }.With(parent))));
        }

        return new UiNode(UiKind.Section)
        {
            Key = "section:" + name, Title = name,
            Buttons = new UiNode(UiKind.Fragment).With(
                new UiNode(UiKind.Button) { Key = "enable", Color = "good", Text = Tx.enable_all.Text, OnClick = () => Toggle(antagonistKeys, true) },
                new UiNode(UiKind.Button) { Key = "disable", Color = "bad", Text = Tx.disable_all.Text, OnClick = () => Toggle(antagonistKeys, false) }),
        }.With(flex);
    }

    // ---- JobsPage.tsx ----

    // types.ts JobPriority and JoblessRole
    private const int PriorityLow = 1, PriorityMedium = 2, PriorityHigh = 3;
    private static readonly (int Value, string Text)[] JoblessRoles =
    {
        (1, "Join as {0} if unavailable"), (2, Tx.join_as_a_random_job_if_unavailable.Text), (3, Tx.return_to_lobby_if_unavailable.Text),
    };

    // JobsPage: the jobless role dropdown over three columns of departments, each column under its priority headers
    private static UiNode JobsPage(TguiContext c)
    {
        UiNode Column(string key, params string[] departments) => new UiNode(UiKind.StackItem) { Key = key, Grow = 1 }.With(
            new UiNode(UiKind.Stack) { Vertical = true }.With(new[] { PriorityHeaders() }.Concat(departments.Select(d => Department(c, d))).Where(n => n != null)));
        return new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "top" }.With(new UiNode(UiKind.Stack).With(
                new UiNode(UiKind.StackItem) { Key = "characters", Grow = 1 }.With(CharacterSection(c)),
                new UiNode(UiKind.StackItem) { Key = "jobless", Width = "280px" }.With(JoblessRoleDropdown(c)))),
            new UiNode(UiKind.StackItem) { Key = "departments" }.With(new UiNode(UiKind.Stack) { Fill = true }.With(
                Column("left", Tx.engineering.Text, Tx.science.Text, Tx.silicon.Text, Tx.assistant.Text),
                Column("middle", Tx.captain.Text, Tx.service.Text, Tx.cargo.Text),
                Column("right", Tx.security.Text, Tx.medical.Text))));
    }

    // CharacterSection: Show Characters opens tg's menu of the filled slots, each one dragged onto a job's name (JobRow). The menu is
    // drawn in the page's flow, under the button, where tg floats it and hides it while a character is dragged.
    private static UiNode CharacterSection(TguiContext c)
    {
        bool open = c.UseState("charactersOpen", false);
        var section = new UiNode(UiKind.Stack) { Vertical = true }.With(new UiNode(UiKind.StackItem) { Key = "show" }.With(new UiNode(UiKind.Button)
        {
            Icon = "angle-down", Text = Tx.show_characters.Text, OnClick = () => c.SetState("charactersOpen", !open),
        }));
        if (!open)
            return section;
        string[] profiles = ProfileNames(c);
        return section.With(new UiNode(UiKind.StackItem) { Key = "menu" }.With(new UiNode(UiKind.Section).With(
            new UiNode(UiKind.Stack) { Vertical = true }.With(
                new UiNode(UiKind.StackItem) { Key = "hint" }.With(new UiNode(UiKind.Box)
                {
                    TextAlign = "center", Wrap = true,
                    Text = Tx.drag_a_character_to_a_job_to.Text,
                }),
                new UiNode(UiKind.StackItem) { Key = "profiles" }.With(new UiNode(UiKind.Stack).With(profiles
                    .Select((profile, index) => (profile, index))
                    .Where(p => p.profile != null)
                    .Select(p => new UiNode(UiKind.StackItem) { Key = "profile:" + p.index }.With(new UiNode(UiKind.Button)
                    {
                        Text = p.profile, Color = "transparent",
                        OnDragStart = () => c.SetState("dragging", p.index),
                        OnDragEnd = () => { c.SetState("dragging", -1); c.SetState("hoveringOver", ""); },
                    }))))))));
    }

    // PriorityHeaders (level: tg turns them 315 degrees over the buttons)
    private static UiNode PriorityHeaders() => new UiNode(UiKind.StackItem) { Key = "headers" }.With(new UiNode(UiKind.Stack).With(
        new[] { new UiNode(UiKind.StackItem) { Key = "grow", Grow = 1 } }.Concat(new[] { "Off", "Low", "Med", "High" }.Select(h =>
            new UiNode(UiKind.StackItem) { Key = "h:" + h, Width = "22px" }.With(new UiNode(UiKind.Box) { Text = h, Bold = true, FontSize = "10px", TextAlign = "center" })))));

    // JoblessRoleDropdown: the character's joblessrole preference
    private static UiNode JoblessRoleDropdown(TguiContext c)
    {
        string overflow = c.Data.Str("overflow_role", "");
        string[] options = JoblessRoles.Select(r => string.Format(System.Globalization.CultureInfo.InvariantCulture, r.Text, overflow)).ToArray();
        double selected = c.Data.Get("character_preferences")?.Get("misc")?.Num("joblessrole", 0) ?? 0;
        int at = Array.FindIndex(JoblessRoles, r => r.Value == (int)selected);
        return new UiNode(UiKind.Dropdown)
        {
            Key = "joblessrole", Options = options, TextValue = at >= 0 ? options[at] : null, Width = "100%",
            OnSelected = text =>
            {
                int i = Array.IndexOf(options, text);
                if (i >= 0)
                    c.Act("set_preference", ("preference", "joblessrole"), ("value", JoblessRoles[i].Value));
            },
        };
    }

    // Department: its jobs in jobs_sorted order, the head's row darker and bold (the stylesheet's .head: colors.bg)
    private static UiNode Department(TguiContext c, string name)
    {
        UiValue jobsData = c.Data.Get("constant_data")?.Get("jobs");
        UiValue department = jobsData?.Get("departments")?.Get(name);
        // This isn't necessarily a bug: a department can be removed without editing the UI.
        if (department == null)
            return null;
        string color = department.Str("color", "#808080");
        string head = department.Str("head", null);
        UiValue jobs = jobsData.Get("jobs");
        var rows = jobsData.Get("jobs_sorted")?.Items
            .Select(j => j.Text)
            .Where(j => jobs?.Get(j)?.Str("department", null) == name)
            .Select(j => JobRow(c, j, jobs.Get(j), j == head ? JobSelection.Darken(color, 15) : color, j == head));
        return new UiNode(UiKind.StackItem) { Key = "department:" + name }.With(new UiNode(UiKind.Stack) { Vertical = true }.With(rows ?? Enumerable.Empty<UiNode>()));
    }

    // JobRow: the job's name (its description as the tooltip) and its right side: the hours or days it still needs, Banned, or the
    // priority buttons
    private static UiNode JobRow(TguiContext c, string name, UiValue job, string background, bool isHead)
    {
        bool isOverflow = c.Data.Str("overflow_role", null) == name;
        UiValue preference = c.Data.Get("job_preferences")?.Items.FirstOrDefault(p => p.Str("job", null) == name);
        int priority = (int)(preference?.Num("priority", 0) ?? 0);
        UiValue experience = c.Data.Get("job_required_experience")?.Get(name);
        double daysLeft = c.Data.Get("job_days_left")?.Num(name, 0) ?? 0;
        bool banned = c.Data.Get("job_bans")?.Items.Any(b => b.Text == name) == true;

        UiNode Right(string text) => new UiNode(UiKind.Box) { Text = text, TextAlign = "right", Color = "black" };
        UiNode rightSide;
        if (experience != null)
            rightSide = Right(Loc.T(Tx.h_as, Math.Ceiling(experience.Num("required_playtime", 0) / 60), experience.Str("experience_type", "")));
        else if (daysLeft > 0)
            rightSide = Right(Loc.T(Tx.day_left, daysLeft, daysLeft == 1 ? "" : "s"));
        else if (banned)
            rightSide = Right(Tx.banned.Text);
        else
            rightSide = PriorityButtons(c, name, isOverflow, priority);

        // the name, where a dragged character is dropped (tg's onDrop: set_job_to_profile, the slot 1-indexed); lighter while a drag is
        // over it (the stylesheet's .job-name.hovered)
        int dragging = c.UseState("dragging", -1);
        bool hovered = c.UseState("hoveringOver", "") == name;
        var nameNode = new UiNode(UiKind.Box)
        {
            Text = name, Color = "black", Bold = isHead, Tooltip = job?.Str("description", null), FontSize = isHead && name == Tx.captain.Text ? "17px" : null,
            OnDragEnter = () => c.SetState("hoveringOver", name),
            OnDrop = () =>
            {
                if (dragging >= 0)
                    c.Act("set_job_to_profile", ("job", name), ("profile", dragging + 1));
                c.SetState("dragging", -1);
                c.SetState("hoveringOver", "");
            },
        };
        var nameColumn = new UiNode(UiKind.Stack) { Vertical = true }.With(new UiNode(UiKind.StackItem)
        {
            // tg's pl 0.3em, pt 0.2em, widened so the name clears the row's edge in the pixel font
            Key = "jobName", Background = hovered ? JobSelection.Lighten(background, 15) : null, Padding = (2.4, 0, 0, 6),
        }.With(nameNode));

        // the assigned character: "↳ name" and its times button
        double? slot = preference?.Get("assigned_profile_slot") is { Kind: not UiValueKind.Null } s ? s.Number : null;
        string[] profiles = ProfileNames(c);
        if (slot is double assigned && assigned >= 1 && assigned <= profiles.Length)
            nameColumn.With(new UiNode(UiKind.StackItem) { Key = "assigned" }.With(new UiNode(UiKind.Stack) { Align = "center" }.With(
                new UiNode(UiKind.StackItem) { Key = "profile" }.With(new UiNode(UiKind.Box) { Text = "↳ " + profiles[(int)assigned - 1], Color = "#4f4f4f" }),
                new UiNode(UiKind.StackItem) { Key = "unassign" }.With(new UiNode(UiKind.Button)
                {
                    Icon = "times", Color = "transparent", OnClick = () => c.Act("set_job_to_profile", ("job", name), ("profile", -1)),
                }))));

        return new UiNode(UiKind.StackItem) { Key = "job:" + name, Background = background }.With(new UiNode(UiKind.Stack) { Align = "center" }.With(
            new UiNode(UiKind.StackItem) { Key = "name", Grow = 1.5 }.With(nameColumn),
            new UiNode(UiKind.StackItem) { Key = "right", Grow = 1 }.With(rightSide)));
    }

    // PriorityButtons and PriorityButton: an 18px button per priority in its colour while set, white otherwise (Off and On for the
    // overflow role)
    private static UiNode PriorityButtons(TguiContext c, string name, bool isOverflow, int priority)
    {
        UiNode Button(string text, string color, bool enabled, int? level) => new UiNode(UiKind.StackItem) { Key = "p:" + text, Width = "22px" }.With(
            new UiNode(UiKind.Button)
            {
                Width = "18px", Height = "18px", Color = enabled ? color : "white", Tooltip = text, Circular = true, Slashed = text == Tx.off.Text,
                OnClick = () => c.Act("set_job_preference", ("job", name), ("level", level)),
            });
        UiNode[] buttons = isOverflow
            ? new[] { Button(Tx.off.Text, "light-grey", priority == 0, null), Button(Tx.on.Text, "green", priority != 0, PriorityHigh) }
            : new[]
            {
                Button(Tx.off.Text, "light-grey", priority == 0, null), Button(Tx.low.Text, "red", priority == PriorityLow, PriorityLow),
                Button(Tx.medium.Text, "yellow", priority == PriorityMedium, PriorityMedium), Button(Tx.high.Text, "green", priority == PriorityHigh, PriorityHigh),
            };
        return new UiNode(UiKind.Stack) { Justify = "flex-end" }.With(buttons);
    }

    // CharacterPreferences/MainPage.tsx MainPage
    private static UiNode MainPage(TguiContext c)
    {
        UiValue prefs = c.Data.Get("character_preferences");
        string gender = prefs?.Get("misc")?.Str("gender", "male") ?? "male";
        string nameKey = c.Data.Str("name_to_use", "real_name");
        string name = prefs?.Get("names")?.Str(nameKey) ?? "";
        UiValue constants = c.Data.Get("constant_data");

        // CharacterControls: the gender button (GenderButton's floating menu of the four genders, drawn open)
        var genders = new UiNode(UiKind.Stack) { Key = "genders" }.With(Genders.Select(g => new UiNode(UiKind.StackItem) { Key = "gender:" + g.Gender }.With(
            new UiNode(UiKind.Button)
            {
                Icon = g.Icon, FontSize = "22px", Tooltip = g.Text, Selected = g.Gender == gender,
                OnClick = () => c.Act("set_preference", ("preference", "gender"), ("value", g.Gender)),
            })));

        // NameInput (names.tsx): the name, edited in place, and MultiNameInput's dice for the real name
        var nameRow = new UiNode(UiKind.Stack) { Key = "name", Align = "center" }.With(
            new UiNode(UiKind.StackItem) { Key = "edit" }.With(new UiNode(UiKind.Icon) { Icon = "edit", Color = "rgba(255, 255, 255, 0.5)" }),
            new UiNode(UiKind.StackItem) { Key = "input", Grow = 1 }.With(new UiNode(UiKind.Input)
            {
                Key = "name:" + nameKey, Fluid = true, TextValue = name, MaxLength = 42,
                OnCommit = value => c.Act("set_preference", ("preference", nameKey), ("value", value)), ShowsServerAfterCommit = true,
            }),
            new UiNode(UiKind.StackItem) { Key = "dice" }.With(new UiNode(UiKind.Button)
            {
                Icon = "dice", Tooltip = Tx.randomize.Text, OnClick = () => c.Act("randomize_name", ("preference", nameKey)),
            }));

        // CharacterControls: the species button opens the species page; the gender shows unless the species has no sexes
        // (currentSpeciesData.sexes); the delete button is open while more than one slot holds a character
        UiValue currentSpecies = constants?.Get("species")?.Get(prefs?.Get("misc")?.Str("species", null) ?? "");
        bool showGender = currentSpecies == null || currentSpecies.Truthy("sexes");
        bool deleteOpen = c.UseState("deleteCharacterPopupOpen", false);
        var controls = new UiNode(UiKind.Stack) { Key = "controlsRow" }.With(
            new UiNode(UiKind.StackItem) { Key = "rotate" }.With(new UiNode(UiKind.Button)
            {
                Icon = "undo", FontSize = "22px", Tooltip = Tx.rotate.Text, OnClick = () => c.Act("rotate"),
            }),
            new UiNode(UiKind.StackItem) { Key = "species" }.With(new UiNode(UiKind.Button)
            {
                Icon = "paw", FontSize = "22px", Tooltip = Tx.species.Text, OnClick = () => c.SetState("page", Tx.species.Text),
            }),
            new UiNode(UiKind.StackItem) { Key = "genders", Grow = 1 }.With(showGender ? genders : null),
            new UiNode(UiKind.StackItem) { Key = "delete" }.With(new UiNode(UiKind.Button)
            {
                Icon = "trash", FontSize = "22px", Color = "red", Tooltip = Tx.delete_character.Text,
                Disabled = ProfileNames(c).Count(n => !string.IsNullOrEmpty(n)) <= 1,
                OnClick = () => c.SetState("deleteCharacterPopupOpen", true),
            }));

        var left = new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "controls" }.With(controls),
            new UiNode(UiKind.StackItem) { Key = "preview", Grow = 1 }.With(CharacterPreview(c, c.Data.Str("character_preview_view", null))),
            new UiNode(UiKind.StackItem) { Key = "nameinput" }.With(nameRow),
            new UiNode(UiKind.StackItem) { Key = "alternatenames" }.With(MultiNameInput(c, prefs?.Get("names"), constants?.Get("names")?.Get("types"))));

        // the main features: the clothing's and the features' choice buttons in a wrapping column; a pressed one shows its
        // ChoicedSelection beside the column, where tg floats it (the kit's Floating opens on hover, not on a click)
        string open = c.UseState<string>("feature", null);
        // getRandomization: a randomizable feature's setting while the body is random (or the random toggle is on)
        UiValue nonContextual = prefs?.Get("non_contextual");
        bool randomToggle = c.UseState("randomToggle", false);
        bool randomBodyEnabled = (nonContextual?.Get("random_body") is UiValue randomBody && randomBody.Number != RandomDisabled) || randomToggle;
        UiValue randomizable = constants?.Get("random")?.Get("randomizable");
        int? Randomization(string key) => randomBodyEnabled && randomizable != null && randomizable.Items.Any(i => i.Text == key)
            ? (int)(prefs?.Get("randomization")?.Num(key, RandomDisabled) ?? RandomDisabled) : null;
        var mainFeatures = new UiNode(UiKind.Stack) { Key = "mainFeatures", Vertical = true, Fill = true, Wrap = true };
        UiValue openCatalog = null;
        string openValue = null;
        foreach (KeyValuePair<string, UiValue> feature in (prefs?.Get("clothing")?.Fields ?? []).Concat(prefs?.Get("features")?.Fields ?? []))
        {
            UiValue catalog = constants?.Get(feature.Key);
            if (feature.Key == open)
            {
                openCatalog = catalog;
                openValue = feature.Value.Text;
            }
            mainFeatures.With(new UiNode(UiKind.StackItem) { Key = "feature:" + feature.Key }.With(catalog == null
                ? new UiNode(UiKind.Button) { Height = "4em", Width = "4em", Disabled = true } // skeleton button
                : MainFeature(c, feature.Key, feature.Value.Text, catalog, open, Randomization(feature.Key))));
        }

        UiNode selection = openCatalog == null ? null : new UiNode(UiKind.StackItem) { Key = "selection" }.With(
            ChoicedSelection(c, open, openCatalog, openValue, prefs?.Get("supplemental_features")));

        // the two PreferenceLists: the contextual (secondary) features and the non-contextual preferences; with a random body the
        // non-contextual list gains random_species (its value is the randomization's, read by its input), otherwise it loses
        // random_name (the server doesn't know whether the random toggle is on)
        var nonContextualFields = (nonContextual?.Fields ?? []).Where(f => randomBodyEnabled || f.Key != "random_name");
        if (randomBodyEnabled)
            nonContextualFields = nonContextualFields.Where(f => f.Key != "random_species").Append(new KeyValuePair<string, UiValue>("random_species", null));
        var lists = new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            PreferenceList(c, "secondary", prefs?.Get("secondary_features")?.Fields ?? [], constants, gender, Randomization),
            PreferenceList(c, "nonContextual", nonContextualFields, constants, gender, Randomization));

        var page = new UiNode(UiKind.Stack) { Height = $"{ClothingSidebarRows * ClothingCellSize}px" }.With(
            new UiNode(UiKind.StackItem) { Key = "left", Width = "300px" }.With(left),
            new UiNode(UiKind.StackItem) { Key = "main" }.With(mainFeatures),
            selection,
            new UiNode(UiKind.StackItem) { Key = "right", Grow = 1 }.With(lists));
        return deleteOpen ? new UiNode(UiKind.Fragment).With(DeleteCharacterPopup(c, name), page) : page;
    }

    // names.tsx MultiNameInput: the alternate names by their group; tg's modal is a section opened under the name (the job names, the
    // religion's) with the same rows
    private static UiNode MultiNameInput(TguiContext c, UiValue names, UiValue types)
    {
        bool open = c.UseState("multiNameInputOpen", false);
        var box = new UiNode(UiKind.Box) { Key = "multinames" }.With(new UiNode(UiKind.Button)
        {
            Key = "alternate", Text = Tx.alternate_names.Text, Icon = "ellipsis-v", Fluid = true, Selected = open,
            OnClick = () => c.SetState("multiNameInputOpen", !open),
        });
        if (!open || types == null)
            return box;
        var list = new UiNode(UiKind.LabeledList);
        foreach (KeyValuePair<string, UiValue> type in types.Fields.Where(f => f.Key != "real_name").OrderBy(f => f.Value.Str("group", ""), StringComparer.Ordinal).ThenBy(f => f.Key, StringComparer.Ordinal))
        {
            string key = type.Key;
            var row = new UiNode(UiKind.Stack) { Key = "name:" + key }.With(new UiNode(UiKind.StackItem) { Key = "input", Grow = 1 }.With(new UiNode(UiKind.Input)
            {
                Key = "alternate:" + key, Fluid = true, TextValue = names?.Str(key) ?? "",
                OnCommit = value => c.Act("set_preference", ("preference", key), ("value", value)), ShowsServerAfterCommit = true,
            }));
            if (type.Value.Truthy("can_randomize"))
                row.With(new UiNode(UiKind.StackItem) { Key = "dice" }.With(new UiNode(UiKind.Button)
                {
                    Icon = "dice", Tooltip = Tx.randomize.Text, OnClick = () => c.Act("randomize_name", ("preference", key)),
                }));
            list.With(new UiNode(UiKind.LabeledItem) { Key = key, Label = type.Value.Str("explanation", key) }.With(row));
        }
        return box.With(new UiNode(UiKind.Section) { Key = "alternatesection", Title = Tx.alternate_names.Text }.With(list));
    }

    // MainPage.tsx's sizes
    private const int ClothingCellSize = 48;
    private const int ClothingSidebarRows = 9;
    private const int ClothingSelectionCellSize = 48;
    private const double ClothingSelectionWidth = 5.4;
    private const double ClothingSelectionMultiplier = 5.2;

    // types.ts RandomSetting, and RandomizationButton.tsx's options
    private const int RandomAntagOnly = 1, RandomDisabled = 2, RandomEnabled = 3;
    private static readonly (int Value, string Text)[] RandomOptions =
    {
        (RandomDisabled, Tx.do_not_randomize.Text),
        (RandomEnabled, Tx.always_randomize.Text),
        (RandomAntagOnly, Tx.randomize_when_antagonist.Text),
    };

    // preferences/features: the names of the ported character preferences (character_preferences/*.tsx, species_features.tsx,
    // randomization.tsx) and which input each takes (FeatureColorInput, FeatureDropdownInput, ...)
    private static readonly Dictionary<string, string> FeatureNames = new(StringComparer.Ordinal)
    {
        ["age"] = Tx.age.Text,
        ["body_type"] = Tx.body_type.Text,
        ["skin_tone"] = Tx.skin_tone.Text,
        ["eye_color"] = Tx.eye_color.Text,
        ["feature_cat_ears"] = Tx.ears.Text, // gaps SP1: species_features.tsx, FeatureDropdownInput
        ["feature_cat_tail"] = Tx.tail.Text,
        ["feature_lizard_legs"] = Tx.legs.Text,
        ["feature_lizard_spines"] = Tx.spines.Text,
        ["feature_lizard_tail"] = Tx.tail.Text,
        ["feature_mcolor"] = Tx.mutant_color.Text, // FeatureColorInput
        ["feature_monkey_tail"] = Tx.tail.Text, // D349: species_features.tsx, FeatureDropdownInput
        ["feature_vampire_status"] = Tx.vampire_status.Text, // FeatureDropdownInput
        ["feature_fish_tail_color"] = Tx.fish_tail_color.Text, // FeatureColorInput
        ["feature_cerulean_frills"] = Tx.fish_frills.Text, // CheckboxInput
        ["heterochromatic"] = Tx.heterochromatic_right_eye_color.Text, // FeatureColorInput
        // the quirks' own preferences, shown in their customization popups (blindfold_color.tsx, chipped.tsx, food_allergy.tsx,
        // glasses.tsx, hemiplegic.tsx, junkie.tsx, language.tsx, paint_color.tsx, paraplegic.tsx, phobia.tsx, prosthetic_limb.tsx,
        // prosthetic_organ.tsx, rds_limit.tsx, scarred_eye.tsx, spacer_born.tsx, trans_prosthetic.tsx); the iconned dropdowns
        // (chipped, glasses, language) show their icons
        ["alcoholic"] = Tx.favorite_drink.Text,
        ["blindfold_color"] = Tx.blindfold_color.Text, // FeatureColorInput
        ["chipped"] = Tx.chipped.Text,
        ["csl_strength"] = Tx.language_skill.Text,
        ["food_allergy"] = Tx.food_allergy.Text,
        ["glasses"] = Tx.glasses.Text,
        ["hemiplegic"] = Tx.hemiplegic.Text,
        ["junkie"] = Tx.addiction.Text,
        ["language"] = Tx.language.Text,
        ["language_skill"] = Tx.language_skill.Text,
        ["language_speakable"] = Tx.language_speakable.Text, // CheckboxInput
        ["paint_color"] = Tx.spray_paint_color.Text, // FeatureColorInput
        ["paraplegic"] = Tx.paraplegic.Text,
        ["phobia"] = Tx.phobia.Text,
        ["prosthetic"] = Tx.prosthetic.Text,
        ["prosthetic_organ"] = Tx.prosthetic_organ.Text,
        ["rds_limit"] = Tx.unlimit_hallucinations.Text, // CheckboxInput
        ["scarred_eye"] = Tx.scarred_eye.Text,
        ["smoker"] = Tx.favorite_brand.Text,
        ["spacer_height"] = Tx.character_height.Text,
        ["character_height"] = Tx.character_height.Text, // height.tsx, FeatureDropdownInput
        ["pda_theme"] = Tx.pda_theme.Text, // pda.tsx, FeatureDropdownInput
        ["pda_ringtone"] = Tx.pda_ringtone.Text, // pda.tsx, FeatureShortTextInput
        ["trans_prosthetic"] = Tx.augment.Text,
        ["facial_hair_color"] = Tx.facial_hair_color.Text,
        ["facial_hair_gradient"] = Tx.facial_hair_gradient.Text,
        ["facial_hair_gradient_color"] = Tx.facial_hair_gradient_color.Text,
        ["hair_color"] = Tx.hair_color.Text,
        ["hair_gradient"] = Tx.hair_gradient.Text,
        ["hair_gradient_color"] = Tx.hair_gradient_color.Text,
        ["underwear_color"] = Tx.underwear_color.Text,
        ["playtime_reward_cloak"] = Tx.don_gamer_cloak.Text, // playtime_reward_cloak.tsx, CheckboxInput
        ["persistent_scars"] = Tx.persistent_scars.Text, // persistent_scars.tsx, CheckboxInput
        ["prefered_security_department"] = Tx.security_department.Text,
        ["prisoner_crime"] = Tx.prisoner_crime.Text,
        ["random_body"] = Tx.random_body.Text,
        ["random_hardcore"] = Tx.hardcore_random.Text,
        ["random_name"] = Tx.random_name.Text,
        ["random_species"] = Tx.random_species.Text,
        ["tts_voice"] = Tx.voice.Text, // D307: tts_voice.tsx
        ["tts_voice_pitch"] = Tx.voice_pitch_adjustment.Text,
        ["uplink_loc"] = Tx.uplink_spawn_location.Text, // syndicate A2: uplink_loc.tsx, FeatureDropdownInput
    };

    // the features' descriptions, the tooltip of their label (character_preferences/*.tsx)
    private static readonly Dictionary<string, string> FeatureDescriptions = new(StringComparer.Ordinal)
    {
        ["playtime_reward_cloak"] = Tx.your_reward_for_playing_5k_hours_don.Text,
        ["persistent_scars"] = Tx.if_checked_scars_will_persist_across_rou.Text,
        ["language_speakable"] = Tx.if_unchecked_youll_only_be_able_to.Text,
        ["language_skill"] = Tx.the_percentage_of_the_language_you_can.Text,
        ["csl_strength"] = Tx.the_percentage_of_common_you_can_underst.Text,
        ["rds_limit"] = Tx.checking_this_box_will_remove_limitation.Text,
    };

    // the features drawn by FeatureIconnedDropdownInput
    private static readonly HashSet<string> IconnedDropdowns = new(StringComparer.Ordinal)
        { "ai_core_display", "ai_emote_display", "ai_hologram_display", "chipped", "glasses", "language" };

    private static bool IsColorFeature(string key) => key is "eye_color" or "facial_hair_color" or "facial_hair_gradient_color" or "hair_color"
        or "hair_gradient_color" or "underwear_color" or "feature_mcolor" or "feature_fish_tail_color" or "heterochromatic" or "paint_color"
        or "blindfold_color";

    // A choice's picture (the constant data's icons: list(resource, state), DV44) in a box of 32 px times size.
    private static UiNode Picture(UiValue catalog, string choice, double size)
    {
        UiValue icon = catalog?.Get("icons")?.Get(choice);
        if (icon == null || icon.Items.Count < 2)
            return null;
        return new UiNode(UiKind.Box) { Key = "picture", DmIcon = icon.Items[0].Text, DmIconState = icon.Items[1].Text ?? "", Size = size };
    }

    // MainFeature: a 48 px button of the current choice's picture that opens its ChoicedSelection; with a randomization, the picture
    // moves up and left (tg's translate -70 %, scale 1.1) and the RandomizationButton sits in the bottom right corner
    private static UiNode MainFeature(TguiContext c, string key, string value, UiValue catalog, string open, int? randomization)
    {
        var button = new UiNode(UiKind.Button)
        {
            Height = $"{ClothingCellSize}px", Width = $"{ClothingCellSize}px", Tooltip = catalog.Str("name"),
            OnClick = () => c.SetState<string>("feature", open == key ? null : key),
        };
        if (randomization is not int setting)
            return button.With(Picture(catalog, value, 1.3));
        UiNode picture = Picture(catalog, value, 1.1);
        if (picture != null)
            picture.Anchor = "top-left";
        UiNode dice = RandomizationButton(key, setting, v => SetRandomization(c, key, v));
        dice.Anchor = "bottom-right";
        return button.With(picture, dice);
    }

    // createSetRandomization
    private static void SetRandomization(TguiContext c, string preference, int setting) => c.Act("set_random_preference", ("preference", preference), ("value", setting));

    // RandomizationButton.tsx: tg's icon-only dropdown of the three settings, in the setting's colour
    private static UiNode RandomizationButton(string key, int value, Action<int> setValue) => new UiNode(UiKind.Dropdown)
    {
        Key = "random:" + key, Icon = "dice-d20", Options = RandomOptions.Select(o => o.Text).ToList(),
        Color = value switch { RandomAntagOnly => "orange", RandomDisabled => "red", _ => "green" },
        OnSelected = text => setValue(RandomOptions.First(o => o.Text == text).Value),
    };

    // CharacterPreview (CharacterPreview.tsx, a ByondUi map) drawn as a 2D picture (D284), with the Loadout page's two arrows under it
    // (rotate_dummy left and right, DV210) and its Job Clothes checkbox (LoadoutPreviewSection, toggle_job_clothes)
    private static UiNode CharacterPreview(TguiContext c, string mapRef)
    {
        if (string.IsNullOrEmpty(mapRef))
            return new UiNode(UiKind.Box);
        return new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "map", Grow = 1 }.With(new UiNode(UiKind.ByondUi)
            {
                Key = "map:" + mapRef, MapRef = mapRef, MapPicture = true, Width = "100%", Height = "100%",
            }),
            new UiNode(UiKind.StackItem) { Key = "arrows", Align = "center" }.With(new UiNode(UiKind.Stack) { Justify = "center" }.With(
                new UiNode(UiKind.StackItem) { Key = "left" }.With(new UiNode(UiKind.Button)
                {
                    Icon = "chevron-left", OnClick = () => c.Act("rotate_dummy", ("dir", "left")),
                }),
                new UiNode(UiKind.StackItem) { Key = "right" }.With(new UiNode(UiKind.Button)
                {
                    Icon = "chevron-right", OnClick = () => c.Act("rotate_dummy", ("dir", "right")),
                }),
                new UiNode(UiKind.StackItem) { Key = "job_clothes" }.With(new UiNode(UiKind.Button)
                {
                    Text = Tx.job_clothes.Text, Checkbox = c.Data.Get("job_clothes")?.Truthy == true, OnClick = () => c.Act("toggle_job_clothes"),
                }))));
    }

    // ChoicedSelection: the catalog's pictures in a searchable grid, the supplemental feature's colour button in the title
    private static UiNode ChoicedSelection(TguiContext c, string key, UiValue catalog, string selected, UiValue supplemental)
    {
        if (catalog.Get("icons") == null)
            return new UiNode(UiKind.Box) { Color = "red", Text = Tx.provided_catalog_had_no_icons.Text };
        string search = c.UseState("featureSearch:" + key, "");
        string supplementalFeature = catalog.Get("supplemental_feature")?.Text;
        var grid = new UiNode(UiKind.Stack) { Key = "grid", Wrap = true };
        foreach (KeyValuePair<string, UiValue> entry in catalog.Get("icons").Fields)
        {
            if (search.Length > 0 && !entry.Key.Contains(search, StringComparison.OrdinalIgnoreCase))
                continue; // tgui's createSearch
            string choice = entry.Key;
            grid.With(new UiNode(UiKind.StackItem) { Key = "choice:" + choice }.With(new UiNode(UiKind.Button)
            {
                Height = $"{ClothingSelectionCellSize}px", Width = $"{ClothingSelectionCellSize}px", Selected = choice == selected, Tooltip = choice,
                OnClick = () => c.Act("set_preference", ("preference", key), ("value", choice)),
            }.With(Picture(catalog, choice, 0.8))));
        }
        string name = catalog.Str("name");
        return new UiNode(UiKind.Box)
        {
            Key = "choicedSelection",
            Height = $"{ClothingSelectionCellSize * ClothingSelectionMultiplier}px",
            Width = $"{ClothingSelectionCellSize * ClothingSelectionWidth}px",
        }.With(new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "head" }.With(new UiNode(UiKind.Section)
            {
                Fill = true, Title = Loc.T(Tx.select, name.ToLowerInvariant()),
                Buttons = supplementalFeature == null ? null : ColorInput(c, supplementalFeature, supplemental?.Str(supplementalFeature), shrink: true),
            }.With(new UiNode(UiKind.Input) { Key = "search:" + key, Fluid = true, Tooltip = Tx.search.Text, TextValue = search, OnInput = v => c.SetState("featureSearch:" + key, v) })),
            new UiNode(UiKind.StackItem) { Key = "choices", Grow = 1 }.With(new UiNode(UiKind.Section) { Key = "choices:" + key, Fill = true, Scrollable = true }.With(grid))));
    }

    // FeatureColorInput (features/base.tsx): a button of the colour's square ("Change" beside it unless shrunk) that opens tg's picker
    private static UiNode ColorInput(TguiContext c, string key, string value, bool shrink = false)
    {
        string color = string.IsNullOrEmpty(value) ? "#ffffff" : value.StartsWith('#') ? value : "#" + value;
        var row = new UiNode(UiKind.Stack) { Align = "center", Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "square" }.With(new UiNode(UiKind.ColorBox) { Color = color, Width = "11px", Height = "11px" }),
            shrink ? null : new UiNode(UiKind.StackItem) { Key = "change" }.With(new UiNode(UiKind.Box) { Text = Tx.change.Text }));
        return new UiNode(UiKind.Button) { Key = "color:" + key, OnClick = () => c.Act("set_color_preference", ("preference", key)) }.With(row);
    }

    // PreferenceList: a labeled row per preference, sorted by its feature's name, with the feature's input (FeatureValueInput). A popup takes
    // its content's height and a scrolled list has none, so a popup's list is not scrollable.
    private static UiNode PreferenceList(TguiContext c, string key, IEnumerable<KeyValuePair<string, UiValue>> preferences, UiValue constants, string gender, Func<string, int?> randomizations, bool scrollable = true)
    {
        var list = new UiNode(UiKind.LabeledList) { Key = "list" };
        foreach (KeyValuePair<string, UiValue> preference in preferences.OrderBy(p => FeatureNames.TryGetValue(p.Key, out string n) ? n : "\uffff" + p.Key, StringComparer.Ordinal))
        {
            if (!FeatureNames.TryGetValue(preference.Key, out string name))
            {
                list.With(new UiNode(UiKind.Box) { Key = preference.Key, Bold = true, Text = Loc.T(Tx.feature_is_not_recognized, preference.Key) });
                continue;
            }
            UiNode input = FeatureValueInput(c, preference.Key, preference.Value, constants?.Get(preference.Key), gender);
            string featureId = preference.Key;
            UiNode row = randomizations(featureId) is int randomSetting
                ? new UiNode(UiKind.Stack) { Fill = true }.With(
                    new UiNode(UiKind.StackItem) { Key = "random" }.With(RandomizationButton(featureId, randomSetting, v => SetRandomization(c, featureId, v))),
                    new UiNode(UiKind.StackItem) { Key = "input", Grow = 1 }.With(input))
                : input;
            var item = new UiNode(UiKind.LabeledItem) { Key = preference.Key, Label = name };
            if (FeatureDescriptions.TryGetValue(featureId, out string description)) // LabeledList.Item's tooltip
                item.LabelNode = new UiNode(UiKind.Box) { Key = "label", Color = "label", Text = name + ":", Tooltip = description };
            list.With(item.With(row));
        }
        return new UiNode(UiKind.StackItem) { Key = key, Grow = 1 }.With(new UiNode(UiKind.Section) { Key = "list:" + key, Fill = true, Scrollable = scrollable }.With(list));
    }

    // FeatureValueInput: the input of each ported feature
    private static UiNode FeatureValueInput(TguiContext c, string key, UiValue value, UiValue serverData, string gender)
    {
        void Set(object v) => c.Act("set_preference", ("preference", key), ("value", v));
        if (IsColorFeature(key))
            return ColorInput(c, key, value?.Text);
        switch (key)
        {
            case "age": // FeatureNumberInput: its minimum, maximum and step from the constant data
                return new UiNode(UiKind.NumberInput)
                {
                    Key = "age", CommitOnly = true, Value = value.Number,
                    MinValue = serverData?.Num("minimum", 18) ?? 18, MaxValue = serverData?.Num("maximum", 85) ?? 85, Step = serverData?.Num("step", 1) ?? 1,
                    OnChange = v => Set(v),
                };
            case "tts_voice_pitch": // tts_voice.tsx: FeatureSliderInput; D312 (the owner): arrows a step down and up within the bounds (D311: -5 to 5)
            {
                double min = serverData?.Num("minimum", -5) ?? -5, max = serverData?.Num("maximum", 5) ?? 5, step = serverData?.Num("step", 1) ?? 1;
                double pitch = Math.Clamp(value?.Number ?? 0, min, max);
                return new UiNode(UiKind.Stack) { Align = "center" }.With(
                    new UiNode(UiKind.StackItem) { Key = "down" }.With(new UiNode(UiKind.Button)
                    {
                        Icon = "chevron-left", Disabled = serverData == null || pitch <= min, OnClick = () => Set(Math.Max(min, pitch - step)),
                    }),
                    new UiNode(UiKind.StackItem) { Key = "value", Width = "32px" }.With(new UiNode(UiKind.Box) { Text = TguiFormat.JsNumber(pitch), TextAlign = "center" }),
                    new UiNode(UiKind.StackItem) { Key = "up" }.With(new UiNode(UiKind.Button)
                    {
                        Icon = "chevron-right", Disabled = serverData == null || pitch >= max, OnClick = () => Set(Math.Min(max, pitch + step)),
                    }));
            }
            case "tts_voice": // tts_voice.tsx FeatureTTSDropdownInput: the dropdown, then play and play as a robot (the blips are not ported, DV262)
            {
                // D311: a woman's voices for a female character, a man's for a male one, all for the others (the server's own check:
                // datum_controller_subsystem_tts.fits_gender)
                string prefix = gender switch { "male" => Tx.man.Text, "female" => Tx.woman.Text, _ => "" };
                List<string> voices = (serverData?.Get("choices")?.Items ?? []).Select(i => i.Text)
                    .Where(t => t != null && t.StartsWith(prefix, StringComparison.Ordinal)).ToList();
                return new UiNode(UiKind.Stack).With(
                    new UiNode(UiKind.StackItem) { Key = "dropdown", Grow = 1 }.With(new UiNode(UiKind.Dropdown)
                    {
                        Key = key, Options = voices, TextValue = value?.Text ?? "", Width = "100%", Disabled = serverData == null,
                        OnSelected = text => Set(text),
                    }),
                    new UiNode(UiKind.StackItem) { Key = "play" }.With(new UiNode(UiKind.Button) { Icon = "play", OnClick = () => c.Act("play_voice") }),
                    new UiNode(UiKind.StackItem) { Key = "robot" }.With(new UiNode(UiKind.Button) { Icon = "robot", OnClick = () => c.Act("play_voice_robot") }),
                    // D312: the port's radio preview
                    new UiNode(UiKind.StackItem) { Key = "radio" }.With(new UiNode(UiKind.Button) { Icon = "walkie-talkie", Tooltip = Tx.play_over_the_radio.Text, OnClick = () => c.Act("play_voice_radio") }));
            }
            case "random_hardcore": // CheckboxInput
            case "feature_cerulean_frills":
            case "playtime_reward_cloak":
            case "persistent_scars":
            case "language_speakable":
            case "rds_limit":
                return new UiNode(UiKind.Button) { Key = key, Checkbox = value.Truthy, OnClick = () => Set(value.Truthy ? 0 : 1) };
            case "pda_ringtone": // FeatureShortTextInput: the text, its maximum length from the constant data, set when it loses focus
                return new UiNode(UiKind.Input)
                {
                    Key = key, Fluid = true, TextValue = value?.Text ?? "", MaxLength = (int)(serverData?.Num("maximum_length", 0) ?? 0),
                    Disabled = serverData == null, OnCommit = v => Set(v), ShowsServerAfterCommit = true,
                };
            case "random_name": // randomization.tsx random_name: the RandomizationButton
                return RandomizationButton(key, (int)value.Number, v => Set(v));
            case "random_species": // randomization.tsx random_species: the species' randomization
                return RandomizationButton(key, (int)(c.Data.Get("character_preferences")?.Get("randomization")?.Num("species", RandomDisabled) ?? RandomDisabled),
                    v => SetRandomization(c, "species", v));
            case "random_body":
            {
                // randomization.tsx random_body: the RandomizationButton, then Randomize, which turns the random toggle on (every
                // feature's button shows) and asks again: Randomize (randomize_character) or Cancel
                bool toggle = c.UseState("randomToggle", false);
                var row = new UiNode(UiKind.Stack).With(new UiNode(UiKind.StackItem) { Key = "dice" }.With(RandomizationButton(key, (int)value.Number, v => Set(v))));
                if (toggle)
                    row.With(
                        new UiNode(UiKind.StackItem) { Key = "go" }.With(new UiNode(UiKind.Button)
                        {
                            Text = Tx.randomize.Text, Color = "green",
                            OnClick = () =>
                            {
                                c.Act("randomize_character");
                                c.SetState("randomToggle", false);
                            },
                        }),
                        new UiNode(UiKind.StackItem) { Key = "cancel" }.With(new UiNode(UiKind.Button) { Text = Tx.cancel.Text, Color = "red", OnClick = () => c.SetState("randomToggle", false) }));
                else
                    row.With(new UiNode(UiKind.StackItem) { Key = "ask" }.With(new UiNode(UiKind.Button) { Text = Tx.randomize.Text, OnClick = () => c.SetState("randomToggle", true) }));
                return row;
            }
        }
        // FeatureDropdownInput (the gradients, the skin tone, and the body type without "Use gender" for a gender with no physique):
        // generateOptions, a choice's display name or its capitalised value
        UiValue names = serverData?.Get("display_names");
        string Display(string choice) => names?.Get(choice)?.Text is string n && n.Length > 0 ? n : Capitalize(choice);
        List<string> choices = (serverData?.Get("choices")?.Items ?? []).Select(i => i.Text).Where(t => t != null).ToList();
        if (key == "body_type" && gender is not ("male" or "female"))
            choices = choices.Where(v => v is "male" or "female").ToList();
        // FeatureIconnedDropdownInput (chipped.tsx, glasses.tsx, language.tsx, the AI core's displays): a choice with an icon in the
        // server data shows it before its name
        UiValue iconData = IconnedDropdowns.Contains(key) ? serverData?.Get("icons") : null;
        return new UiNode(UiKind.Dropdown)
        {
            Key = key, Options = choices.Select(Display).ToList(), TextValue = value?.Text == null ? "" : Display(value.Text), Width = "100%",
            OptionIcons = iconData == null ? null : choices.Select(ch => iconData.Get(ch) is { Items.Count: >= 2 } icon ? ((string, string)?)(icon.Items[0].Text, icon.Items[1].Text ?? "") : null).ToList(),
            Disabled = serverData == null,
            OnSelected = text => Set(choices.FirstOrDefault(v => Display(v) == text) ?? text),
        };
    }

    // ---- loadout/index.tsx, ItemDisplay.tsx, ModifyPanel.tsx ----

    // the loadout preference's value: each selected item's path to its info (character_preferences.misc.loadout_list)
    private static UiValue LoadoutList(TguiContext c) => c.Data.Get("character_preferences")?.Get("misc")?.Get("loadout_list");

    // LoadoutPage: the search over the category tabs, the preview and the selected items on the left, the catalog of the tab (or the
    // search's results) on the right; an item's cogs open the modify panel over the page (LoadoutModifyDimmer)
    private static UiNode LoadoutPage(TguiContext c)
    {
        UiValue serverData = c.Data.Get("constant_data")?.Get("loadout");
        if (serverData == null)
            return new UiNode(UiKind.NoticeBox) { Text = Tx.loading.Text };
        IReadOnlyList<UiValue> tabs = serverData.Arr("loadout_tabs");
        string search = c.UseState("loadoutSearch", "");
        string selectedTab = c.UseState("loadoutTab", tabs.Count > 0 ? tabs[0].Str("name") : "");
        string modifyPath = c.UseState<string>("loadoutModify", null);

        var tabRow = new UiNode(UiKind.Tabs) { Key = "loadoutTabs", Fluid = true };
        foreach (UiValue tab in tabs)
        {
            string name = tab.Str("name");
            tabRow.With(new UiNode(UiKind.Tab)
            {
                Key = "tab:" + name, Text = name, Icon = tab.Str("category_icon", null), Selected = search.Length <= 1 && name == selectedTab,
                OnClick = () =>
                {
                    c.SetState("loadoutTab", name);
                    c.SetState("loadoutSearch", "");
                },
            });
        }
        var head = new UiNode(UiKind.Section)
        {
            Key = "loadoutHead", Title = " ",
            Buttons = new UiNode(UiKind.Input)
            {
                Key = "loadoutSearch", Width = "200px", Tooltip = Tx.search_for_an_item.Text, TextValue = search, OnInput = v => c.SetState("loadoutSearch", v),
            },
        }.With(tabRow);

        var page = new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "loadoutHead" }.With(head),
            new UiNode(UiKind.StackItem) { Key = "loadoutTabs", Grow = 1 }.With(LoadoutTabs(c, tabs, selectedTab, search)));
        UiValue modifyItem = modifyPath == null ? null : LoadoutItemOf(modifyPath, tabs);
        return modifyItem == null ? page : new UiNode(UiKind.Dimmer) { Key = "loadoutModify", Fill = true }.With(page, LoadoutModifyPanel(c, modifyItem));
    }

    // LoadoutTabs: the preview (60 % of the left column) over the selected items, and the catalog or the search's results
    private static UiNode LoadoutTabs(TguiContext c, IReadOnlyList<UiValue> tabs, string currentTab, string search)
    {
        UiValue activeCategory = tabs.FirstOrDefault(t => t.Str("name") == currentTab);
        bool searching = search.Length > 1;
        UiNode catalog;
        if (searching || activeCategory?.Get("contents") != null)
        {
            string info = activeCategory?.Str("category_info", null);
            catalog = new UiNode(UiKind.Section)
            {
                Key = "catalog", Title = searching ? Tx.search_results.Text : Tx.catalog.Text, Fill = true, Scrollable = true,
                Buttons = string.IsNullOrEmpty(info) ? null : new UiNode(UiKind.Box) { Text = info, Color = "label" },
            }.With(searching ? LoadoutSearchDisplay(c, tabs, search) : LoadoutItemList(c, activeCategory.Arr("contents")));
        }
        else
            catalog = new UiNode(UiKind.Section) { Key = "catalog", Fill = true }.With(new UiNode(UiKind.Box) { Text = Tx.no_contents_for_selected_tab.Text });
        return new UiNode(UiKind.Stack) { Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "left", Width = "250px", Align = "center", Height = "100%" }.With(new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "preview", Height = "60%" }.With(LoadoutPreviewSection(c)),
                new UiNode(UiKind.StackItem) { Key = "selected", Grow = 1 }.With(LoadoutSelectedSection(c, tabs)))),
            new UiNode(UiKind.StackItem) { Key = "catalog", Grow = 1 }.With(catalog));
    }

    // typepathToLoadoutItem: the item of a path, from any tab
    private static UiValue LoadoutItemOf(string path, IReadOnlyList<UiValue> tabs)
        => tabs.SelectMany(t => t.Arr("contents")).FirstOrDefault(i => i.Str("path") == path);

    // ItemIcon: the item's picture (32 px times scale), a red question mark for an item without one
    private static UiNode LoadoutItemIcon(UiValue item, double scale)
    {
        string icon = item.Str("icon", null), state = item.Str("icon_state", null);
        if (string.IsNullOrEmpty(icon) || string.IsNullOrEmpty(state))
            return new UiNode(UiKind.Icon) { Key = "icon", Icon = "question", Color = "red", FontSize = $"{Math.Round(scale * 2.5) * 12}px" };
        return new UiNode(UiKind.Box) { Key = "icon", DmIcon = icon, DmIconState = state, Size = scale };
    }

    // LoadoutSelectedSection: the selected items, each with its picture, its name, the cogs that open its modify panel (if it has
    // buttons) and the cross that deselects it; Clear All asks to confirm
    private static UiNode LoadoutSelectedSection(TguiContext c, IReadOnlyList<UiValue> tabs)
    {
        IReadOnlyList<KeyValuePair<string, UiValue>> loadout = LoadoutList(c)?.Fields ?? [];
        var section = new UiNode(UiKind.Section)
        {
            Key = "selectedItems", Title = Tx.selected_items.Text, Scrollable = true, Fill = true,
            Buttons = c.ButtonConfirm("clear_all_items", new UiNode(UiKind.Button)
            {
                Icon = "times", Color = "red", Text = Tx.clear_all.Text, Disabled = loadout.Count == 0, Tooltip = Tx.clears_all_selected_items_from_all_categ.Text,
                OnClick = () => c.Act("clear_all_items"),
            }),
        };
        foreach (KeyValuePair<string, UiValue> entry in loadout)
        {
            string path = entry.Key;
            UiValue item = LoadoutItemOf(path, tabs);
            if (item == null)
                continue;
            section.With(new UiNode(UiKind.Stack) { Key = "selected:" + path, Align = "center" }.With(
                new UiNode(UiKind.StackItem) { Key = "icon" }.With(LoadoutItemIcon(item, 1)),
                new UiNode(UiKind.StackItem) { Key = "name", Width = "55%" }.With(new UiNode(UiKind.Box) { Text = item.Str("name") }),
                item.Arr("buttons").Count > 0
                    ? new UiNode(UiKind.StackItem) { Key = "modify" }.With(new UiNode(UiKind.Button)
                    {
                        Key = "cogs", Color = "transparent", Width = "32px", OnClick = () => c.SetState("loadoutModify", path),
                    }.With(new UiNode(UiKind.Icon) { Icon = "cogs", Color = "grey", FontSize = "22px" }))
                    : new UiNode(UiKind.StackItem) { Key = "modify", Width = "32px" },
                new UiNode(UiKind.StackItem) { Key = "deselect" }.With(new UiNode(UiKind.Button)
                {
                    Key = "deselect", Color = "transparent", Width = "32px", OnClick = () => c.Act("select_item", ("path", path), ("deselect", true)),
                }.With(new UiNode(UiKind.Icon) { Icon = "times", Color = "red", FontSize = "29px" }))),
                new UiNode(UiKind.Divider) { Key = "divider:" + path });
        }
        return section;
    }

    // LoadoutPreviewSection: the character preview (the char_preview screen object drawn as one 2D picture, DV210) with Job Clothes in
    // its title and the two arrows that turn it under it
    private static UiNode LoadoutPreviewSection(TguiContext c)
    {
        string mapRef = c.Data.Str("character_preview_view", null);
        return new UiNode(UiKind.Section)
        {
            Key = "loadoutPreview", Title = Tx.preview.Text, Fill = true,
            Buttons = new UiNode(UiKind.Button) { Text = Tx.job_clothes.Text, Checkbox = c.Data.Truthy("job_clothes"), OnClick = () => c.Act("toggle_job_clothes") },
        }.With(new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "map", Grow = 1, Align = "center" }.With(string.IsNullOrEmpty(mapRef) ? null : new UiNode(UiKind.ByondUi)
            {
                Key = "map:" + mapRef, MapRef = mapRef, MapPicture = true, Width = "100%", Height = "100%",
            }),
            new UiNode(UiKind.Divider) { Key = "divider" },
            new UiNode(UiKind.StackItem) { Key = "arrows", Align = "center" }.With(new UiNode(UiKind.Stack) { Justify = "center" }.With(
                new UiNode(UiKind.StackItem) { Key = "left" }.With(new UiNode(UiKind.Button) { Icon = "chevron-left", OnClick = () => c.Act("rotate_dummy", ("dir", "left")) }),
                new UiNode(UiKind.StackItem) { Key = "right" }.With(new UiNode(UiKind.Button) { Icon = "chevron-right", OnClick = () => c.Act("rotate_dummy", ("dir", "right")) })))));
    }

    // ItemListDisplay: the items by their group (a heading per group when there is more than one), each an ItemDisplay: a 96 px
    // picture button, green while selected, that selects or deselects it, with its information icons and their tooltips beside it
    // (tg lays them over the picture's top right corner)
    private static UiNode LoadoutItemList(TguiContext c, IEnumerable<UiValue> items)
    {
        UiValue loadout = LoadoutList(c);
        var groups = new List<(string Title, List<UiValue> Items)>();
        foreach (UiValue item in items)
        {
            string group = item.Str("group");
            int index = groups.FindIndex(g => g.Title == group);
            if (index < 0)
            {
                groups.Add((group, new List<UiValue>()));
                index = groups.Count - 1;
            }
            groups[index].Items.Add(item);
        }
        var list = new UiNode(UiKind.Stack) { Key = "itemGroups", Vertical = true };
        foreach ((string title, List<UiValue> groupItems) in groups)
        {
            var grid = new UiNode(UiKind.Stack) { Key = "grid", Wrap = true };
            foreach (UiValue item in groupItems)
            {
                string path = item.Str("path");
                bool active = loadout?.Get(path) != null;
                IReadOnlyList<UiValue> information = item.Arr("information");
                grid.With(new UiNode(UiKind.StackItem) { Key = "item:" + item.Str("name") }.With(new UiNode(UiKind.ImageButton)
                {
                    Key = "itemButton", DmIcon = item.Str("icon", null), DmIconState = item.Str("icon_state", null), Size = 3, Selected = active,
                    Tooltip = item.Str("name"),
                    OnClick = () => c.Act("select_item", ("path", path), ("deselect", active)),
                    Buttons = information.Count == 0 ? null : new UiNode(UiKind.Stack) { Key = "information", Vertical = true }.With(information.Select(info =>
                        new UiNode(UiKind.StackItem) { Key = "info:" + info.Str("icon") }.With(new UiNode(UiKind.Icon)
                        {
                            Icon = info.Str("icon"), Color = "label", FontSize = "14px", Tooltip = info.Str("tooltip"),
                        }))),
                }));
            }
            var group = new UiNode(UiKind.Stack) { Vertical = true };
            if (groups.Count > 1)
                group.With(
                    new UiNode(UiKind.StackItem) { Key = "title" }.With(new UiNode(UiKind.Box) { Text = title, Bold = true, FontSize = "14px", Color = "grey" }),
                    new UiNode(UiKind.Divider) { Key = "divider" });
            group.With(new UiNode(UiKind.StackItem) { Key = "items" }.With(grid));
            list.With(new UiNode(UiKind.StackItem) { Key = "group:" + title }.With(group));
        }
        return list;
    }

    // SearchDisplay: every tab's items whose name holds the search (createSearch), sorted by name
    private static UiNode LoadoutSearchDisplay(TguiContext c, IReadOnlyList<UiValue> tabs, string search)
    {
        string prepared = search.Trim().ToLowerInvariant();
        List<UiValue> found = tabs.SelectMany(t => t.Arr("contents"))
            .Where(i => prepared.Length == 0 || i.Str("name").ToLowerInvariant().Contains(prepared, StringComparison.Ordinal))
            .OrderBy(i => i.Str("name"), StringComparer.Ordinal).ToList();
        return found.Count == 0 ? new UiNode(UiKind.NoticeBox) { Text = Tx.no_items_found.Text } : LoadoutItemList(c, found);
    }

    // LoadoutModifyDimmer: the item's panel over the page: its name and picture, its styles (the reskins, green when worn) and its
    // buttons (LoadoutModifyButton: a checkbox for an on/off button, otherwise a button, green while its active key is set); the cross
    // and Done close it and the greyscale menu a colour button opened
    private static UiNode LoadoutModifyPanel(TguiContext c, UiValue item)
    {
        string path = item.Str("path");
        UiValue info = LoadoutList(c)?.Get(path);
        void Close()
        {
            c.SetState<string>("loadoutModify", null);
            c.Act("close_greyscale_menu");
        }
        var buttons = new UiNode(UiKind.LabeledList) { Key = "modifyButtons" };
        IReadOnlyList<UiValue> reskins = item.Arr("reskins");
        if (item.Get("reskins") is { Kind: UiValueKind.Array })
        {
            var styles = new UiNode(UiKind.Stack) { Key = "styles", Wrap = true };
            foreach (UiValue reskin in reskins)
            {
                // isActive: an item with no info yet wears the skin whose state is its own picture's
                bool active = info is { Kind: UiValueKind.Object }
                    ? info.Get("reskin") != null && info.Str("reskin") == reskin.Str("name")
                    : item.Str("icon_state", null) == reskin.Str("skin_icon_state", null);
                string icon = reskin.Str("skin_icon", null) is { Length: > 0 } skinIcon ? skinIcon : item.Str("icon", null);
                var button = new UiNode(UiKind.Button)
                {
                    Key = "skin:" + reskin.Str("name"), Tooltip = reskin.Str("tooltip"), Color = active ? "green" : null,
                    OnClick = () => c.Act("pass_to_loadout_item", ("subaction", "set_skin"), ("path", path), ("skin", reskin.Str("name"))),
                };
                button.With(string.IsNullOrEmpty(item.Str("icon", null))
                    ? new UiNode(UiKind.Box) { Text = reskin.Str("name") }
                    : new UiNode(UiKind.Box) { Key = "skinIcon", DmIcon = icon, DmIconState = reskin.Str("skin_icon_state"), Size = 2 });
                styles.With(new UiNode(UiKind.StackItem) { Key = "skin:" + reskin.Str("tooltip") }.With(button));
            }
            buttons.With(new UiNode(UiKind.LabeledItem) { Key = "styles", Label = Tx.styles.Text }.With(styles));
        }
        foreach (UiValue button in item.Arr("buttons"))
        {
            string actKey = button.Str("act_key", null);
            string activeKey = button.Str("active_key", null);
            bool isActive = activeKey != null && info.Truthy(activeKey);
            void Pass() => c.Act("pass_to_loadout_item", ("subaction", actKey), ("path", path));
            string activeText = button.Str("active_text", null), inactiveText = button.Str("inactive_text", null);
            UiNode control = !string.IsNullOrEmpty(activeText) && !string.IsNullOrEmpty(inactiveText)
                ? new UiNode(UiKind.Button)
                {
                    Tooltip = button.Str("tooltip_text", null), Checkbox = isActive, Color = isActive ? "green" : null,
                    Text = isActive ? activeText : inactiveText, OnClick = Pass,
                }
                : new UiNode(UiKind.Button)
                {
                    Icon = button.Str("button_icon", null), Tooltip = button.Str("tooltip_text", null), Disabled = string.IsNullOrEmpty(actKey),
                    Color = isActive ? "green" : null, Text = button.Str("button_text", null), OnClick = Pass,
                };
            buttons.With(new UiNode(UiKind.LabeledItem) { Key = "button:" + button.Str("label"), Label = button.Str("label") }.With(control));
        }

        return new UiNode(UiKind.Box) { Key = "modifyPanel", Width = "400px", Background = "#101010" }.With(new UiNode(UiKind.Stack) { Vertical = true }.With(
            new UiNode(UiKind.StackItem) { Key = "close" }.With(new UiNode(UiKind.Stack) { Justify = "flex-end" }.With(
                new UiNode(UiKind.StackItem) { Key = "x" }.With(new UiNode(UiKind.Button) { Icon = "times", Color = "red", OnClick = Close }))),
            new UiNode(UiKind.StackItem) { Key = "body" }.With(new UiNode(UiKind.Stack).With(
                new UiNode(UiKind.StackItem) { Key = "item" }.With(new UiNode(UiKind.Section) { Key = "itemDisplay", Width = "90px", Height = "160px" }.With(
                    new UiNode(UiKind.Stack) { Vertical = true, Justify = "center" }.With(
                        new UiNode(UiKind.StackItem) { Key = "name" }.With(new UiNode(UiKind.Box) { Text = item.Str("name"), Bold = true, Width = "80px", TextAlign = "center" }),
                        new UiNode(UiKind.StackItem) { Key = "picture" }.With(LoadoutItemIcon(item, 3))))),
                new UiNode(UiKind.StackItem) { Key = "buttons", Width = "310px" }.With(new UiNode(UiKind.Section) { Key = "modifySection", Fill = true }.With(buttons)))),
            new UiNode(UiKind.StackItem) { Key = "done" }.With(new UiNode(UiKind.Stack) { Justify = "center" }.With(
                new UiNode(UiKind.StackItem) { Key = "doneButton" }.With(new UiNode(UiKind.Button) { Text = Tx.done.Text, OnClick = Close })))));
    }

    // ---- QuirksPage.tsx ----

    // QuirkPersonalityPage: the Quirks and Personality buttons over the page they pick (contentPage in useState, the quirks first)
    private static UiNode QuirkPersonalityPage(TguiContext c)
    {
        string contentPage = c.UseState("contentPage", "quirks");
        UiNode Tab(string key, string text) => new UiNode(UiKind.StackItem) { Key = key, Grow = 1 }.With(new UiNode(UiKind.Button)
        {
            Text = text, Selected = contentPage == key, Fluid = true, TextAlign = "center", FontSize = "14px",
            OnClick = () => c.SetState("contentPage", key),
        });
        return new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "tabs" }.With(new UiNode(UiKind.Stack).With(Tab("quirks", Tx.quirks.Text), Tab("personality", Tx.personality.Text))),
            contentPage == "personality"
                ? new UiNode(UiKind.StackItem) { Key = "personalityPage", Grow = 1 }.With(PersonalityPage(c))
                : new UiNode(UiKind.StackItem) { Key = "quirkPage", Grow = 1 }.With(QuirkPage(c)));
    }

    // ---- PersonalityPage.tsx ----

    // PersonalityPage: the sentence naming the selected personalities, their count against the maximum, the trash button that clears
    // them, the search, and the personalities' cards, the selected first, then by name. A click on a card selects or deselects it
    // (handle_personality); the server checks the maximum again (its incompatibility check never refuses, a tg bug kept in
    // SSpersonalities.is_incompatible), so the page's own check is what keeps two clashing personalities apart.
    private static UiNode PersonalityPage(TguiContext c)
    {
        UiValue serverData = c.Data.Get("constant_data")?.Get("personality");
        if (serverData == null)
            return null;
        List<UiValue> personalities = serverData.Arr("personalities").ToList();
        UiValue incompatibilities = serverData.Get("personality_incompatibilities");
        List<string> selected = c.Data.Arr("selected_personalities").Select(v => v.AsStr()).ToList();
        double maxPersonalities = c.Data.Num("max_personalities", 0);

        string searchQuery = c.UseState("personalitySearch", "");
        Func<UiValue, bool> personalitySearch = TguiFormat.CreateSearch<UiValue>(searchQuery, p =>
            p.Str("name") + p.Str("description") + p.Str("pos_gameplay_description") + p.Str("neg_gameplay_description") + p.Str("neut_gameplay_description"));
        var filtered = personalities.Where(personalitySearch).ToList();
        // sortPersonalities: the selected first, then by name
        filtered.Sort((a, b) =>
        {
            bool aSelected = selected.Contains(a.Str("path")), bSelected = selected.Contains(b.Str("path"));
            if (aSelected && !bSelected)
                return -1;
            if (!aSelected && bSelected)
                return 1;
            return string.CompareOrdinal(a.Str("name"), b.Str("name")) < 0 ? -1 : 1;
        });

        string NameOf(string path) => personalities.FirstOrDefault(p => p.Str("path") == path)?.Str("name");

        // isIncompatible: the name of a selected personality one of this personality's groups excludes, else null
        string IsIncompatible(UiValue personality)
        {
            foreach (UiValue group in personality.Arr("groups"))
                foreach (string selectedPath in selected)
                {
                    if (selectedPath == personality.Str("path"))
                        continue;
                    if (incompatibilities.Arr(group.AsStr()).Any(v => v.AsStr() == selectedPath) == true)
                        return NameOf(selectedPath) ?? Tx.an_unknown_personality.Text;
                }
            return null;
        }

        // isDisabled: at the maximum, every personality not selected is disabled. tg's check also disables them when the maximum is
        // unlimited (-1), which would stop a second pick; here an unlimited maximum disables none.
        bool IsDisabled(UiValue personality)
        {
            if (maxPersonalities == -1 || selected.Count < maxPersonalities)
                return false;
            return !selected.Contains(personality.Str("path"));
        }

        // getAllSelectedPersonalitiesString: "You are A, B and C." in name order
        string AllSelected()
        {
            var names = personalities.Where(p => selected.Contains(p.Str("path"))).Select(p => p.Str("name")).ToList();
            if (names.Count == 0)
                return Tx.you_have_no_personality.Text;
            names.Sort(string.CompareOrdinal);
            var final = new System.Text.StringBuilder();
            for (int i = 0; i < names.Count; i++)
            {
                final.Append(names[i]);
                if (i < names.Count - 1 && names.Count > 2)
                    final.Append(", ");
                if (i == names.Count - 2)
                {
                    if (final[^1] != ' ')
                        final.Append(' ');
                    final.Append("and ");
                }
            }
            return $"You are {final}.";
        }

        int selectedCount = selected.Count;
        var header = new UiNode(UiKind.Stack) { Fill = true, Align = "center" }.With(
            new UiNode(UiKind.StackItem) { Key = "selected", Grow = 1 }.With(new UiNode(UiKind.Box)
            {
                Text = AllSelected(), Bold = true, FontSize = "20px", TextAlign = "center", Wrap = true,
            }),
            new UiNode(UiKind.StackItem) { Key = "count", Width = "120px" }.With(new UiNode(UiKind.Box)
            {
                Background = "white", Color = "black", Bold = true, FontSize = "20px", TextAlign = "center",
                Text = $"{selectedCount} / {(maxPersonalities == -1 ? "∞" : TguiFormat.JsNumber(maxPersonalities))}",
            }),
            new UiNode(UiKind.StackItem) { Key = "clear" }.With(new UiNode(UiKind.Button)
            {
                Color = "red", Icon = "trash", Disabled = selectedCount == 0,
                OnClick = () => c.Act("clear_personalities"),
            }));

        var grid = new UiNode(UiKind.Stack) { Key = "grid", Wrap = true };
        foreach (UiValue personality in filtered)
        {
            string path = personality.Str("path");
            grid.With(new UiNode(UiKind.StackItem) { Key = "personality:" + personality.Str("name"), Width = "32.9%" }.With(PersonalityButton(
                personality, selected.Contains(path), IsIncompatible(personality), IsDisabled(personality),
                () => c.Act("handle_personality", ("personality_type", path)))));
        }

        return new UiNode(UiKind.Section) { Key = "personalities", Fill = true }.With(new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "header", Height = "50px" }.With(header),
            new UiNode(UiKind.StackItem) { Key = "search" }.With(new UiNode(UiKind.Input)
            {
                Key = "personalitySearch", Tooltip = Tx.search.Text, Fluid = true, TextValue = searchQuery, OnInput = v => c.SetState("personalitySearch", v),
            }),
            new UiNode(UiKind.StackItem) { Key = "list", Grow = 1 }.With(new UiNode(UiKind.Section) { Key = "cards", Fill = true, Scrollable = true }.With(grid))));
    }

    // PersonalityButton: the personality's 180 px card, its name over its description and its good (green), bad (red) and neutral
    // (yellow) effects; getButtonColors colours its background and border by its state, and an invalid or disabled card says why in
    // its tooltip and takes no click (tg leaves its onClick undefined rather than disabling the button, so the colours stay).
    private static UiNode PersonalityButton(UiValue personality, bool selected, string invalid, bool disabled, Action onClick)
    {
        (string background, string border, string tooltip) = invalid != null
            ? ("rgba(64, 34, 34, 0.5)", "darkred", $"You cannot select this personality with {invalid}.")
            : disabled ? ("rgba(64, 64, 64, 0.5)", "#666666", Tx.you_are_at_the_maximum_number_of.Text)
            : selected ? ("rgba(34, 64, 34, 0.5)", "#008000", null) // the border's CSS green, not tgui's
            : ("rgba(34, 34, 34, 0.5)", "#444444", (string)null);
        bool isDisabled = disabled || invalid != null;

        var content = new UiNode(UiKind.Stack) { Vertical = true, Justify = "center" }.With(
            new UiNode(UiKind.StackItem) { Key = "name" }.With(new UiNode(UiKind.Box)
            {
                Text = personality.Str("name"), Bold = true, FontSize = "16px", TextAlign = "center", Wrap = true,
            }),
            new UiNode(UiKind.StackItem) { Key = "description" }.With(new UiNode(UiKind.Box) { Text = personality.Str("description"), Color = "#999999", Wrap = true }));
        void Effect(string key, string field, string color, string mark)
        {
            string text = personality.Str(field);
            if (!string.IsNullOrEmpty(text))
                content.With(new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Box) { Text = $"{mark} {text}", Color = color, Wrap = true }));
        }
        Effect("positive", "pos_gameplay_description", "green", "+");
        Effect("negative", "neg_gameplay_description", "red", "-");
        Effect("neutral", "neut_gameplay_description", "yellow", "±");

        return new UiNode(UiKind.Button)
        {
            Key = "card", Fluid = true, Height = "180px", Background = background, StrokeColor = border, Tooltip = tooltip, Padding = (2.4, 12, 12, 12), // p={1} pt={0.2}
            OnClick = isDisabled ? null : onClick,
        }.With(content);
    }

    // QuirkPage: the quirks sorted by value then name; the balance starts at minus the default balance and adds each selected quirk's
    // value. tg locks the lists for 200 ms after a click (withQuirkDebounce); the kit redraws a window only on new data or state, so
    // the lock could not lift on a timer: a click is sent at once and the server's answer redraws the lists.
    private static UiNode QuirkPage(TguiContext c)
    {
        UiValue serverData = c.Data.Get("constant_data");
        UiValue quirksData = serverData?.Get("quirks");
        if (quirksData == null)
            return null;
        double maxPositiveQuirks = quirksData.Num("max_positive_quirks", 0);
        bool pointsEnabled = quirksData.Truthy("points_enabled");
        UiValue quirkInfo = quirksData.Get("quirk_info");
        var blacklists = quirksData.Arr("quirk_blacklist").Select(b => b.Items.Select(i => i.AsStr()).ToList()).ToList();
        string searchQuery = c.UseState("quirkSearch", "");
        Func<UiValue, bool> quirkSearch = TguiFormat.CreateSearch<UiValue>(searchQuery, q => q.Str("name"));

        var quirks = (quirkInfo?.Fields ?? []).ToList();
        quirks.Sort((a, b) =>
        {
            double va = a.Value.Num("value", 0), vb = b.Value.Num("value", 0);
            return va == vb ? (string.CompareOrdinal(a.Value.Str("name"), b.Value.Str("name")) > 0 ? 1 : -1) : va.CompareTo(vb);
        });

        List<string> selectedQuirks = c.Data.Arr("selected_quirks").Select(v => v.AsStr()).ToList();
        double balance = -c.Data.Num("default_quirk_balance", 0);
        int positiveQuirks = 0;
        foreach (string selectedQuirkName in selectedQuirks)
        {
            UiValue selectedQuirk = quirkInfo?.Get(selectedQuirkName);
            if (selectedQuirk == null)
                continue;
            if (selectedQuirk.Num("value", 0) > 0)
                positiveQuirks += 1;
            balance += selectedQuirk.Num("value", 0);
        }
        List<string> speciesDisallowed = c.Data.Arr("species_disallowed_quirks").Select(v => v.AsStr()).ToList();

        string GetReasonToNotAdd(string quirkName)
        {
            UiValue quirk = quirkInfo.Get(quirkName);
            double value = quirk.Num("value", 0);
            if (value > 0)
            {
                if (maxPositiveQuirks != -1 && positiveQuirks >= maxPositiveQuirks)
                    return Tx.you_cant_have_any_more_positive_quirks.Text;
                if (pointsEnabled && balance + value > 0)
                    return Tx.you_need_a_negative_quirk_to_balance.Text;
            }
            string name = quirk.Str("name");
            var selectedQuirkNames = selectedQuirks.Select(k => quirkInfo.Get(k)?.Str("name")).ToList();
            foreach (List<string> blacklist in blacklists)
            {
                if (!blacklist.Contains(name))
                    continue;
                foreach (string incompatibleQuirk in blacklist)
                    if (incompatibleQuirk != name && selectedQuirkNames.Contains(incompatibleQuirk))
                        return $"This is incompatible with {incompatibleQuirk}!";
            }
            if (speciesDisallowed.Contains(name))
                return Tx.this_quirk_is_incompatible_with_your_sel.Text;
            return null;
        }

        string GetReasonToNotRemove(string quirkName)
            => pointsEnabled && balance - quirkInfo.Get(quirkName).Num("value", 0) > 0 ? Tx.you_need_to_remove_a_positive_quirk.Text : null;

        // the customization popups read the quirks' own preferences from the manually rendered features, with the main page's
        // randomization buttons while the body is random (getRandomization)
        UiValue prefs = c.Data.Get("character_preferences");
        string gender = prefs?.Get("misc")?.Str("gender", "male") ?? "male";
        bool randomToggle = c.UseState("randomToggle", false);
        bool randomBodyEnabled = (prefs?.Get("non_contextual")?.Get("random_body") is UiValue randomBody && randomBody.Number != RandomDisabled) || randomToggle;
        UiValue randomizable = serverData.Get("random")?.Get("randomizable");
        int? Randomization(string key) => randomBodyEnabled && randomizable != null && randomizable.Items.Any(i => i.Text == key)
            ? (int)(prefs?.Get("randomization")?.Num(key, RandomDisabled) ?? RandomDisabled) : null;
        UiValue manuallyRendered = prefs?.Get("manually_rendered_features");

        UiNode QuirkList(bool selected, IEnumerable<(string Key, UiValue Quirk, string FailTooltip)> entries, Action<string, UiValue> handleClick)
            => new UiNode(UiKind.Section) { Key = selected ? "current" : "available", Fill = true, Scrollable = true }.With(
                new UiNode(UiKind.Stack) { Vertical = true }.With(entries.Select(e => new UiNode(UiKind.StackItem) { Key = "quirk:" + e.Key }.With(
                    QuirkDisplay(c, e.Key, e.Quirk, e.FailTooltip, selected, handleClick, serverData, manuallyRendered, gender, Randomization)))));

        var available = quirks.Where(q => !selectedQuirks.Contains(q.Key) && quirkSearch(q.Value))
            .Select(q => (q.Key, q.Value, GetReasonToNotAdd(q.Key)));
        var current = quirks.Where(q => selectedQuirks.Contains(q.Key))
            .Select(q => (q.Key, q.Value, GetReasonToNotRemove(q.Key)));

        UiNode Header(string text) => new UiNode(UiKind.Box) { Text = text, FontSize = "1.3em" };
        UiNode StatDisplay(string text) => new UiNode(UiKind.Box) { Background = "#eeeeee" }.With(
            new UiNode(UiKind.Box) { Bold = true, Color = "black", FontSize = "1.2em", Text = text, TextAlign = "center" });
        UiNode Spacer(bool shown) => new UiNode(UiKind.Box) { Height = shown ? "34px" : "0px" };

        var left = new UiNode(UiKind.Stack) { Vertical = true, Fill = true, Align = "center" }.With(
            new UiNode(UiKind.StackItem) { Key = "positiveHeader" }.With(maxPositiveQuirks > 0 ? Header(Tx.positive_quirks.Text) : Spacer(pointsEnabled)),
            new UiNode(UiKind.StackItem) { Key = "positiveCount" }.With(maxPositiveQuirks > 0 ? StatDisplay($"{positiveQuirks} / {TguiFormat.JsNumber(maxPositiveQuirks)}") : Spacer(pointsEnabled)),
            new UiNode(UiKind.StackItem) { Key = "title" }.With(new UiNode(UiKind.Box) { Text = Tx.available_quirks.Text, Bold = true, FontSize = "1.6em" }),
            new UiNode(UiKind.StackItem) { Key = "search" }.With(new UiNode(UiKind.Input)
            {
                Key = "quirkSearch", Tooltip = Tx.search_quirks.Text, Width = "200px", TextValue = searchQuery, OnInput = v => c.SetState("quirkSearch", v),
            }),
            new UiNode(UiKind.StackItem) { Key = "list", Grow = 1 }.With(QuirkList(false, available, (quirkName, quirk) =>
            {
                if (GetReasonToNotAdd(quirkName) != null)
                    return;
                c.Act("give_quirk", ("quirk", quirk.Str("name")));
            })));

        var right = new UiNode(UiKind.Stack) { Vertical = true, Fill = true, Align = "center" }.With(
            new UiNode(UiKind.StackItem) { Key = "balanceHeader" }.With(pointsEnabled ? Header(Tx.quirk_balance.Text) : Spacer(maxPositiveQuirks > 0)),
            new UiNode(UiKind.StackItem) { Key = "balance" }.With(pointsEnabled ? StatDisplay(TguiFormat.JsNumber(balance)) : Spacer(maxPositiveQuirks > 0)),
            new UiNode(UiKind.StackItem) { Key = "title" }.With(new UiNode(UiKind.Box) { Text = Tx.current_quirks.Text, Bold = true, FontSize = "1.6em" }),
            new UiNode(UiKind.StackItem) { Key = "filler", Height = "24px" },
            new UiNode(UiKind.StackItem) { Key = "list", Grow = 1 }.With(QuirkList(true, current, (quirkName, quirk) =>
            {
                if (GetReasonToNotRemove(quirkName) != null)
                    return;
                c.Act("remove_quirk", ("quirk", quirk.Str("name")));
            })));

        return new UiNode(UiKind.Stack) { Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "availableColumn", Grow = 1 }.With(left),
            new UiNode(UiKind.StackItem) { Key = "exchange", Align = "center" }.With(new UiNode(UiKind.Icon) { Icon = "exchange-alt", Size = 1.5 }),
            new UiNode(UiKind.StackItem) { Key = "currentColumn", Grow = 1 }.With(right));
    }

    // QuirkDisplay: the quirk's card (its icon, its name and value on a band of its quality's colour, its description); a click gives or
    // removes it, and a quirk that can't be given or removed shows why in the card's tooltip. A selected customizable quirk has the
    // Customize cog; its click floats the PreferenceList under the cog (QuirkPopper: the kit's Floating on a click, the bottom-end placement).
    private static UiNode QuirkDisplay(TguiContext c, string quirkKey, UiValue quirk, string failTooltip, bool selected, Action<string, UiValue> handleClick,
        UiValue serverData, UiValue manuallyRendered, string gender, Func<string, int?> randomizations)
    {
        double value = quirk.Num("value", 0);
        string quality = value > 0 ? "green" : value < 0 ? "red" : "white";
        string icon = quirk.Str("icon");
        if (icon.StartsWith("fa-", StringComparison.Ordinal)) // FA_ICON_* names come as Font Awesome classes; the kit's are without the prefix
            icon = icon[3..];
        string expandedKey = "quirkCustomize:" + quirkKey;
        bool expanded = c.UseState(expandedKey, false);
        bool customizationExpanded = selected && expanded;
        List<string> options = quirk.Arr("customization_options").Select(i => i.AsStr()).ToList();
        bool hasExpandableCustomization = quirk.Truthy("customizable") && selected && options.Count > 0;

        var description = new UiNode(UiKind.Stack) { Vertical = true }.With(
            new UiNode(UiKind.StackItem) { Key = "band" }.With(new UiNode(UiKind.Box) { Background = quality }.With(new UiNode(UiKind.Stack) { Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "name", Grow = 1 }.With(new UiNode(UiKind.Box) { Text = quirk.Str("name"), Bold = true, Color = "black", FontSize = "1.2em" }),
                new UiNode(UiKind.StackItem) { Key = "value" }.With(new UiNode(UiKind.Box) { Text = TguiFormat.JsNumber(value), Bold = true, Color = "black", FontSize = "1.2em" })))),
            new UiNode(UiKind.StackItem) { Key = "description" }.With(new UiNode(UiKind.Box) { Text = quirk.Str("description"), Color = "black", Wrap = true }));
        // getCorrespondingPreferences: the quirk's options among the manually rendered features
        var corresponding = (manuallyRendered?.Fields ?? []).Where(f => options.Contains(f.Key)).ToList();
        if (quirk.Truthy("customizable") && selected)
        {
            var cog = new UiNode(UiKind.Button) { Icon = "cog", Tooltip = Tx.customize.Text, Selected = customizationExpanded };
            description.With(new UiNode(UiKind.StackItem) { Key = "customize", Align = "flex-end" }.With(!hasExpandableCustomization ? cog
                : new UiNode(UiKind.Floating)
                {
                    Key = "quirkPopper:" + quirkKey, ClickOpen = true, Open = customizationExpanded,
                    OnOpenChange = open => c.SetState(expandedKey, open),
                    // the box of tg's popper: black, at most 300 px wide
                    Content = () => new UiNode(UiKind.Box) { Key = "popup", Background = "black", Width = "300px" }.With(
                        PreferenceList(c, "customization:" + quirkKey, corresponding, serverData, gender, key => corresponding.Any(f => f.Key == key) ? randomizations(key) : null, scrollable: false)),
                }.With(cog)));
        }

        var card = new UiNode(UiKind.Button)
        {
            Key = "card", Fluid = true, Color = "white", Tooltip = failTooltip,
            OnClick = () =>
            {
                if (selected)
                    c.SetState(expandedKey, false);
                handleClick(quirkKey, quirk);
            },
        }.With(new UiNode(UiKind.Stack) { Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "icon", Width = "15%", Align = "center" }.With(new UiNode(UiKind.Icon) { Icon = icon, Color = "#333333", Size = 3 }),
            new UiNode(UiKind.StackItem) { Key = "text", Grow = 1 }.With(description)));
        return card;
    }

    // ---- SpeciesPage.tsx (gaps SP1) ----

    // FOOD_ICONS and FOOD_NAMES: the diet's foods (types.ts Food) with an icon and a name
    private static readonly Dictionary<string, (string Icon, string Name)> Foods = new(StringComparer.Ordinal)
    {
        ["BUGS"] = ("bug", Tx.bugs.Text),
        ["CLOTH"] = ("tshirt", Tx.clothing.Text),
        ["DAIRY"] = ("cheese", Tx.dairy.Text),
        ["FRIED"] = ("bacon", Tx.fried_food.Text),
        ["FRUIT"] = ("apple-alt", Tx.fruit.Text),
        ["GORE"] = ("skull", Tx.gore.Text),
        ["GRAIN"] = ("bread-slice", Tx.grain.Text),
        ["GROSS"] = ("trash", Tx.gross_food.Text),
        ["JUNKFOOD"] = ("pizza-slice", Tx.junk_food.Text),
        ["MEAT"] = ("hamburger", Tx.meat.Text),
        ["NUTS"] = ("seedling", Tx.nuts.Text),
        ["RAW"] = ("drumstick-bite", Tx.raw.Text),
        ["SEAFOOD"] = ("fish", Tx.seafood.Text),
        ["STONE"] = ("gem", Tx.rocks.Text),
        ["SUGAR"] = ("candy-cane", Tx.sugar.Text),
        ["TOXIC"] = ("biohazard", Tx.toxic_food.Text),
        ["VEGETABLES"] = ("carrot", Tx.vegetables.Text),
    };

    // IGNORE_UNLESS_LIKED: foods shown only among the liked
    private static readonly HashSet<string> IgnoreUnlessLiked = new(StringComparer.Ordinal) { "BUGS", "CLOTH", "GROSS", "TOXIC" };

    // SpeciesPageInner: Go Back, the species' 64 px buttons (the human first), and the chosen species' section (its name, its diet in
    // the title row, Description and Features), its preview, and its Lore
    private static UiNode SpeciesPage(TguiContext c)
    {
        UiValue speciesData = c.Data.Get("constant_data")?.Get("species");
        if (speciesData == null) // LoadingScreen
            return new UiNode(UiKind.NoticeBox) { Key = "loading", Text = Tx.loading.Text };
        UiValue icons = c.Data.Get("species_icons");
        string chosen = c.Data.Get("character_preferences")?.Get("misc")?.Str("species", null);

        // Humans are always the top of the list (tg swaps the human with the first entry)
        var species = speciesData.Fields.ToList();
        int humanIndex = species.FindIndex(s => s.Key == "human");
        if (humanIndex > 0)
            (species[0], species[humanIndex]) = (species[humanIndex], species[0]);

        var list = new UiNode(UiKind.Stack) { Key = "speciesList", Vertical = true };
        foreach (KeyValuePair<string, UiValue> entry in species)
        {
            string id = entry.Key;
            var button = new UiNode(UiKind.Button)
            {
                Key = "species:" + id, Selected = chosen == id, Tooltip = entry.Value.Str("name"), Width = "64px", Height = "64px",
                OnClick = () => c.Act("set_preference", ("preference", "species"), ("value", id)),
            };
            UiValue picture = icons?.Get(entry.Value.Str("icon", ""));
            if (picture != null && picture.Items.Count >= 2)
                button.With(new UiNode(UiKind.Box) { Key = "picture", DmIcon = picture.Items[0].AsStr(), DmIconState = picture.Items[1].AsStr(), Size = 2 });
            list.With(new UiNode(UiKind.StackItem) { Key = id }.With(button));
        }

        UiValue current = species.FirstOrDefault(s => s.Key == chosen).Value ?? species.FirstOrDefault().Value;
        var lore = new UiNode(UiKind.Box) { Key = "blockquote", Color = "label" };
        IReadOnlyList<UiValue> loreLines = current?.Get("lore")?.Items ?? [];
        for (int i = 0; i < loreLines.Count; i++)
            lore.With(new UiNode(UiKind.Box) { Key = "lore:" + i, Wrap = true, Text = loreLines[i].AsStr() + (i != loreLines.Count - 1 ? "\n\n" : "") });

        var details = new UiNode(UiKind.Stack) { Key = "details", Vertical = true }.With(
            new UiNode(UiKind.StackItem) { Key = "top" }.With(new UiNode(UiKind.Stack) { Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "about", Width = "70%" }.With(new UiNode(UiKind.Section)
                {
                    Key = "speciesSection", Title = current?.Str("name") ?? "",
                    // NOHUNGER species have no diet (diet = null), so we have nothing to show
                    Buttons = current?.Get("diet") is UiValue diet && diet.Kind != UiValueKind.Null ? Diet(diet) : null,
                }.With(
                    new UiNode(UiKind.Section) { Key = "description", Title = Tx.description.Text }.With(new UiNode(UiKind.Box) { Wrap = true, Text = current?.Str("desc") ?? "" }),
                    new UiNode(UiKind.Section) { Key = "features", Title = Tx.features.Text }.With(SpeciesPerks(current?.Get("perks"))))),
                new UiNode(UiKind.StackItem) { Key = "preview", Width = "30%" }.With(CharacterPreview(c, c.Data.Str("character_preview_view", null))))),
            new UiNode(UiKind.StackItem) { Key = "lore" }.With(new UiNode(UiKind.Section) { Key = "loreSection", Title = Tx.lore.Text }.With(lore)));

        return new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "back" }.With(new UiNode(UiKind.Button)
            {
                Icon = "arrow-left", Text = Tx.go_back.Text, OnClick = () => c.SetState("page", Tx.character.Text),
            }),
            new UiNode(UiKind.StackItem) { Key = "body", Grow = 1 }.With(new UiNode(UiKind.Stack) { Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "list" }.With(new UiNode(UiKind.Section) { Key = "listBox", Fill = true, Scrollable = true }.With(list)),
                new UiNode(UiKind.StackItem) { Key = "current", Grow = 1 }.With(details))));
    }

    // Diet: the liked, disliked and toxic foods (the last two without IGNORE_UNLESS_LIKED's), each a row of icons with a tooltip
    private static UiNode Diet(UiValue diet)
    {
        UiNode FoodList(string key, string icon, string name, string color, bool filter)
        {
            List<string> food = (diet.Get(key)?.Items ?? []).Select(f => f.AsStr()).Where(f => f != null && (!filter || !IgnoreUnlessLiked.Contains(f))).ToList();
            if (food.Count == 0)
                return null;
            UiNode Content() => new UiNode(UiKind.Box) { Key = "tip:" + key }.With(
                new UiNode(UiKind.Box) { Key = "head", Bold = true }.With(new UiNode(UiKind.Icon) { Icon = icon }, new UiNode(UiKind.Box) { Text = " " + name }),
                new UiNode(UiKind.Divider) { Key = "rule", Rule = true },
                new UiNode(UiKind.Box) { Key = "names", Text = string.Join(", ", food.Where(Foods.ContainsKey).Select(f => Foods[f].Name)) });
            var icons = new UiNode(UiKind.Stack) { Key = "icons" }.With(food.Where(Foods.ContainsKey).Select(f =>
                new UiNode(UiKind.StackItem) { Key = f }.With(new UiNode(UiKind.Icon) { Icon = Foods[f].Icon, Color = color, Size = 1.4 })));
            return new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Floating) { Key = "diet:" + key, Content = Content }.With(icons));
        }
        return new UiNode(UiKind.Stack) { Key = "diet" }.With(
            FoodList("liked_food", "heart", Tx.liked_food.Text, "pink", false),
            FoodList("disliked_food", "thumbs-down", Tx.disliked_food.Text, "red", true),
            FoodList("toxic_food", "biohazard", Tx.toxic_food.Text, "olive", true));
    }

    // SpeciesPerks: the positive perks (green) left, the neutral (grey) and the negative (red) right, each a 32 px icon with its tooltip
    private static UiNode SpeciesPerks(UiValue perks)
    {
        UiNode Perks(string key, string background) => new UiNode(UiKind.Stack) { Key = key }.With((perks?.Get(key)?.Items ?? []).Select(perk =>
        {
            UiNode Content() => new UiNode(UiKind.Box) { Key = "tip" }.With(
                new UiNode(UiKind.Box) { Key = "name", Bold = true, Text = perk.Str("name") },
                new UiNode(UiKind.Divider) { Key = "rule", Rule = true },
                new UiNode(UiKind.Box) { Key = "desc", Wrap = true, Text = perk.Str("description") });
            return new UiNode(UiKind.StackItem) { Key = perk.Str("name") }.With(new UiNode(UiKind.Floating) { Key = "perk:" + perk.Str("name"), Content = Content }.With(
                new UiNode(UiKind.Box) { Key = "perk", Background = background, Width = "32px", Height = "32px", TextAlign = "center" }.With(
                    new UiNode(UiKind.Icon) { Icon = perk.Str("ui_icon"), Size = 1.5 })));
        }));
        return new UiNode(UiKind.Stack) { Key = "perks", Fill = true, Justify = "space-between" }.With(
            new UiNode(UiKind.StackItem) { Key = "positive" }.With(Perks("positive", "green")),
            Perks("neutral", "grey"),
            Perks("negative", "red"));
    }

    private static string Capitalize(string text) => string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text[1..];

    // DeleteCharacterPopup.tsx: the modal that asks before remove_current_slot.
    // shortcut: no 3-second countdown on Delete (the kit redraws a window only on new data or state, so it could not tick); add one
    // when windows get a redraw timer.
    private static UiNode DeleteCharacterPopup(TguiContext c, string name)
    {
        void Close() => c.SetState("deleteCharacterPopupOpen", false);
        return new UiNode(UiKind.Modal) { Key = "deleteCharacter" }.With(new UiNode(UiKind.Stack) { Vertical = true, Align = "center" }.With(
            new UiNode(UiKind.StackItem) { Key = "wait" }.With(new UiNode(UiKind.Box) { Text = Tx.wait.Text, FontSize = "36px", TextAlign = "center" }),
            new UiNode(UiKind.StackItem) { Key = "text", Width = "300px" }.With(new UiNode(UiKind.Box)
            {
                Wrap = true, TextAlign = "center", Text = Loc.T(Tx.youre_about_to_delete_forever_are_you, name),
            }),
            new UiNode(UiKind.StackItem) { Key = "buttons" }.With(new UiNode(UiKind.Stack).With(
                new UiNode(UiKind.StackItem) { Key = "delete" }.With(new UiNode(UiKind.Button)
                {
                    Text = Tx.delete.Text, Color = "danger", Width = "80px",
                    OnClick = () => { c.Act("remove_current_slot"); Close(); },
                }),
                new UiNode(UiKind.StackItem) { Key = "keep" }.With(new UiNode(UiKind.Button) { Text = Tx.no_dont_delete.Text, OnClick = Close })))));
    }
}
