# Localization: the plan

The source of truth for the localization work. It records what the owner decided, the design that follows from
it, what already exists on the `localization` branch, and the order of the remaining work. Read it whole before
continuing the work. The research and the first design (English text as the key, gettext files, an own template
syntax) are in this file's history before 2026-12-23; they are replaced by what is written here.

## 1. What the owner decided

| When | Decision |
|---|---|
| 2026-10-05 (D17, D75) | English is the base language and Russian the second. The client localizes; the server sends keys and parameters. What players write stays as written. Cyrillic and Latin fonts from the start. |
| 2026-12-06 (D368) | In Russian the guidebook shows BandaStation's wiki, downloaded on the player's machine; nothing of it ships. |
| 2026-12-14 (D476) | Russian is offered from the first stage, labelled incomplete. SS220 is not contacted. Translations are reviewed through pull requests, no hosted translation site. The machinery takes any language: other people add languages later as data, without code changes. |
| 2026-12-14 | Text made by AI is marked in the data files (never in the game), so it can be told from human text and reviewed first. |
| 2026-12-14 (D477) | The Cyrillic pixel fonts copied from BandaStation stay, with their look and licence footing. |
| 2026-12-14 | Paused until the remaining tg code was ported; resumed 2026-12-23. |
| 2026-12-23 (D478) | **Text by key, as studios do it.** Code holds only keys. Every text, English included, lives in language files: English is a language like any other. A text is changed by editing a file and restarting, with no rebuild. Using a key that has no English text fails the build. |
| 2026-12-23 (D478) | The server never knows which language a client shows. It sends at most a message's key and its values; the client fills in the text. |
| 2026-12-23 (D479) | **The format is Project Fluent (`.ftl`) and the library is Linguini.** New dependencies are allowed for this. |
| 2026-12-23 (D480) | The English names and descriptions of types move into the `en` files too: the generated type code names an entry instead of holding the text. |
| 2026-12-23 (D481) | Admin and debug text is not translated: no drafts for the admin tools and the debug tools, and a missing translation there is not a gap. |
| 2026-12-23 | The work stays on the `localization` branch. The earlier solutions that this design replaces are removed there, not kept beside the new ones. |

## 2. Facts the design rests on

- **The text.** 31,271 `I18n.T` calls in 2,784 files of `src/Core/Tg`, none in generated code; 116 of them pass text
  made at run time (mostly `pick` over a list of literals). About 23,700 type names and 13,500 descriptions, written
  by the type generator as C# literals. About 7,000 interface strings in the client, 846 window files among them.
- **English must be tg's English, exactly.** The game logic stores, joins and compares these texts, and thousands
  of tests check them. English is rendered by `Dm.text` with BYOND's rules (`[]` arguments in order, `\the`, `\a`,
  `\s`, `\himself`). So an English text is plain text with arguments and those marks; Fluent's selectors and
  functions are for translations only.
- **BandaStation** (`../BandaStation`, a read-only sparse clone; AGPL-3.0 code, CC BY-SA 3.0 assets) is the one
  reusable human Russian translation of tg. It replaces English literals in place and keeps name declensions in
  `modular_bandastation/translations/public/ru_names/*.toml`. Imported so far: 4,224 messages, 1,103 descriptions,
  5,432 names. Its wiki has no licence and is never shipped (D368).
- **Linguini, tried on 2026-12-23** (0.11.0, MIT or Apache-2.0, no outside dependencies, used by Space Station 14's
  engine): custom functions work (a case function, a gender function); message attributes work (a name with its
  case forms as attributes); formatting one message costs about 3 µs, so the client caches what it draws
  repeatedly; 60,000 messages load in about 320 ms and hold about 67 MB, so a language is loaded by parts when that
  proves too much; **its plural rules come from the runtime's culture data and fail under
  `InvariantGlobalization`**, which every project but the Godot client sets.
- **No format declines a name that arrives at run time.** Space Station 14's Russian shows such names in the
  nominative. Ours gives the name its case through a function backed by a table of forms.
- Protocol: main is at 124; the keyed line on the branch is version 125 and needs a release when it lands.
- Until 4.3 the client still holds its Russian by the English text (the `.po` files): it finds a key's English
  through `TextKey.All` and looks the translation up by that (`Loc.ByKey`, marked as a shortcut).

## 3. The design

### 3.1 Keys

- A message's key is `<group>/<name>`. The group is the code file the message belongs to, as its path under
  `src/Core/Tg` (`game/objects/items/tools/crowbar`); the name is a short slug of the text
  (`you-start-prying-with`). The client's own texts live under `client/`, by their path under `godot/scripts`.
- A key never changes once given. The English text behind it changes freely.
- A type's name and description are keyed by the type that declares them: `/obj/item/crowbar` has the entries
  `obj-item-crowbar` (the name) and `obj-item-crowbar--desc` (the description). A type path holds no `-`, so the
  entry's name gives the path back, and `--desc` can be no type. The file an entry is in (`types/obj.item.ftl`,
  named after the generated code file of the type) is storage only: the type tool moves an entry when a type
  moves to another file, in every language.

### 3.2 Files

`locale/<code>/` at the repository root, shared by the server and the client, one `.ftl` file per group, mirroring
the code tree. Small files keep the edits of different sessions apart and put a file's texts in one place.

```ftl
# locale/en/game/objects/items/tools/crowbar.ftl
you-start-prying-with = You start prying { $a1 } with { $a2 }...

# locale/ru/game/objects/items/tools/crowbar.ftl
you-start-prying-with = Вы начинаете вскрывать { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }...

# locale/en/types/obj.item.ftl
obj-item-crowbar = pocket crowbar
obj-item-crowbar--desc = A small crowbar. This handy tool is useful for lots of things...

# locale/ru/types/obj.item.ftl
# machine draft
obj-item-crowbar = карманный лом
    .gen = карманного лома
    .dat = карманному лому
    .acc = карманный лом
    .ins = карманным ломом
    .pre = карманном ломе
    .gender = male
obj-item-crowbar--desc = Небольшой лом...
```

- A name's entry gives the nominative as its value and the other cases and the gender as attributes; English
  names have no attributes. The description is an entry of its own, so its state comment (draft, imported,
  needs review) is its own too.
- A name or a description that hand-written code sets is an entry of that code file's group, as any message. A name's entry
  may have forms and a gender there too, with the values in them (`frozen = мёрзлый { $a1 }`, `.gen = мёрзлого
  { CASE($a1, "gen") }`).
- `locale/en/misc/names.ftl` holds names that no key gives (a variable, data) but a language has forms for; the client finds
  them by their English text.
- **The word files**: `misc/pronouns`, `misc/zones`, `misc/verbs`, `misc/jobs`, `misc/says`, `misc/channels`, `misc/phrases`, `misc/things` (a plant, a single piece of a stack) and `misc/tastes` hold the small words code
  passes into sentences (a pronoun, a body zone, an attack verb, a job's title and its superiors, a say verb, a radio channel, a phrase of the types' data such as how a wound happens). Their entries have forms and a gender as names have. A translation asks for
  them with a function (3.5); they never translate a whole text, but for a job's title, a plant and a piece of a stack where a control or a label of the interface shows it.
- `misc/speech` holds whole lines that mobs without a player say and the emotes they do ("Woof!"), which the core finds by their English
  (`mob_line`) and never for a player's mob; `misc/messages` holds messages of the types' data that are sent whole, which the client finds by their English.
- `misc/descriptions` holds texts of the types' data that windows, examine boxes and papers show whole, `misc/strings` the lines of tg's `strings/` folder that a player
  reads whole, `misc/server` the server's own messages to players.
- `misc/emote_messages` holds the emotes' texts ("laughs.", "points at { $a1 }."), whole texts that the core finds by their English in the
  types' data (`misc/emotes` holds the emotes' names).

- Arguments are `$a1`, `$a2`, ... in the order the code passes them. An English text may use them in any order.
- `language.toml` in a language's folder keeps what is not text: the language's own name, its genders, its keyboard
  layout, the words it drops.
- A translation's state is a comment above the entry: `# machine draft` (AI text nobody reviewed), `# needs review`
  with the old English when the English changed after it was translated, `# BandaStation: <file>` for imported
  human text.

### 3.3 In the code

```csharp
using Tx = Anomaly.Core.Tg.Texts.game_objects_items_tools_crowbar;
...
to_chat(user, span_notice(I18n.T(Tx.you_start_prying_with, this, I)));
```

- `Tx.<name>` is a `TextKey` made at compile time by a source generator from the `en` files; nothing generated is
  committed. A key that is not in `en` does not compile.
- A `TextKey` holds the key's id and its 64-bit hash and remembers its English text after the first use, so
  `I18n.T` costs a field read.
- The English table is read once per process from `locale/en` (beside the executable, or up the tree in a
  development checkout); a copy embedded at build is used when the folder is absent, so a missing folder breaks
  neither a test run nor a server. A key whose text is missing from the files at run time shows its id and logs
  once.
- `I18n.Kept(Tx.<name>, args...)` is the same for a text that something keeps: an atom's name or description made with values.
  Its record lasts as long as the string does (3.4).
- `I18n.LeftOf(made, left)` gives what string work left of a kept name ("crowbar" of "frozen crowbar") the record it had inside it.
- `I18n.Replaced(text, mark, value)` is `replacetext` for a kept text: the mark ("%TARGETNAME%") is replaced in its values too. `LeftOf` also keeps the
  record of a text that only got a capital or lost the white space around it.
- `strings_line(line, marks, value)` gives a line of tg's `strings/` folder the key of its entry in `misc/speech` or `misc/strings`, with what is put in for
  each mark (`@pick(rivals)`) as its values. `pick_list` and `pick_list_replacements` go through it.
- `text_of_pieces(separator, pieces...)` is a text put together over several statements (a report, a form, a sale's lines), kept with the pieces as its values. A client
  translates each piece: by its record, else by its English, also the parts between its tags. Its key (`joined`) needs no translation. What a player wrote goes in as `Verbatim`.
- `I18n.Verbatim(text)` marks a string as what a player wrote, and `I18n.As(text, key, args...)` one as the text of a key whose English
  code changed before showing it (an emote's "their").
- `I18n.T(string, ...)` stays only for text that has no key yet (text held in data and passed on); the tool lists
  such calls. A text made that way is never recorded for the wire.
- An English text is read by Linguini's parser (`TextGroup.Parse`) into a `Dm.text` template: `{ $a1 }` becomes
  `[]`, quoted text (`{" "}`, `{"{"}`, `{"\u000A"}`) its characters. A selector, a function or a reference in an
  English text is an error: the entry is skipped and reported.
- The server's package carries `locale/en` beside the program (`tools/build-server.sh`).

### 3.4 On the wire

A keyed line (`KeyedText`, protocol 125) names each recognised part of a chat line or balloon alert by the hash of
its key and gives the argument values: a name with the atom's gender and, when the name is its type's own, the
type; a number; a text with its own key; raw text; what a player wrote, which nothing looks up. The server sends this only to clients
that asked for it (one flag per session that says nothing about the language) and records what it needs only while
such a client is connected.

**A name set by code** is known by the string itself (`I18n.OfString`), not by its value: the text of a key without
arguments is one string for the whole process, and a text of `I18n.Kept` has its record in a weak table for as long as anything
holds the string. Both work whether the world records or not, since a thing is named long before a client asks. An atom's
name and a string passed as an argument are looked up so first. A player's text that reads the same is another string and has no
record. A copy made by string work (`"[]"` of a name, `replacetext`) loses the record.

A window's update carries the records of the made texts in its data beside the data, each once while the window is open (`UiWindowMessage.Texts`, protocol.md section 129).

A line above a head (`RunechatMessage.Record`) carries the record of its text when its words are the game's.

The answer to a hover carries the record of the name at the crosshair (`ContextHintsMessage.NameRecord`) and of the labels of what a click
would do (`LabelRecords`), for the same clients.

A name the client draws with no hover (a mob's tag, an item lying near, in a hand or in a storage, the thing a progress bar hangs on) is sent
in English as before, and the record of a name made with values goes beside it once, by the thing's id (`EntityNames`), and again when
the name changes. Snapshots and deltas are the same for every client.

### 3.5 On the client

- One `FluentBundle` per group of keys with the functions `CASE(arg, form)`, `GENDER(arg)`, `WORD(arg)`,
  `CAPITALIZE(text)`. A name's forms and gender are the attributes of its entry; a name with no entry is shown as it is in
  every form.
- An argument that is plain text (`Raw`) is shown as it is. `CASE`, `GENDER` and `WORD` look it up in the word files by its
  English, exactly or with its capital dropped ("He" finds `he`, and the answer gets the capital back). A word with no entry
  stays as it is, with the argument's own gender or "other". So the translation decides that an argument is a word: a
  player's text equal to "he" or "chest" stays as written where the sentence shows it bare.
- A selector over an argument goes by its English, also when the argument is a text with its own key that is shown
  translated (`{ $a1 -> [open] ... }`). `CASE` and `GENDER` of such a text read the attributes of its own entry.
- A keyed part is rendered by the language's message; a language that lacks the message shows English.
- The interface is translated through Godot's translation server as now, until its own step (4.4) gives its
  strings keys.
- A thing's name goes to drawing code through `Loc.NameOf(replica, id, english)`: rendered from the record the server sent for that thing,
  else the English, which is looked up by its text as before.
- Text that arrives with no key (labels and names in window data, an action button's name) is still found by its English text.
- A text of window data that the game made with values is found by its English too, in a table of records that came with the window (`Loc.Learn`), before the
  entries: alone, in a joined label, as a value of a client's text, in a search box, and on papers and pages (`Loc.TextOf`, `Loc.Page`).
- An amount with its unit ("10u", "293.15 K") is a text with a number (`client/Shared/Locale/Loc`). A list that the client sorts goes by the shown text (`Loc.Order`).

### 3.6 The tool (`tools/Anomaly.Tools.Locale`)

| Command | What it does |
|---|---|
| `assign-keys` | Gives every `I18n.T("English", ...)` a key, writes its text into `en`, rewrites the call. The one-time rewrite, and the step after new code is written. Same text in one file shares a key. |
| `unkeyed` | Lists the messages that a call shows to a player with no key (`build/locale/unkeyed.txt`: the place, the call, why it cannot take one, the code): a bare literal or a `Dm.text` in the shown argument of `to_chat`, `visible_message`, `say` and the like, a window's question and title, an examine list, or a variable that goes whole into one of them. Admin and debug code is left out. `--wrap` writes `I18n.T` around those whose text stays the same for certain; then run `assign-keys`. A step after new code is ported. |
| `update` | Brings every language up to `en`: new keys listed as missing, a changed English text marks its translation `needs review` and keeps it, a removed key's translation is moved to an `obsolete` file, never deleted silently. |
| `stats`, `check` | Coverage by human text, machine drafts and missing; broken entries (unknown arguments, HTML tags or `%TOKENS` that differ, mixed scripts, a term outside the glossary). `check` also runs in the test suite. |
| `draft-export`, `draft-apply` | Lists for drafting and their return, marked as machine drafts. `--keys FILE` lists chosen keys with the Russian they have and their call sites; `--replace` puts an answer over a translation that is there. `--name` names the lists. |
| `words` | Adds to `misc/verbs`, `misc/zones`, `misc/jobs`, `misc/says`, `misc/channels`, `misc/phrases` and `misc/emote_messages` the attack verbs (those of a touch and a push too), zone names, job titles, say verbs, radio channels, wounds' phrases and emote texts of the types' data that they lack, to `misc/speech` the lines and emotes of animals, robots and traders, to `misc/messages` the messages of the types' data that are sent whole (moods, quirks, mutations, brain traumas, reactions), and to `misc/labels` the values windows show that no entry has (programs, research nodes, circuit components and their ports, crate groups, accesses, design categories, wires, a vending machine's shelves and advertisements, the choices of a question), to `misc/descriptions`, `misc/names`, `misc/things` and `misc/tastes` the other texts of the types' data, and to `misc/strings` and `misc/speech` the whole lines of `../tgstation/strings`: run after the types are generated anew. |
| `pieces` | Lists the messages whose call passes a bare English word (`build/locale/pieces.txt`), for `draft-export --keys`. |
| `wiki-pages` | Asks the wiki of `--lang`'s `guidebook.toml` what it calls the guidebook's pages and writes their titles there. The only command that uses the network. |
| `import-banda` | BandaStation's text, by key. |

### 3.7 What is removed from the branch

`PoFile`, `NamesFile`, `PluralRule`, `LocaleTemplate` and the bracket syntax; the templates folder and the `.po`
and `names.toml` files after their content is converted; hashing a template's English text for the wire; the
interface string collector's guesses once the interface has keys.

## 4. Order of work

Estimates are working time with builds and test runs.

| # | Step | Estimate |
|---|---|---|
| 4.1 | The branch on main again: rebased, protocol 125, building, its tests green | done 2026-12-23 unless the notes below say otherwise |
| 4.2 | **Messages by key.** `TextKey`, the source generator, the English table, `assign-keys` run over the core, the wire by key hash, the porting rules (`translation-rules.md` 5.3) and Appendix C updated | done 2026-12-23: 31,281 calls in 2,781 files name 28,909 keys; 69 calls pass text held in data (a type's var, a list built elsewhere) and keep the text form until 4.5 |
| 4.3 | **Fluent.** Linguini in the client and the tool; `.ftl` reading and writing; the functions; the existing Russian converted (messages, names with forms, descriptions, the interface drafts); the old readers removed; the translators' guide rewritten | 12-16 hours |
| 4.4 | **Interface by key**: the client's own strings and the window files (design in "4.4 in parts") | 2-4 days |
| 4.5 | **Content and gaps**: examine boxes (sentences arrive as one block and miss their messages), descriptions (about 12,400 to draft), names set at run time, tooltips, runechat, the Russian guidebook (D368) | 3-4 days |
| 4.6 | **Before merging to main**: the full suites with MetaStation, a played round in Russian with the untranslated text collected, the server's cost measured over a round, the release for protocol 125 | 1 day |

After 4.3 the game is playable in Russian by key, and the owner judges the approach before 4.4.

### 4.3 in parts

The design choices below were made when the step began (2026-12-23); the facts marked "to measure" decide between
the alternatives named.

1. **Messages.** A one-off `convert-po` in the tool writes `locale/ru/<group>.ftl` from `messages.po`: each key of
   `en` takes the translation its English text has in the `.po` file, the bracket syntax rewritten as Fluent
   (`[1:acc]` as `{ CASE($a1, "acc") }`, a gender choice as a selector over `GENDER($a1)`, a number choice as a
   plural selector), the `# machine draft` and BandaStation comments kept. Translations whose English no key has
   any more go to a file outside the game (`build/locale`), for reference.
2. **Bundles.** A message's name is unique only inside its group, and a Fluent bundle has one name space, so the
   client keeps one bundle per group, made when a key of the group is first shown. Measured: a bundle with its
   functions costs about 21 µs and 4 KB, so even every group at once is about 60 ms and 10 MB. The client finds a
   key's group and name from the hash through `TextKey.All`.
3. **Arguments.** A name goes into Fluent as a value of our own type that carries the English name, the gender and
   later the type, so `CASE` and `GENDER` read them and a bare `{ $a1 }` shows the name's plain form.
4. **Plural rules without culture data.** A `CultureInfo` subclass that answers the language's code as its `Name`
   and `TwoLetterISOLanguageName` makes Linguini use its own rule table under `InvariantGlobalization` (tried:
   1 монету, 2 монеты, 5 монет, 21 монету, 11 монет). So the plural rules need no system language data, in the
   tests, the tool and exported clients alike; the risk of section 6 is closed.
5. **Names and descriptions** move to Fluent entries keyed by type, forms as attributes, their English included
   (D480). The design, fixed before the work (2026-12-23), from a count of the generated code: 25,678 names and
   14,062 descriptions of 26,315 types in 154 files; 2,016 names carry `\improper` or `\proper`; no value has an
   embedded expression.
   - **5a, English out of the generated code.** The type tool writes `locale/en/types/<generated file>.ftl` and
     emits `name = Tt.obj_item_crowbar.Text;` (a constructor assignment or a field initializer alike) where it
     emitted a literal; `null` stays `null`. An entry's text is the `Dm.text` template of the value (tg's marks as
     `\improper`, a literal bracket as `\[`), and `TextKey.Text` is its rendering, made once. The tool **keeps an
     entry that exists**: the English is edited in the file by hand and a regeneration must not undo it; it adds
     the entries of new types, moves an entry whose type changed file, and removes the entries of types that are
     gone. `--check` compares the entries' names, not their text. The table behind `Dm.initial(Type, ...)`
     (`TypeConstants.g.cs`) holds a mark instead of a name's or a description's text and reads the same key, so
     both ways of asking give the edited text. The tool checks itself: every value it writes reads back, through
     the parser and `Dm.text`, as the string the code held before.
   - **5b, Russian by type.** A one-off conversion writes `locale/ru/types/*.ftl` from `names.toml` (each type's
     entry takes the forms its English name has there; 25,242 of the 25,589 named types have one) and from
     `descriptions.po` (1,103 human texts); the names no type has go to `misc/names.ftl`. The client finds a name
     it holds only as English text (name tags, tooltips, a name inside a message) through its index of the
     argument-free keys by English text, the types' keys first; `CASE` and `GENDER` read the entry's attributes.
     Then `NamesFile`, `PluralRule`, `LocaleTemplate`, `Loc.F`, `names.toml`, `descriptions.po`, their templates
     and the tool's commands for them go.
   - **5c, the type on the wire.** A name argument carries the hash of its type's name key when the atom's name
     is still its type's own, so two types with one English name can be told apart by a translation (1,534
     English names are shared). Until a language makes them differ this changes nothing a player sees.
   - **Known limits.** About 480 names and descriptions that hand-written constructors set, and every name set
     at run time, keep their text in code until step 4.5. Game code compares some names (`name != "start"`), so
     an edit to an English name can change behaviour with no build error; the guide says so. When the tg
     snapshot moves, an entry that exists keeps our English even if tg changed its own.
   - **Done (2026-12-23).** 39,740 English entries in 154 files of `locale/en/types`; the generated code and the
     table behind `Dm.initial` read them. Of the 25,678 type names 6,054 have human Russian, 19,203 a machine
     draft and 421 none; of the 14,062 descriptions 1,141 have human Russian and the rest none. Every entry of
     `names.toml` was placed; the 749 human names no type's lookup used are in `misc/names`. The old and the new
     lookup were compared for every type name in every form (5 differences, each a name that had no Russian and
     now takes that of a message with the same English). Two human descriptions that match no type (void
     walker, heretic crack) were left out; they are in the history with `descriptions.po`.
   - **What it costs.** No string limit of the compiler is near (9.05 MB of 16.8). Constructing 4,000 item types
     in a fresh process took about 2.5 s against 2.3 s. The client's table of keys and its index by English text
     are built when a language other than English is set: about 0.3 s with the files in the disk cache, up to
     1.4 s without, about 39 MB. Finding every class of the assembly for that table took 5.5 s, so the key
     generator now lists its classes (`TextKeyClasses`). The server's table from a type to its name key takes
     about 12 ms to build; a lookup is about 0.1 µs.
   - **Text with no key is matched more narrowly than before.** A name inside a message is looked for among
     names only, and only names match in any capitals; a description or a message matches exactly, or with its
     first letter's capital dropped. A capitalised name whose Russian came from its lower-case namesake carries
     the capital in its entry (344 entries).
   - **Seen in the game (a Russian client on a server of the branch, the showroom map, 2026-12-23).** The held
     item's name, the name at the crosshair, the name and the description in the examine box and a name inside
     a message in its case form ("Вы кладёте отвёртку ... в рюкзак") show in Russian; an English client shows
     the English read from the files. Left for step 4.5, all seen in that run: the fixed parts of the examine box
     ("That's ...", "It is a ... item made of ...") and the attack line stay English; a word of English passed
     as an argument stays English inside a Russian sentence ("in" in the storage line); the join greeting, the
     arrival announcement, the hints beside the held item ("Drop", "Equip") and "Edit actions" stay English.
   - **Found on the way, open.** A hand-written class that sets the same English as its ancestor carries the
     ancestor's key. Nothing flags a stray `[` or `{ $a1 }` typed into a type's text. A comment in a types file
     that is not directly above an entry is lost at the next regeneration.
   Parts 1 to 4 are done (2026-12-23): 25,359 of the 28,909 keys have Russian text in 2,575 files (5,778 human,
   19,581 machine drafts); the converter compared 41,044 renderings of the old and the new form with no difference
   and was then removed with `messages.po`. One known limit: a count that reaches a plural choice as text, not as
   a number, takes the "few" form. A message that takes no argument is also found by its English text
   (`Loc.Plain`), for text that arrives with no key.
   The tool's `update` (against a git ref), `stats`, `check` and the drafts handle the messages by key; a core
   test (`LanguageFilesTests`) fails when a translation file is not valid Fluent or names a key English lacks.
   28 imported entries were removed: the import by English text had given every key whose English is only
   arguments the words of one of them. Other short English texts shared by many keys ("on", "open", "s") may carry
   a translation meant for another place; by key they can now be corrected one at a time.
   Seen in the game (a Russian client on a server built from the branch, 2026-12-23): messages sent after the join
   show in Russian. The text shown at the join stays English: it is made before the client's request for records
   arrives, and it comes as one block (step 4.5).
   Still to do in this step: `import-banda` for messages by key (the import already made is converted; the
   conversion of its bracket syntax is in the history, commit 0a3f6c032; the command says it awaits this and does nothing), and the guide.
6. **The interface drafts stay in `ui.po` until 4.4**: a Fluent entry needs an id, and the interface strings get
   theirs in that step. So the `.po` reader, `ui.po`, `extra.po` (143 emote names) and `ui.pot` are removed in 4.4,
   not here; everything else of the first design (`NamesFile`, `PluralRule`, `LocaleTemplate`, the names and
   descriptions templates) is gone.

### 4.4 in parts

The owner approved the approach after 4.3 (2026-12-23). The design below was fixed before the work, from a count of
the client's code (`godot/scripts`, the editor and the dev tools left out, as before).

**What is there.** About 7,660 distinct interface strings in about 600 files, 6,000 of them in the 425 ported tg
windows (`Shared/Tgui/Interfaces`, hand-written C# that builds a tree of nodes with `Text`, `Label`, `Tooltip`,
`Title`). The English literal is what flows through the program: Godot's translation server looks every control's
text up by its English when it is shown (`LocaleTranslation` -> `Loc.Find`), which is also what lets the language
change while the client runs. The same properties carry text that comes from the server. About 500 test
assertions compare a node's text with English; about 120 values are both shown and compared in code (a tab's
label is its state, a dropdown answers with its label). About 880 texts are joined from pieces with `+` and about
120 are interpolated; those reach no translation today. 296 calls already mark a text with `I18n.T("English")`.

**The design.**
1. **Code names a key; the English still flows.** A literal that is shown becomes `Tx.<key>.Text`, the English
   read from `locale/en/client/<code file's path under godot/scripts>.ftl`; the namespace of the client's keys is
   `Anomaly.Client.Texts`. Nothing else changes for such a text: it is found for the client's language by its
   English, as now, through the index of argument-free keys, the client's keys first. So the tests, the
   comparisons, the dropdowns, the text from the server and the live language switch keep working, and two keys
   with one English text share a translation in this channel (as they did in `ui.po`).
2. **A text with values is one key with arguments**: `"Only " + n + " credit" + PluralS(n)` and
   `$"Drop pod to {area} in {n}s"` become `Loc.T(Tx.<key>, n, PluralS(n))`, rendered in the client's language by
   the Fluent message, in English by plain substitution that gives exactly the string the code made before. A
   number stays a number, so a translation can choose a plural form by it. Such a text follows a language switch
   when its control is next built, not at once.
3. **A tool does the rewrite** (`assign-keys --client`, on the C# syntax tree): a literal that reads as words is
   keyed unless its place says it is not shown (a comparison, a pattern, a `case`, a constant, a default value, a
   dictionary key, the name of an action or of a data field, a property that is not text, a log or an error);
   joined and interpolated texts are keyed only where they are the value of a text property or of a known display
   call. A value compared with `==` in the file where it is also shown names the same key on both sides. The tool
   checks that every entry it writes reads back as the literal it replaced, and lists what it left.
4. **Russian**: each key takes the draft its English has in `ui.po`; the texts with arguments are new and have
   none. Emote names (`extra.po`) become entries of `misc/emotes`.
5. **Removed after that**: `ui.po`, `extra.po`, `ui.pot`, `PoFile`, the `.po` half of `LocaleData`, the string
   collector and the tool's commands for `.po` files. The connect screen's texts in its scene file are set from
   code.

**Known limits, for step 4.5.** A value that is shown and also matched in a pattern (`is "A" or "B"`, a switch
arm) keeps a literal there, so editing its English in the file breaks the match: the tool lists these. Constants
that hold display text keep their literal. The server's own texts to players (about 70, most of them refusals
shown before a round) get keys under `server/`. Drawn text that never passes the lookup (dock tab titles, the
minimap's names, the stats corner) is routed through it one place at a time.

**Done (2026-12-23).** 508 client files name 8,475 keys in `locale/en/client` (8,135 plain literals, 659 joined or
interpolated texts, 277 earlier marks and 48 compared values at the rewrite); a second run of the tool changes
nothing. 7,057 keys have a Russian machine draft from `ui.po` (it never held human text); 779 plain keys and 639
texts with arguments have none. The 143 emote names are `misc/emotes`. `ui.po`, `extra.po`, the templates folder,
`PoFile`, the `.po` half of `LocaleData`, the string collector, `extract` and the old import are removed; the
interface is found by its keys' English only. The old and the new lookup were compared over the 6,758 translated
strings of the two `.po` files: 6,050 the same, 58 differ and 650 find nothing, nearly all of them pieces of
texts that are now one message, ids and text of places the rewrite skips.

**Found on the way.**
- **`misc/labels`** (227 entries, machine drafts): whole labels that reach the screen but have no key in the
  client, so their Russian would have gone with `ui.po`: values the server sends that the client holds only as
  a copy ("Incarcerated", "Restore Hull"), constants, the connection refusals. Found by English, ranked after
  the client's keys. Their English is in two places: when the code's or the server's text changes, the Russian
  is silently lost. Each gets a real key in step 4.5.
- **Editing an English label is not safe everywhere.** Some shown labels are also sent to the server or matched
  against its data (spawn panel locations, crafting categories, the deathmatch lobby's actions) and the settings
  pages are named by their titles; the tool cannot see all of these. The guide warns of it.
- The tool left 3,064 literals (`build/locale/client-left.txt` when it runs): 1,397 values of properties that are
  not text, 432 arguments of id-taking or log calls, 320 dictionary keys, 323 joined texts whose place it could
  not tell (loading and connect progress lines, orbit tooltips, guidebook status lines among them), 196 single
  lower-case words, 140 patterns, 87 constants, the rest comparisons and errors.
- `Loc.T` takes a string that is exactly a number for a number, since windows pass numbers as text and plural
  choices need them.
- An argument that is a piece of English (`PluralS`, "en"/"dis" before "abled") needs care in a translation.
- A new language is started by hand: `language.toml` and the files; the tool's `update` creates nothing for it.
- The import of BandaStation's text is to be written anew by key; its old code is in the history.

**Seen in the game (scripted clients on a server of the branch, the showroom map, 2026-12-23).** In English the
HUD, the Esc menu, the settings and a vending machine's window read as before, with no key or `{ $a1 }` showing;
in Russian the same places are Russian for most labels; "Ping 0 ms | 60 FPS" shows as "Пинг 0 мс | 60 FPS"; an
English label edited in its file shows changed at the next start with no build; choosing Russian in the settings
turns the open interface Russian at once. A text with values whose sentence has no translation yet keeps the
English frame and shows its values in the language ("▸ " and a page's translated title). Left, for step 4.5: a
header made of a sentence with values stays as it was built when the language is switched, until it is built
again; a unit joined after a number ("75 deg") and two sentences joined into one tip stay English though each
piece has a translation; "Edit actions", the round information of the Esc menu and the cursor-mode line have no
Russian yet.

### 4.5 in parts

**Done (2026-12-23): the join lines and the examine box arrive by key.**
- The client says at the join that it shows another language (`Hello.Localized`), so the server records texts
  before it makes any for that player; the choice survives a round restart and a reconnect, and the `Language`
  action covers only a change made later. The job greeting, the welcome lines, the lobby prompt and the arrival
  line got keys (the arrival line is a template an admin can edit: its key applies while the text is tg's own).
- The examine box: the title ("That's ..."), the size and material line and about 110 other lines of examine
  procs that were joined by hand now go through `I18n.T` (172 new English keys, tg's English unchanged). A block
  is split at `<br>`, at line feeds and after a legend before its parts are looked for, and the parts inside an
  argument that holds tags are translated too. A mob's own type name is recorded (`I18n.NoteName`).
- A client bug that `main` has too: the description ran on from the name with no break ("a health analyzer.A
  hand-held ..."), because a legend was not treated as a block. Fixed.
- Still open from this part: the 172 new keys have no Russian (by a count, 522 of the 3,629 keys used in examine
  procs have none); tooltip text inside chat, job titles and supervisors in the greeting, the department head
  announcement and single words passed as arguments ("open"/"closed") arrive in English; a material's name is
  found by its English and shown undeclined ("из железо"); health scanner lines whose text ends in `<br>` are not
  recognised inside a block. Short words such as "item" or "huge" are now recorded, which widens the weakness of
  section 5: a player's text equal to one, passed as a message's argument, could be translated.

**Done (2026-12-23): drafts for the interface and the messages.** The owner's order: the interface texts and the
messages first, the rest (12,921 descriptions, 421 names) after. 5,088 keys without Russian were listed (the
draft export now chooses groups: `--only`, `--skip`), drafted by helpers from the call sites, and 4,723 applied as
machine drafts; about 320 were left out as admin or debug text (D481) or because the answer equals the English
(key names), 40 were rejected by the tool (tags or tokens that differ). `check` is clean. State: 13,827 human,
50,796 machine drafts, 13,788 missing of 78,411 keys.

What the drafting turned up, for the rest of this step:
- **English pieces passed as values.** Many messages get a pronoun (`p_their`, `%PRONOUN_...`), "is/are", a
  plural "s", a verb ("rips/tears/shreds"), a body zone, "on/off", a direction or a phrase (" and ready to strike
  out") as an argument. The drafts take the gender from the name the pronoun refers to, choose by the English
  value with a selector, or drop the value; where none of that works the value shows in English inside the
  Russian sentence, and about twenty sentences were skipped (`"n't "` or `" "` as a value cannot be matched by a
  selector). These need a key for the value, or one sentence per case, in code.
- `GENDER()` of an argument that is a pronoun's text answers "other", so the older selectors over such an
  argument (glass, wrench, defib) always take their default line.
- **Six English texts had a tab and "he" where `\the` was meant** (the mark was written unescaped in the code);
  corrected in the language files. `main` has it in its code.
- To compare with tg before touching: two messages of a cult item that look swapped between the user's and the
  others' line (`cult_items`), "seconds" given twice in one line, the supermatter passed as both values of one
  message, a literal `[src]` in a text, a keyring's portal message.
- Older drafts that read wrong where they are used: `defib_grasp` ("одну из рукруки"), the fragments `screws`
  and `cut` (grille, wall support), `on`/`off` of the pirate shuttle equipment, `pinched`/`burned`.
- The key names of the key-combination window (`KeyComboModal`: "South", "Space"...) are ids that the rewrite
  gave keys; binding works in any language, but editing their English would break it.
- tg's own typos in English ("otherwordly", "unforseen", a `<bCrime:</b>` tag) are left as tg has them.

**Done (2026-12-23): drafts for the descriptions and the names.** 13,342 keys of `types/` without Russian were
listed (12,921 descriptions, 421 names) and 12,742 applied as machine drafts, the names with their forms and
gender; left out are ids and codes, names kept in Latin, placeholders ("you should not see this") and the things
of admins, mappers and debug tools. `check` is clean and the language files read. State: 13,827 human, 63,538
machine drafts, 1,046 missing of 78,411 keys. The drafters looked the things' own names up in the files but only
some of the other terms, so one term may be worded differently between descriptions; tg's typos in the English
were translated by their sense.

**Seen in the game after the drafts (a Russian client, the showroom map, 2026-12-23).** No key, Fluent syntax or
broken character showed; an item's and a backpack's examine box, hugging, shoving and wrenching a heater read as
Russian sentences with the names in their cases; the description stands on its own line. What reads badly, the
most visible first, is all one cause, an English piece passed as a value:
1. a mob's examine box: "Это Caleb Haynes. He is носит красный комбинезон. He has гарнитура на his ушах" (the
   pronoun and the helper verb arrive as English text);
2. attack lines: "Вы whack Maya Fisher в chest с помощью карманного лома!" (the verb from the weapon's list, the
   body zone);
3. a machine's and a locker's extra examine lines: "Его техническую панель можно закрыта open", "из железо и
   стекло" (fragments translated on their own and joined; a material's name undeclined);
4. "Вы кладёте отвёртку in в рюкзак".
Also left: the job's title and "absolutely everyone" in the greeting, the announcer's "[Common] ... coldly
states," frame, a vending machine's slogan, "Drop"/"Equip" by the held item, and two labels of the chemical
dispenser's window cut at its right edge in Russian.

**Done (2026-12-23): the word files, for the English pieces.** The words code passes into sentences are found by the
translation that asks for them (3.5). Nothing changed on the wire or in how the server records a text.
- `misc/pronouns` (31 entries) and `misc/zones` (18) are read by the code itself: the pronoun helpers (`p_they()`...) and
  `parse_zone` return `<key>.Text`, so their English is in the language files; the value stays plain text and is not
  recorded. The joined forms ("he's", "they've"), the names of stumps and the zones that name themselves ("eyes", "mouth")
  are copies found by their text. `misc/verbs` (665) holds copies of the attack verbs of the types' data and of
  hand-written code; the data stays as it is.
- Russian: 21 pronouns and the 18 zones are written, as machine drafts. The helper verbs and endings (is, are, was, were,
  has, have, does, do, s, es) have no Russian on purpose: a sentence leaves them out. `stats` counts them as missing, and
  `draft-export` lists them.
- A selector over a value with its own key never matched before, since it compared the translated text; it goes by the
  English now. The two storage lines ("in"/"on") are corrected by hand.
- The tool found 2,233 messages, in 2,340 calls, that pass such a piece: 2,229 without the admin tools.

**Done (2026-12-23): the verbs, and the sentences drafted again.** The 664 attack verbs have Russian (one entry in the
collected list was a parameter's name and is gone; the collector skips such now): the form without "-s" is what "Вы"
do, the form with it the third person, always a verb that takes its target in the accusative. Of the 2,229 messages
listed, 1,426 were written again and 803 left, most because they already read right. A sentence now chooses by the
pronoun's gender ("На нём: ..." / "На ней: ..."), puts a body part in its case ("в левую руку"), takes the verb with
`WORD`, selects over the small words, and leaves the helper verbs and endings out; 145 lines of BandaStation's that
were changed are machine drafts now. An answer that added a tag the English does not have is rejected by the tool,
so eleven maintenance-panel hints lost their bold. `check` is clean; the quick suite shows the four known failures
only. State: 13,682 human, 64,412 machine drafts, 1,030 missing of 79,124 keys.

What the drafting turned up:
- **Values the code composes in English** cannot be translated by any sentence: a possessive made in the call
  (`"[]'s"`, "their <name>", "his left arm"), `attack_text` ("Bob's chomp"), "N shots", and phrases with a space in
  them passed as a value (" and ready to strike", "n't ", "ghostly figure", "no one", "travelling upwards"). About
  sixty sentences lose a detail or still show such a value; each needs a key, or one sentence per case, in code
  (done, in the part "values that the code composed in English" below).
- **Fragments with a key of their own** ("your", "low", "off", "out", "pinched", "burned") fit only some of the
  sentences they go into.
- To compare with tg before touching, values that look wrong in the code: a hand count tested for legs, the
  tourniquet passing the item's pronoun and not the user's, a pillow's pronoun, `p_them()` of the user where the
  target is meant, "un" taken from `anchored` the wrong way round, a default `"\"chicken\""` with its quotes, and
  tg's own typos ("Uncertfieid", "star" for "start", the verbs "graspes", "enamelles", "smoother").

**Seen in the game after it (a Russian client and a second one as bystander and victim, the showroom map,
2026-12-23).** No key, Fluent syntax or broken character. Three of the four lines that read worst are right now:
attacks ("Вы лупцуете Jakki Lloyd в грудь с помощью карманного лома!", the bystander's "... атакует ... в грудь",
the victim's "... лупцует вас в грудь"), the backpack ("Вы кладёте отвёртку в рюкзак."), and a mob's examine box has
no English pronoun or helper verb ("На ней: ...", "На голове у неё: ...", "Она в полной кататонии."). What it
still shows, and what the next parts are:
1. **Names made at run time** inside those lines: "brown jumpsuit" (a colour put before the name), "a pair of
   чёрные ботинки" (the article of `examine_title`), "Hanna Smith's ID Card (Assistant)", the job's title.
2. **The examine lines made of fragments**: the tag line ("Это с возможностью переименования структура", "Это
   кислотоупорный и огнеупорный машина", "структура из железо и стекло") and the hints whose word arrives inside
   `EXAMINE_HINT` ("Можно приварены закрыть.", "Это можно заблокирован болтами к полу.", "Машину можно ломом на
   части."). The maintenance-panel hint, drafted again here, reads right ("Его техническую панель можно открыть
   отвёрткой.").
3. Texts with no Russian at all: the ChemMaster's description and its hover name, the space heater's status
   line, "Drag" in a hint, the announcements' frame and the security level text, "Drop"/"Equip" and "Rotate
   left" of the interface, the chat box's prompt.

Left open:
- Words the code passes as bare literals ("on"/"off", "un", "screwed") stay English in the code and are translated by a
  selector in each sentence. A value a selector cannot name (with a space, a dot or a tag in it, or an empty text) needs a
  key in code.
- `pieces` reads the code by the names of its variables and by literals. A word that comes through a field or a
  parameter of another name is not listed, nor is a short text with a key of its own (`I18n.T(Tx.open)`) in a sentence that needs it in
  another form.
- An English word has one entry, whatever it means in a place: "her" is "её" as a possessive and as an object.
- An attack verb typed into the code by hand and built there ("[]s") is in the file only if somebody adds it.

**Done (2026-12-23): names and descriptions that code sets.** What was seen and why:
- "brown jumpsuit" and the ChemMaster's description were literals in hand-written constructors, with no key. The ChemMaster's
  examine box had its Russian name from the circuit board of the same name; at the crosshair the name arrived with the
  `\improper` mark in it, so no lookup by text found it. This hit every such name whose type has the mark (about 2,000).
- "a pair of" was joined to the name before anything knew the two apart: it is a value of its own now, which Russian leaves out.
- An ID card's and a PDA's name lost its record: made at the round's start, before any client asked for records.

What was built: `I18n.Kept` and the lookup by string (3.4), forms with values in them (3.2), the name's record in the answer
to a hover, `misc/jobs` (220 words), and records nested up to 8 deep (an ID card's name inside "On her belt: ..." is the sixth
level). `I18n.NoteName` is gone: a type's own name is found by its string.

| Assignments in hand-written code | With a key now | Left |
|---|---|---|
| `name =` a literal | 367 | 104 |
| `name =` a text with values | 185 | 72 |
| `desc =` a literal | 262 | 7 |
| `desc =` a text with values | 61 | 13 |
| already through `I18n.T` | 475, of them 289 with values are `Kept` | 4 (admin) |

Left by rule: subsystems, admin and debug tools, landmarks, docking ports, mapping helpers, key bindings, quirks, diseases, blood
types and other datums' names, and texts that are nothing but a value. About 700 more assignments take a variable, another
thing's name or a joined string; a name copied so keeps its record. The English is unchanged. 833 new keys and the 220 words:
the Russian of 115 was copied from an entry with the same English, 106 of the words and about 50 other keys are written (the
coloured jumpsuits, the ID card, the PDA, the locker of a person, the station's jobs and all superiors), the rest have none.

Still open:
- **Names outside the examine box, messages and the crosshair**: done for name tags, items near, hands and storages (the part "made
  names where nobody hovers" below); window data is left.
- **Copies lose the record**: `Dm.text("[]", name)`, `replacetext`, `capitalize`, `+`. Part of them is done, in the same part below.
- Values of names that are English words: a pipe's colour, a quality ("sharpened"), an area's name, a reagent's, a material's.
- A job title stays English in a sentence whose translation does not ask for it with `WORD` (memorials, moodlets, the arrival line).

**Done (2026-12-23): the hints, the fragments and the drafts of the made names.**
- **Examine hints.** A hint's word reaches its sentence inside `EXAMINE_HINT`, as a bold English value, so no
  selector can see it and its own translation did not fit ("Можно приварены закрыть."). 243 of the 276 sentences
  that take one were written again whole, with the Russian word in bold in the sentence itself; the tool lets a
  translation add bold that the English gets as a value. The tag line under a thing's name is "Это машина
  (материалы: железо и стекло). Свойства: ...", so nothing in it has to agree or stand in a case.
- **Fragments.** A short text with a key of its own, put into another sentence, was translated alone ("можно
  закрыта"). `pieces --keyed` lists such sentences: 619 that were not in the first lists, 411 written again (a
  selector over the fragment's English, which a selector sees whatever the fragment's own Russian is), 25 answers
  rejected for changing a tag and left as they were, and 28 fragments that were plainly wrong corrected by hand.
- **Made names.** 649 of the 658 new names, descriptions and job words have drafts, the names with their forms
  and, where a name holds another thing's name, the gender of that thing.
- `I18n`'s two tables by string (a key's own text, a kept text) are on the list of the test that forbids static
  state: they are facts about a string, as that list's other entries are. The quick suite showed the four known
  failures and that test.
- State: 13,720 human, 65,296 machine drafts, 1,161 missing of 80,177 keys.

Found on the way, for the code: `LOCATION_*` texts ("in your left pocket"), `thtotext` ordinals, a mirror's
`pick()` phrases, a wand's and a shower's mode, a magic school, an organ slot and a drone's Roman number reach
sentences as English with no key; names that wrap the present name again may stack their prefix when set twice
(inferred from the code, not tried); `modules/power/multiz.cs:31` checks the turf below for "hub UP" and the one
above for "hub DOWN" (to compare with tg).

**Seen in the game after it (a Russian client, the showroom map, 2026-12-23).** No key, Fluent syntax, broken
character or cut text. What read badly in the run before reads right:
- a clothed human: "На ней: бордовый комбинезон. ... На ней: ID-карта «Iantha Knapenberger» (Ассистент). На поясе
  у неё: Iantha Knapenberger (Ассистент). На ногах у неё: чёрные ботинки.";
- a locker: "Это структура (материалы: железо и стекло). Свойства: с возможностью переименования. Его можно
  заварить. Его можно прикрутить болтами к полу."; a space heater: "Обогреватель выключен, а люк закрыт. ...
  Щёлкните правой кнопкой, чтобы включить.";
- the ChemMaster is "ХимМастер 3000" at the crosshair and its description is Russian;
- the greeting: "Вы — Ассистент. Ваша должность — Ассистент, вы подчиняетесь напрямую абсолютно всем.";
- attacks and the backpack line as before.

Still English there: the arrival announcement ("[Common] The Automated Announcement System coldly states, ...
регистрируется на должность: Assistant"), the round-start title card, the space heater's status line ("Heating
power: ... Target temperature: ..."), the hover hints "Toggle power", "Rotate left", "Headpat", and "Drop" /
"Equip" by the held item. Wording to look at: "Статус дисплей показывает", "Свойства: можно залезть", a table's
"Это стол. Это стол, за ним едят.", a brand name with a neuter verb ("Getmore Chocolate Corp полностью
заполнено."). Not seen: an open, locked or welded locker, the lobby, the windows.

**Done (2026-12-23): what is said, balloon alerts, the text above heads, emotes.** What was seen and why: a say line is built in
`compose_message` from parts, the verb is type data and the words are any text, so no part had a key. Worse, the words were looked up
like any part: a player who said "Assistant" was shown translated.
- **The say line.** `generate_messagepart` is a keyed sentence, `{ WORD($a1) }: "{ $a2 }"` in Russian. The words are `Verbatim` when a
  player's mob speaks, or when no record is found for them; a machine's own text (the arrival announcement) is translated inside the
  quotes. A verb the player typed ("waves*hello") is theirs too, and so is a player's name in the line. This one function serves speech, radio,
  whispers, sign language, dead chat, the hive minds, the binary channel, the AI's relayed speech; the frames of those are keyed too.
- **The channel tag, the job after a name, a thing's name**: `misc/channels` (17), `misc/jobs`, and the name's own key. A click on a
  name still answers on the line's channel: the client compares the tag with the channel's name in the language.
- **Say verbs**: `misc/says` (75), most of the Russian from BandaStation.
- **Emotes**: 207 texts in `misc/emote_messages`, most of the Russian from BandaStation; the wag and wing emotes are whole sentences now.
- **Above heads**: the runechat message had no record. Emotes and what machines say have one now; a clipped text has none.
- **Balloon alerts** always went by key where the code had one; 667 calls passed a bare literal and name a key now. Of the 612 new keys,
  192 took the Russian of the same English elsewhere, 420 have none (listed by `draft-export` as any key without Russian).

Still open here:
- Balloon texts from data or a variable (about 25 calls: a mech's repair and construction texts, a combo's reset, a firing pin's refusal).
- A dead chat line with an `:emoji:` in it finds no record (the picture is put in after the line is made): its verb is English, and its words
  are still looked up like any text. In a deaf listener's line the speaker's name is looked up by its text.
- The language's name in the tooltip of a line, the voice's description there, and what text to speech says are English.
- A machine that repeats a player's words (a tape recorder, a hologram) is translated only if those words are, letter for letter, a text the
  game has made.

**Seen in the game after the speech lines and the balloons (two Russian clients, the showroom map, 2026-12-23).**
Right: `Beau Brinigh говорит: "Hello there"`, a spoken "Assistant" stays as typed, `восклицает`, `спрашивает`,
`[Общий] Beau Brinigh говорит: "Проверка связи"`, the arrival line (`[Общий] Автоматическая система оповещения
докладывает: "Beau Brinigh регистрируется на должность: Ассистент"`), emotes with the name and above the head
(`смеется.`), a typed emote as typed, the balloons `в доступе отказано!` and `не помещается!`. The drafts of the 420
balloon texts without Russian are applied (state: 14,053 human, 65,893 machine drafts, 1,162 missing of 81,108).
Found and corrected:
- **A whisper lost its first letter** ("это по секрету" arrived as "'то по секрету"): the client turned the letter
  after `#` into the Latin key of the keyboard layout, as it does after `:` and `.`. `#` whispers and is no key.
- **An attack on a thing** showed "Вы ineffectively cut шкафчик ..., without leaving a mark!": the code joins
  "ineffectively " to the verb and passes the ending whole. `WORD` now says a joined phrase word by word when it has
  no entry as a whole, and `misc/verbs` has "ineffectively", "pulverise(s)" and the two endings.
Still English there: the hover hints and the held-item bar ("Rotate left", "Headpat", "Use", "Alt use", "Drop",
"Equip"), the security level announcement, the round-start title. Not seen: a balloon from a tool that refuses.

**Done (2026-12-23): the hover hints, the held-item bar, announcements, the title at the round's start.** What was seen and why:
- **Hover hints.** The label of a click was a bare literal in most places: of 955 assignments of a label, 233 had a key. The client looks a
  label up by its English, so "Rotate left" found nothing, while "Hug" was found by a text of another file. 871 calls name
  a key now (the assignments, the tables of tools and items, the named arguments of the elements), and the answer to a hover carries each
  label's record (3.4), so "Insert crowbar" is rendered with the crowbar's name in its case. The prompt, the wheel and the pointer's box show
  the label by its record; the wheel still names the English one to the server. The labels of the types' data (a baton's, a high five's) are in
  `misc/labels`.
- **The held-item bar** never asked for a translation. It does now, for its server's labels too.
- **Announcements.** About 230 texts, titles and senders were bare; they are keyed now, with "Central Command" and the captaincy lines. The security
  levels' texts are the config's defaults: `security_level_datums` holds their keys, and a text the server's owner wrote is shown as written.
  A player's text (the captain, the AI, a requests console, a declaration of war, the shuttle call's reason) is `Verbatim`, and since
  encoding it makes a copy, `priority_announce` and `minor_announce` put it into a frame of its own (`player_text`).
- **The space heater's line** had a key and a Russian text. The text ends with a line feed, and a line's parts are looked up without the white
  space around them. The record of such a text is kept under its trimmed form too: this held for every message that begins or ends with white space.
- **The title at the round's start** is typed out by the server a letter at a time, so no record can stand for it. The client knows its shape
  (`SpawnTitle`): the job and the area are looked up when their line is whole, and wait until then. The name and the station's name stay.
- **The chat box's prompt** is two keyed texts. **A tooltip in a chat line** (the language, the voice) is found by its English.
- "Статус дисплей показывает" and "Дисплей статуса" are "Дисплей состояния" everywhere.

1,015 new keys, 541 with Russian (machine drafts): the labels used most, those of touching a person, a door, a machine's panel and
its wires, an area's power, and the announcements of nearly every round. 473 have none.

Still open here:
- Announcements made of pieces or garbled on purpose: the ionospheric anomalies, the shuttle catastrophe, a cult's curse, the hijack, the last
  lines of a resonance cascade. Pirates' answers and the shuttle loans hold their texts in data. Admin texts stay English.
- Values inside announcements that are English words: an anomaly's strength ("large"), the reasons picked for a radiation leak, times
  ("3 minutes").
- A label whose value comes from data ("Draw on", an ice cream's flavour, a surgery step's name) shows that value in English.
- The unit in "80 kW", and the time of a countdown on the screen.

**Done (2026-12-23): durations, and what the run after the hints showed.** `DisplayTimeText` joined "2 minutes
and 30 seconds" from English pieces, and 162 sentences show its answer: the pieces have keys now and Russian
chooses the noun by the number, in the accusative ("1 минуту"), which most of those sentences need. The 472 hover
hints and announcements without Russian have drafts (state: 14,045 human, 66,919 machine drafts, 1,164 missing of
82,128 keys). The quick suite on the hints and announcements work showed the four known failures only.

Seen in the game (two Russian clients, the showroom map): the hover rows ("Включить или выключить", "Повернуть
налево", "Погладить по голове", "Потащить", "Отпереть"), the held-item bar ("Использовать · Бросить · Надеть"), the
title card with the job in Russian and no change of language while it types, a Cyrillic whisper whole, an attack
on a thing ("Вы безрезультатно рубите шкаф с помощью пожарного топора.", "... не оставив и следа!"), the space
heater's status line, the emote wheel's labels uncut, the shuttle call announcement, a duration ("Это займет
примерно 1 минуту"). Corrected after it: the progress bar's label "Action" and the name of the thing it hangs on
were drawn in English; 776 drafted names had a capital their English lacks ("с помощью Механического ящика"); the
Russian chat prompt is shorter. Left: the held-item bar cuts a long name ("Механический ящик для и..."), the area's
name on the title card ("TEST ROOM", map data), the unit "kW", two nouns among the verbs of the emote wheel
("Вздох", "Крик"). Not localization, seen on the way: the minimap covers the start of the title card's lines; the
port's duration arithmetic can print "0.999999 minutes" (a hand-made time of 2 h 1 min 5 s did); the HUD's pixel
font draws "а" nearly as "о". Not seen: the security level announcement, a welded locker.

**Done (2026-12-23): made names where nobody hovers.** What was measured on MetaStation with eight players:
- An entity's name is sent when a client first gets the entity and when it changes, never in every snapshot. In two minutes of a quiet
  round no name changed, and 4 of the 168 new things had a made name.
- Of the 36,042 things on the map's tiles 5,291 (15%) have a name made with values, 49 bytes a record on average: 259 KB for the whole
  map, and 1,017 names (49 KB) for one client at its join. More than half of them are pipes, whose name is only ever shown at the crosshair, where the
  hover's answer brings the record.
- Of mobs and items, the things whose name the client draws by itself, 412 on the whole map have such a name (16 KB), 42 for one
  client at its join (1.5 KB). An ID card's record is 59 to 68 bytes.

So the records go in a message of their own, `EntityNames` (protocol.md section 129), only for mobs, items and what the own hands, storages
and progress bars show, once for each name, and only to a client that asked. An English client is sent nothing more. The record is known by the thing's
id, so a name a player typed that reads the same as a made one stays as typed. A client that changes its language in play is told
the names in its sight then. A made name without values ("light fixture") is not sent: its English text finds it.

Copied names: ten assignments that copied a name with no change pass the string on now; eight that put something round it are keyed (a label's
text on a thing, a planted tray and a graft, a burnt-out flash, the number on a cargo crate, the master research server, a
recorded hologram, an animated wand).

Still open here:
- Names in window data: see the next part.
- About 20 copied names of things a player sees are left: joined piece by piece (a door assembly, a signaller joined to an igniter, a fantasy weapon's prefixes and suffixes, a slime extract), or a player's text (a plaque, a painting). A
  thing whose type's own name comes back is still found by its English.
- The plant's name on a tray and the names of actions on the action buttons are English unless their whole text is known.
- A name with no record is looked up by its English text, so a character called as a thing of the game ("Crowbar") has a translated tag.
  This was so before.

**Done (2026-12-23): names in window data.** No change of the wire. Every window is built by one renderer (`TguiRender`) out of Godot
controls, and Godot's translation server looks each control's text up by its English when it is drawn (`LocaleTranslation`, `Loc.Find`). So a
name from the data was shown in the language already where it stood alone (a Russian vending machine, chem dispenser); the data, the comparisons and what a
window sends back stay English. What was missing was found by reading the 438 window files and the language files:
- **Whole names.** About 650 places draw a text of the data as it is. Of the names of types (items, reagents, designs, crates, uplink items, recipes,
  areas) 98 to 100% have Russian.
- **Names in a joined text.** About 200 lines of code join a text of the data with something. `Loc.Find` takes such a label apart now:
  `Name (Job)`, `Name | Job`, `A - B`, an amount before or after a name (`2x crowbar`, `water 10u`) and a list of names, which is translated only
  when every name in it is known, for a sentence has commas too.
- **Job titles** were words of sentences only. A control or a label shows them translated when they stand alone; a chat line does not, since there they
  may be what a player said.
- **Search boxes** find by the English and by what the player sees (`Loc.Matches`, also inside `TguiFormat.CreateSearch`).
- **Labels of the data with no entry**: 958 added to `misc/labels` by the tool's `words` (access names, design categories, crate groups, programs, research
  nodes, circuit components, wires, a vending machine's shelves and its slogans). They have no Russian yet: 2,122 of the 83,102 keys have none.
- The price row of a vending machine's card is fitted by the width of the text shown, not of the English.

Not covered by a lookup by text:
- A name made with values (15% of the things on a map, mostly pipes; 412 mobs and items) shows in English in a window unless its whole text is known. It
  would need the record in the window's data: a value of its own kind in the window protocol.
- A player's text that reads exactly as a text of the game is translated in a window, and now also when it is one side of a joined text
  ("Report (Engineering)" as a paper's title).
- Lists stay sorted by the English. The search of the station records looks at the job by its English only. A list with one unknown name stays English whole.
- Units and small words that windows join in code (" sheets", "cr", "u") are English.
- Labels of the data with a quote or a bracket in them, and slogans with a space before them, are not collected or not found.

**Done (2026-12-23): values that the code composed in English.** A list of the calls that build a value from words was made from the code: 215 values in calls
without the admin and debug files. What was done:
- **Texts of the types' data.** A word file of its own, `misc/phrases` (132): how a wound happens, looks and is treated, a wound's name in small letters
  (written by hand, for a self-examination), the places a thing is put ("in your backpack"), what a magazine's rounds are called. The 99 verbs of
  petting, pushing and hitting animals are in `misc/verbs`. `words` collects both. The sentences ask for them with `WORD`.
- **Phrases built in a call** are keyed texts of their own, put into the same sentence: 183 calls, 156 new keys (" cowardly", "3 shots", a mirror's
  thoughts, the names of martial moves, `thtotext`'s ordinals).
- **Possessives.** `"[]'s"` is a keyed text, whose Russian is `{ CASE($a1, "gen") }`: the English sentence keeps its form and the Russian one shows
  the owner in the genitive.
- **What an attack is called when it is blocked** ("Bob's punch", "the crowbar") is a keyed text with all cases, so "блокирует удар Боба" and
  "уворачивается от удара Боба" both come out.
- **Names cut back.** `I18n.LeftOf` for unwielding, thawing and taking a label off; a stabilized anomaly and the freezer's names have keys.

Still open:
- The new words and fragments have no Russian, and 62 sentences leave a detail out that now arrives as a text of its own. Until they are drafted such a
  value shows in English.
- `attack_text ??= "the attack"`, a default that no caller was seen to reach, has no key. Wand, shower and energy gun modes, a magic school, an organ slot
  and a drone's Roman number are English.
- A plural made of a word and "s" ("rounds", "credits") is one text in English; a Russian sentence chooses the form by the number.
- Lists joined with `english_list` keep an English "and" or "or" where the call gives its own.
- Names: a door assembly's, a signaller's with an igniter, a fantasy weapon's, a slime extract's, a curse's suffix.
- Messages that are given to a player as `Dm.text`, with no key at all: done in the next part.

**Done (2026-12-23): the run after the made names, and the drafts of the labels and the composed words.** Seen in the game
(Russian clients, the showroom map): name tags with a made name ("Обезьяна (652)", "Дрон (128)", "Киборг по умолчанию-776"),
the progress bar's label ("Действие") and the name of the thing it hangs on, no stray capital in "с помощью механического
ящика для инструментов", a welded locker's examine ("Он заварен."), the security level's announcement. What it showed, and
what was done about it:
- A monkey's name ("monkey (517)") was English inside sentences and Russian on its tag: the name its language gives had
  no key, and a tag finds a name in parts where a sentence does not. The name has a key now, with Russian case forms, and
  the numbered name of other living mobs takes the case and the gender of the name it was made from.
- A wallet showing a card read as a sentence with a capital ("Кошелёк показывает ..."): it is "кошелёк с ID-картой ..." now.
- A wound's text was English ("Ваша грудь sprays chips of bone ..."): the part above.
- The lookup that windows use took a thing's name apart too, so an item a player had named "... (Assistant)" was shown half
  translated. A thing's name with no record is found whole, or inside marks and numbers, as before the windows' change.
- Left: the held-item bar shows no name when a thing has four action labels (a holochip, a survival box) and cuts a long
  one; the names inside a storage's grid are shown on hover only and were not seen; the chat box's prompt is cut after
  "Пишите здесь; Enter — отправить," (the English one is as long: to compare in the next run).

The 958 labels of the windows' data and the 426 words, phrases and sentences of the part above have Russian drafts (20 labels
that are a brand's or a program's name stay as they are). State: 14,030 human, 68,276 machine drafts, 1,184 missing of 83,490
keys. Job titles among the labels read as the job word file has them.

**Done (2026-12-23): messages that had no key at all.** The tool's new command `unkeyed` reads the code's syntax tree and lists what a call shows to a player
with no key; without the admin and debug code it was 1,887 texts, three times the earlier rough count: 700 in `to_chat`, 440 in `visible_message`, 250 in
`say`, 380 in the questions and titles of windows. What was done:
- **1,944 calls name a key now, 1,802 new keys.** Nearly all were rewritten by `unkeyed --wrap` and `assign-keys`. `I18n.T` of a literal template gives letter for
  letter what `Dm.text` gives (both end in the same renderer); a bare literal differs only when it holds `[` or `\`, and those two were written by hand.
- **A message put together in a variable** (`msg += ", but misses"`) is one sentence that takes what was there before: `msg = I18n.T("[], but misses", msg)`.
  A translation may reorder it.
- **An objective** is `I18n.Kept`, since it is read long after it is set; 25 that had a key already lost their record too.
- **A single word inside a message** ("open", "unwelds") stays a value that the translation chooses by; a phrase there has a key of its own.
- **What animals, restaurant robots and traders say and do** is data: `misc/speech` (587). `game_words` and `manual_emote` find a line there by its English
  when no player is in the mob. Their say verbs (`speak_emote`, 58) are in `misc/says`, what a dying mob does (56) in `misc/emote_messages`.
- **Messages of the types' data that are sent whole**: `misc/messages` (1,277): moods, quirks, mutations, brain traumas, what a reaction looks like. The client
  finds them by their English, so the code did not change.
- **The choices of a question** stay literals in the code, which compares the answer with them; they and the ports of circuit components are in `misc/labels` (252).

Still open:
- The new keys have no Russian (`build/locale/unkeyed-to-draft.txt`).
- `unkeyed` still lists 211 lines: 209 are made of values alone (a link and a message, a name and what it said), most of which need no key.
- About 6,600 texts of the types' data have no entry: descriptions of reagents and others (1,750), tastes (400), names of crates and sheets, papers of ruins,
  medical records. Those that windows show whole need only an entry (`words`).
- Lines from the `strings/` files (brain damage, a heretic's whispers, a cow's wisdom), the ion laws, stated laws (they begin with the radio's prefix), text held in a
  variable of a type and put into a sentence as a value (what a cow does when tamed), and what a text macro or `replacetext` changes before it is shown.
- `unkeyed` follows a text through the variables of one method only, not through a parameter or a field.

**Done (2026-12-24): what a Russian run showed after the windows, the composed values and the messages that had no key.** Seen
in the game (Russian clients, the showroom map): a vending machine's window with Russian products, shelves and tabs, long
names cut with a tooltip, and its search finding by a Russian word ("Чип"); the crew monitor's "Zelda Lewis (Ассистент)"; the
autolathe's and the cargo console's lists; a wound's lines whole ("Грудь ... разбрызгивает осколки кости и покрывается жутким
синяком!"); a monkey by its Russian name and case ("Вы атакуете обезьяну (600)", "от укуса обезьяны (810)"); what a corgi and a
cat say and do, above their heads too ("Корги радостно гавкает!", "Вы гладите корги."); a question window with its title and
buttons. Corrected after it:
- **A word that is a verb and a noun.** "Вы порез ... в грудь с помощью клеймора!": "cut" is an attack verb and, since the
  wounds' names, a noun, and the lookup took whichever came first. A sentence that asks for a word (`WORD`) gets the verb, one
  that asks for a form or a gender (`CASE`, `GENDER`) the noun. Five English words are both ("burns", "cut", "cuts", "pump",
  "puncture").
- **A name passed on as what an attack is called** ("блокирует обезьяна (344)"): a text that is only its one value, with or
  without an English article, is that value with its forms.
- **A small letter at the start**: 502 Russian sentences began with a value as it is; they capitalise it now, as the others do.
- Left: a parrot's own words ("Hello!", "Cracker?") are English; "1 000 credits" in the cargo console and a window's title in
  small letters ("консоль снабжения"); the autolathe's content is wider than its window; the status panel's rows ("Round ID",
  "Server Time", "Time Dilation"), "It is made out of glass", "Please Confirm", "Third person free look" have no Russian or no
  key; the area names of the showroom map are the map's own text; the HUD's buttons (PULL, REST, RESIST) are pictures. The
  chat box's prompt is cut in English too, so that is the box and no matter of the language.

**Done (2026-12-24): the texts of the types' data and of the `strings/` folder that had no entry.** What was seen and why:
- **The "6,600 texts without an entry"** were a count of every literal; names and descriptions of types were never among them. "Description" is a var of its
  own: of the 2,033, about 1,350 are what a player reads (reagents 850, bounties 123, experiments, plant genes, jobs, key bindings), the rest are admin verbs, map
  templates and round events. The tool's `words` collects by the var's name now: `misc/descriptions` (3,857: also what slime extracts and implants do, the pages of skill
  books, papers and consoles of ruins, medical records, disease stages, heretics' paths, weather), 431 more names (crates, skins, signs, surgeries), 150 phrases. A text
  with a value put in, a `%NAME` or a `@pick` is left out. A paper's text is looked up whole (`Loc.TextOf`), so what a player wrote is never taken apart.
- **Tastes** (1,119) and the **single names of stacks and plants** (473) are word files: 54 Russian values were bare and ask for a form now.
- **Lists.** `english_list` is a text with a key, up to three things at a time, so the things in a list are translated, in the case that the sentence asks the
  list for (`{ CASE($a1, "gen") }` of a list is each thing's genitive). Its English is the same.
- **`strings/`**: `misc/strings` (1,107: tips, fishing tips, junk mail, employers' words, a heretic's whispers, valentines, reports, the drones' adventures), and in `misc/speech` the
  wise cow's wisdoms, the lines of eigenstates and Bane's.
- **Laws** are in `misc/speech`; the list of laws in the chat is a keyed line for each law, and the law windows find a law whole.
- **A parrot's own words** are a list in code, not a var of the types: they are in `misc/speech` now. A line that somebody taught it stays, unless it reads the same as a
  line of the game.
- **The status panel**: its rows begin with labels that have entries now. A label that holds ": " itself ("Third person free look: face the aim ...: 0.5 s") was cut at
  the first one. **A tooltip with a value** ("It is made out of glass") has a record as any other part: the walk over a line visits `data-content`. "credits" is a label.
- **The server's own messages**: 29 in `misc/server`, and 25 of the client's words for a lost connection. The chat lines go by key.
- **Action buttons**: the list under the buttons drew a name without asking for a translation. A name made with a value ("Toggle flashlight") has its record sent by the
  button's id in `EntityNames`.

Still open:
- The 7,832 new keys have no Russian (`build/locale/rest-to-draft.txt`).
- Why a connection was refused or closed, when the text has a value (a kick's reason and who kicked, a ban's text, the versions): `DisconnectInfo` holds plain text. It
  needs an optional `TextRecord` beside the text, a change of the wire.
- Texts put together from picked words: ion laws, hallucinated speech, memories, scars, a spy's mission with a `@pick`. Each needs its frames as keys and its words as a word
  file. The photocopier's forms (843 lines), the trading cards (1,600 texts) and what exports are called in the cargo report have no entries.
- Laws that a player's silicon states go through `say` with a player's key, so they stay as said. A plant's name that code puts in small letters is not found.
- "Please Confirm" is the engine's own default title of a dialog; no dialog of the game was found that shows it.

**Done (2026-12-24): the held item's name, why a connection ended, names joined piece by piece.**
- **The held-item bar.** The name had only the room that the action labels left it in a strip as wide as the hands' row, and Russian labels fill the
  row. A name that would be cut or left out stands on a line of its own above the strip now (`LiveHud.WithNameLine`), at full size and up to the row's
  width, also where the strip itself has too many labels to be shown. A name that fits stays in the strip, so most English items look as before.
- **Why a connection was refused or closed.** `DisconnectInfo` may end with a `TextRecord` (protocol.md section 129): who kicked and why, both ban
  texts with their durations, the protocol versions, a name too long, the whitelist. What an admin typed is `Verbatim`. A message whose record does not fit in
  the 1,000 bytes a transport has for it goes without the record.
- **Names joined piece by piece** are `I18n.Kept` texts: a door assembly (its stage, plating and window are texts of their own), assemblies joined
  together, a fantasy weapon's prefixes, suffixes and quality, a curse's suffix, slime extracts, a heretic's influences, tapes, stuck emags, an implant case with
  its group, fulton beacons, His Grace, a carp's and a medbot's "Jr." and "PhD.", a pipe with what is in it, a shorted light replacer, letters, meat
  as a material, a painting (its title as typed). `I18n.LeftOf` keeps the whole record of a name that only lost its `\improper`.
- **Words of those names** (231 in `misc/phrases`, collected by `words`): what a door will be, the effects and colors of slime extracts, the affixes, the halves of
  an influence's name, energy guns' modes, schools of magic, organs' places. A word that is a taste already ("orange", "blue", "metal", 16 of them) is not added
  again, for a sentence finds a word by its English alone: a translation of a slime extract's name chooses those by the word itself.
- **Plants in small letters**: `WORD` and `CASE` find "apple tree" by "Apple Tree" and give the translation a small letter.
- The control wand's modes and the shower's shut-off programs are keyed texts.

Still open:
- The new keys have no Russian (`build/locale/small-to-draft.txt`).
- Names that only windows show, where no record goes: a reagent named by code (a fruit wine, "Natural ..."), uplink discounts, diseases, generated supply packs.
- A cleaning robot's job titles, the adjectives of junk mail and the slots of a missing organ in an autopsy are English values.
- Descriptions that code joins (`desc += ...`), about 40.
- The cargo console's report is put together from amounts, names and plurals and shown in a window, so it needs a record in the window's data, not only
  entries.
- The chat message that a banned player gets besides the reason (the round, where to appeal) has no key.

**Done (2026-12-24): what a Russian run showed after the texts of the data, the server's messages and the held item's name.**
The 7,566 texts of the two parts above have Russian drafts, and the 290 words of the last part. State: 14,030 human, 80,395
machine drafts, 1,253 missing of 95,678 keys. Seen in the game (Russian clients, the showroom map): a blade's attack with its
verb ("Вы режете обезьяну (198) в грудь с помощью клеймора!"), a blocked bite in the genitive ("блокирует укус обезьяны (83)"),
a capital at a line's start, a parrot's own word ("Попугай восклицает: "Привет!""), what food tastes of ("Вы чувствуете сильный
аромат пончика и нотку сладости."), the status panel's rows, an action button's name, the held item's name whole on its own line
("Механический ящик для инструментов", "Аварийный спаскомплект") with nothing covered, the screen of a lost connection
("Сервер выключается. Попробуйте снова, когда он вернётся.") and of a kick ("Вас выгнали с сервера."). Left by it:
- The verbs of eating are English ("Вы gobble пончик.", "Это very good пища."): they are picked from lists in code and in the
  types' data (`edible.cs`, `basic_eating.cs`, `eatverbs`) and have no word entries.
- A holochip's name keeps its English amount ("1 credit голочип").
- The small line under a kick shows the server's English ("Kicked by the server console: ..."), and the one under a shutdown says
  its reason twice.
- The status panel's first row reads "Loading"; the material tooltip ("It is made out of glass") is still among the texts
  the client did not find, though the examine line itself is Russian.
- An action button's name is cut under its button ("Перекл...", "Боевой..."); a holochip's action label is cut ("Объединить с...").
- A piece of clothing's damage line has no agreement ("повреждено бирюзовый комбинезон"). The laws' window of a silicon was
  empty in English too on this map.
- Not seen: a reagent's or a quirk's description in its window, the hardhat's button, a kick by a real admin with a typed reason.

**Done (2026-12-24): eating, money names, the lost connection's small line, loading texts, cut names.** What was found and done:
- **Words picked from lists.** 91 sentences took a word picked from a list or a table and showed it bare in Russian. `words` collects the
  verbs of eating and drinking (28, each also with the "s" of the third person, which the code passes as a word of its own now: "bites"), a
  food's quality, a robot customer's serving, a coin's sides, a first-aid analyzer's encouragements, why prices rise and what a drone lacks
  (55 phrases); the names of food types (22) are written by hand, in small letters. The list of a food's types is put in small letters thing by thing, so its words are found.
  Left bare: 74, of which many are names of people; the rest are colors of pipes, layers of cables and ducts, sorting destinations, a boxer's blows, crimes, phobias, a slot machine's name.
- **Names with an amount**: a holochip (two places) and a bounty cube are the only ones; the amount was a number already, so only the
  Russian changed ("голочип на 5 кредитов"). 80 more Russian sentences show "credits" or "cr" as the English word ("164cr."): listed for drafting.
- **The small line**: the kick's Russian had been drafted after the run that showed English. The line is put together once in the language, leaves out the server's
  words where they repeat the reason, and is not looked up again, so a typed reason that is also a name of the game ("pocket crowbar") stays
  as typed. A connection that timed out has a key too. In English the line is as before, repeats included.
- **Texts of the client**: the loading screen, "Connecting to ...", the lobby's sign (its lines are translated one by one), "Loading" of the status panel, the tabs of verbs, "Chat log saved".
- **"It is made out of glass" was no fault**: the tooltip is translated; the misses came from old lines in the chat's saved history (`user://chat.json`), which every client shows again.
- **Action names** in another language than English have two lines under the button and in it, then a smaller font (down to 60%), then the cut. "Объединить с..." was no cut
  either but the whole Russian text; it is "Объединить" now.
- **Damaged clothing**: "повреждённый", "облезлый", "потрёпанный", "изорванный" have genders and cases; the sentence is "Ваша одежда (...) рвётся на груди!".

State: 14,023 human, 80,409 machine drafts, 1,372 missing of 95,804 keys. Still open: the 119 new entries and the 80 sentences about money
(`build/locale/run9-to-draft.txt`); not seen in the game yet. 34 mood events with a value are `I18n.T`, not `I18n.Kept` (two of food are
corrected), so their record may be gone when the mood is read later.

**Done (2026-12-24): what a Russian run showed after the words picked from lists.** The 199 texts of the part above have
Russian (119 new, 80 sentences written again so that money is "N кредитов" and "кр."). State: 13,997 human, 80,554 machine
drafts, 1,253 missing of 95,804 keys; the quick suite shows the four known failures only. Seen in the game (Russian clients,
the showroom map): eating and drinking with Russian verbs and quality ("Вы делаете глоток из космической колы.", "Это очень
хорошая пища.", "Содержит фастфуд, злаки, молочные продукты, жареное, сахар и завтрак."), a holochip's name on hover, in the
hand and on examine ("голочип на 164 кредита") with its labels whole, the actions list with names on two lines or smaller and
none cut, the status panel ("Загрузка", "ID раунда", "Время сервера/NST"), burnt clothing with an adjective that agrees
("Ваша одежда (повреждённый комбинезон ботаника) прогорает на груди!"), money ("Заряжено: 164 кр.", "баланс: 275
кредитов."), a kick ("Отключено сервером: вас выгнали (кем: консоль сервера, причина: too loud).") and a shutdown, each
saying its reason once. Left by it:
- A decorated donut's name keeps its English word ("sprinkled пончик") and has no case ("от sprinkled пончик"): the name is
  joined in code from an adjective and the name.
- The second taste of two is in the wrong case ("аромат говяжьей котлеты и вкус булочку").
- "AVG" in the time dilation row; the vending window's "275 кр" has no dot where the chat's "кр." has one.
- The lobby's buttons (JOIN GAME, OBSERVE) and the big title of the area are pictures or the map's own text.
- Not seen: the Админ and OOC tabs, torn (not burnt) clothing, a paycheck's line.

**Done (2026-12-24): texts put together from picked words, joined descriptions, moods, the ban message.** What was found and done:
- **A decorated donut** had a kept name already; its adjective had no entry and the Russian frame no cases. The same in other food: the size of a dish put
  together by hand ("small", "monstrous"), "double" and "triple" ice cream, and an ice cream's description, whose cone was put in by `replacetext`.
- **Two tastes**: the cause was in the Russian text. "some " and the taste are two values of one frame; "some " was translated "вкус " and the taste stayed in the
  accusative. The frame says "вкус" with the genitive now.
- **"AVG"** is a label. "кр." has its dot everywhere (12 texts of windows, the label and one description).
- **Lines with a `@pick`** are a text whose values are the picked words: `misc/speech` has what hallucinations say (68), `misc/strings` a spy's missions, the pieces of a
  memory's story, a red pill's questions, a fake ascension and what a damaged brain thinks (222). In a word file such a line is there once for each word ("inner left forearm"), so a scar
  that was saved in an earlier round is found too. The words are in `misc/phrases`: those of ion laws (about 1,000), accusations, places, rivals, scars and so on.
- **Ion laws** have 88 frames, kept as long as the law. **A memory** has its name kept, and its story is one text of up to seven pieces. **What a hallucination makes a
  crew member say** is the game's own text: its string never went through `say`, which tells it from the words of the player.
- **Moods**: 39 set a value and are `I18n.Kept` now. The texts about a death took the dead by `%DEAD_MOB%`; they take a value, so Russian has its cases.
- **Picked words**: colours of pipes, layers of ducts and cables, sorting destinations, a boxer's blows, phobias, slot machines, a cleaning robot's titles (its name is kept), the
  adjectives of junk mail (375), a brain trauma's name in a scan. Gases and most organs had entries already; a prisoner's crime is passed as the name of its type, which has one.
- **Joined descriptions**: 51 are kept texts of what was there and what is added. A kept text put into another is remembered with the texts inside it, for a
  description of several lines is looked up line by line. A description picked from a list, which has no record, is found by its English inside the examine box.
- **The ban message**: who, from where and why, how long and the round, and where to appeal have keys in `misc/server` (15), for the console's ban and the panel's; so have the
  messages about a ban that was lifted, renewed or edited.
- **Words**: one that code picked with a space after it ("inner ") is found, and a job in small letters ("the captain") as a plant is.

State: 13,997 human, 80,555 machine drafts, 3,941 missing of 98,493 keys. Not seen in the game yet. Still open:
- 2,688 new keys have no Russian (`build/locale/picked-to-draft.txt`).
- Shown only in windows or on papers, where no record goes: a contract's reason, the report at the round's start (its lines have entries), an ion law in the windows of laws, the memory
  panel and a changeling's stolen memories, a random bounty's or a shuttle's description. They need a record in the window's data, a change of the wire.
- What the game makes a player say through `say` stays as said: brain damage, the voice of god, the "boomer" and Ballmer lines.
- An engraving or a tattoo of an earlier round is loaded as plain English. The codeword of a split personality stays English, for it has to be said as it is.
- With no entries: the arcade's enemies, dreams, the texts of the exploration drone's events, the title screen's splashes.

**Done (2026-12-24): made texts in windows and on papers, the photocopier's forms, trading cards, exports, units, sorted lists.** What was found and done:
- **Why such texts were English.** A window's data goes through `json_encode`, so its strings are copies and their records were lost on the server. The game writes that JSON with
  `Dm.json_encode_shown` now, which keeps the records of the made strings beside it, and the window's update brings them in a table by their English (3.4; protocol.md section 129, still
  version 125). The client looks into the table wherever it looks a text up, so no window had to change. Papers are windows too and take the same way; pages of `browse()` (the round's end
  report) are parted as chat lines are. A window's texts that are drawn as HTML (a console's message, a bounty, a news story) were never looked up and are now.
- **Texts put together over several statements** lost their record at each `+=`. `text_of_pieces` keeps such a text with its pieces: the report at the round's start with its goals and station
  traits, the printed copy, what a changeling took from its victims, the cargo console's and the pirates' and the bounty pad's reports. Its key, `joined`, is shown piece by piece in every language and
  must have no translation: one with `WORD` would take a player's words apart.
- **Names and sentences that only windows show** are kept texts: a contract's reason, fruit wines and "Natural ...", discounts, asthma, "Sample #...", recipes from an order or a biogenerator,
  canister crates, patrol bounties, designs' descriptions, the laws on a card and in the integrity restorer, values of the air alarm, the DNA console, NanoPaint's errors.
- **An export's line** is one text with its sign, amount, unit, plural and what is said after it as values; its Russian was changed by hand. What exports are called (unit and message) is in `misc/phrases`.
- **The photocopier's forms**: 843 lines hold 146 different texts between their tags, which are entries in `misc/strings`; the names of the forms and their groups are labels. A form is walked over as
  the client draws it, so its blanks and marks stay.
- **Trading cards** are 127, with 16 keywords (the 1,600 texts were a count of every field): names in `misc/names`, descriptions in `misc/descriptions`, rules in `misc/strings` with their keywords as values, what a keyword
  means, and faction, type and rarity in `misc/phrases`. `words` collects all of it, also words that a file gives with their weights.
- **Units** joined by windows ("10u", "293.15 K", "90.00 kW", "3 sheets") are 16 texts with a number, found by the shape of the label. **Lists** that the client sorts by a name of the game go by the
  shown name (about 25 windows); in English the order is as before.
- **A phobia's last line**, and that of a lost sense, is a kept text; `to_chat` made a copy of every line, which lost it, and gives the copy the record now.
- `WORD` of a player's own text of several words looked them up one by one; it leaves them as typed.

State: 13,997 human, 83,274 machine drafts, 2,139 missing of 99,410 keys, of them 917 new. Not seen in the game yet. Still open:
- 908 new keys have no Russian (`build/locale/windows-to-draft.txt`).
- A client that turns its language on while a window is open gets the records of its changing data at once, those of its static data when the window is opened again.
- Lists that the server sorts by the English: the choices of `tgui_input_list` and of radial menus (`sort_list`, `sort_names`), quirks, fish, jobs in their departments, cameras. The client's order puts "ё" after "я".
- What a changeling took from more than a few victims, and any text of over eight levels, is English in its oldest part.
- Raw values of a sentence with words of its own stay English where its Russian does not ask for them (`WORD`, `CASE`). Other values are still built with `Dm.text`: a phobia's name in the DSM book, a fax's notice, names of docks and shuttles, a heretic's ascension check.
- The stat panel, the lobby and the escape menu are found by their English only.

**Done (2026-12-24): what a Russian run showed after the texts put together from picked words.** What was found and done:
- **The dead in a mood** ("Я видел, как assistant умер"): the code passes the job in small letters inside "the []", and the Russian of that frame showed the value bare. It asks for the word now.
- **"blood-stained"** before a worn thing's name: `get_examine_name` joined it to the name with `jointext`, so its record was lost, and the walk over the line met "a blood-stained", which is no text. The
  two are one text (`before-name`) with two values now, so a language may put the stain after the name; the Russian of the stain is changed by hand for that.
- **"pool of blood" at the crosshair**: the kept name was there, but "pool of" was in no word file, so the frame rendered English, while the examine box found the whole name by its type. `words` collects the words of
  such names (7), four kinds of blood are written by hand in `misc/things`, and the three frames (what of what, a suffix, "dried") are three keys, for each needs its own cases.
- **The gap after an icon that grew** with every examine: only in another language, for English shows the line as it came. The text "[] " around the icon was remembered without its space too, so the next examine
  found the icon as that text and wrapped it once more. A value found so is what it was before (`I18n.Capture`).
- **The arrival line** has a key with the job as its value. **"MOTD"** has an entry; it only lacks its Russian. **An area's name** in a death hallucination arrives with its key; "Test Room" is the showroom's own area, whose
  name is written by hand.
- **The DSM book**: a phobia's name and what a scanner calls it are kept texts; its list lasts as long as the world, so the other texts with values in it (addictions) are kept too.
- **Fax notices**: the notice, its sender and "Unregistered fax ..." have keys; a name that a player gave a fax stays as typed. The title of an automatic PDA message is a text of its name and job.
- **Docks and shuttles**: `words` reads the names that the maps give them (63 in `misc/names`). A console's "In transit to ...", the cargo shuttle's place and the list of the navigation computer have keys, with the
  name as a piece (`text_of_pieces`), which a client finds by its English.
- **Lists of quirks and personalities**: quirks are a text of pieces. A personality is a text with its description and its name as values, so the sentence around the list can ask for a case (`CASE($a1, "ins")`) once the names have forms.
- **"X's laws:"** is said to admins only and stays English.
- **`--no-chat-history`** starts a client that neither loads nor saves the chat's history, for scripted checks.
- The records of the texts in a window's JSON are kept per world, as the rest is.

State: 97 new keys. Seen by tests with the Russian files, not in the game yet. Still open:
- The new keys and "MOTD" have no Russian (`build/locale/c11-to-draft.txt`).
- A dock's name inside a sentence has no cases (a piece is shown in its plain form): the sentence has to take it so ("Место: ...").
- Names of personalities have no forms in Russian, so the sentence about them cannot decline them yet.
- Names that are written by hand in types of the port's own (the showroom's "Test Room"), what a navigation beacon says on the radio, and the senders of other automatic PDA messages (citations, coupons).

**Done (2026-12-24): what a Russian run showed after stains, docks, fax notices and phobias.** What was found and done:
- **"He is wearing" in English** came from the line about bleeding, not from the stain: tg writes `<span>` twice in it and closes neither, so the box's own `<span>` had no end for the walk over the
  line (`LocaleHtml`), and the box's first line was read in bits. A tag at the start of a line that nothing closes is now kept and what follows it is read as a line. The English HTML is as before.
- **"He is bleeding from his chest!"** is one text with the limbs as a list in it; its two Russian sentences were changed by hand for that.
- **Ingredients with a count** in the crafting window have a space that breaks no line before the count; the client takes such a label apart too.
- **"LAMARR IS HUMAN"** is a line of a silicon's status tab. The stat panel is a window whose records the server collected and did not send; it sends them now, so its other lines with values are translated too.
- **"dried pool of blood"** was looked up and never shown: a thing's name is asked for before the server's answer to the hover comes, and nothing is drawn until then. The spawned pool whose hover said "пол" was not
  under the pointer: the crosshair was on bare floor beside it.
- **The cargo console** failed on a map without the cargo shuttle, and so does tg's, which reads the shuttle without a check. The console, the budget app and department orders show the shuttle as "Missing".
- **What a ban is from**: "the server", "Server", the roles that are no jobs and the antagonists' roles are in `misc/phrases` (`words` collects them), and a list of roles is a text. Four Russian sentences about lifted bans ask for the word.
- **Alt-click hints**: "Fold plane" was one of 91 that went through a helper of their file, where `assign-keys` did not see them. The file calls `I18n.T` itself now.
- **The force in an item's tooltip** is one text with its label, 12 in all, for a tooltip brings no records. **The chat settings** show a page's name as its tab does. **A navigation beacon's** radio message and the
  **senders of automatic PDA messages** (citations, coupons, the security department) have keys.
- **Windows** in another language than English become as wide as their content needs, up to one and a half times tgui's width, unless the player sized them (`TguiWindows.Widen`). The names in a vending machine's grid have two
  lines, then a smaller font, then the cut, as the names of actions have.

State: 171 new keys. Seen in the game: the examine box, the cargo console, the chemistry dispenser, the law rack and the vending machine; the rest by tests or by reading the code. Still open:
- The new keys have no Russian (`build/locale/c12-to-draft.txt`).
- The body of a coupon's PDA message: its sentences are picked from lists and take the goods by `%GOODY`.
- The fields named in the message about an edited ban are English.
- A window that the player sized keeps its size, so its words may still be cut; so may those in a list that scrolls sideways inside a window.
- A long name in the vending machine's grid can become as small as 60% of its size.

**Done (2026-12-24): the Russian guidebook.** What was found and done:
- **The wiki** (`bs.ss220.club`) is a MediaWiki (1.43) with an open API, the same calls the English download makes. Many of its pages
  have Russian titles, and the /tg/station titles lead to them by redirects. It names no licence; its main page says it is based on the
  /tg/station wiki.
- **A language names its wiki as data**, in `godot/assets/locale/<code>/guidebook.toml` (`WikiSource`; `guidebook.md`, "The wiki of a
  language"). A language without the file keeps the English wiki. The download is in a folder of its own.
- **The titles** come from the tool's new command `wiki-pages`, which asks the wiki. Of the guidebook's 324 pages 149 have a Russian page (147
  pages, for two of them answer to two titles). The other 175 fall back to English: 132 are not there, 43 are there but empty or in English.
- **The parser** needed little: the names of namespaces, the `/index.php/` addresses and the link to a file the wiki lacks are not English there.
- **The guidebook's own lines** (progress, the panel, a page's foot, the last edit) have keys; the crumbs and the foot of the game's own pages
  are shown in the language.

State: 13 new keys. Seen in the game: the download by the panel's button (147 of 147 pages), a page opened by its English title, its pictures
downloaded, a page of tables. The English fallback was checked by tests only. Still open:
- The new keys have no Russian (`build/locale/guidebook-to-draft.txt`).
- The English pages are downloaded only while the game is in English; the panel does not say so.
- 30 of the Russian pages are under "More", for that wiki gives them none of the categories the groups are made from.
- The tables of the game's own pages (Controls, Maps, Settings) are English inside.
- A link in a Russian page to a page the wiki has only in English is plain text, also when the English page is downloaded.
- The wiki's pages change: run `wiki-pages` again before a release.

**State at the end of 4.5 (2026-12-24).** 99,690 keys: 13,996 with a person's Russian, 84,693 machine drafts, 1,001 with none.
A drafting pass over the keys with no Russian answered 232 and left the rest on purpose: texts for admins and developers,
brands, formulas, key names, gibberish, what players type. Rules that the drafts of this day taught, now in the drafting
instructions: a value shown bare stays English, so a sentence asks `WORD(...)` or `CASE(...)` for a word the game picked; a
text made only of values still needs a Russian entry that asks for them (73 such entries were written); an adjective picked
before a noun has one form, so the pair stands where the nominative fits (the ion laws were written again for it).
Left of 4.5, none of it in the way of 4.6:
- Lists that the server sorts keep their English order (input lists, radial menus, quirks, fish, jobs, cameras).
- The guidebook: 175 of its 324 entries have no Russian page on the wiki and show the English one.
- A window that was open when the language changed keeps its English data until it is opened again; a window the player sized
  does not widen.
- Laws that a player's silicon states aloud, engravings and tattoos of earlier rounds, a codeword that must be said exactly
  stay as they are.
- The machine drafts are not reviewed, and one term can have two translations ("ионный шторм", "ионная буря").

**Done (2026-12-25): the guidebook in one download.** What was done:
- **The game's own pages** (Controls, Maps, Settings) are in the client's language, their tables and foot included. Their titles stay English
  in the code and are the pages' names in every language, so a bookmark or the last page is found again after a change of the language. They
  use the keys of the Settings window; 11 texts, the download's lines among them, got new keys.
- **The search** knows a page by the title the contents show and by its English title.
- **One download brings both wikis**: the Russian pages, then the /tg/station wiki's for those that have none, in the English guidebook's own
  folder, so neither language downloads a page again (`guidebook.md`, "The wiki of a language").
- **Links** in a Russian page to a page that exists only in English open it: by its English title, by a redirect of the /tg/station wiki, and by
  the title the Russian wiki gives its untranslated page (12 pages, the new table `[untranslated]` of `guidebook.toml`, written by `wiki-pages`).
- "On this page" shows an English page's headings as the page has them; some were translated by chance.

State: seen in the game from an empty folder: 147 Russian and 175 English pages in under two minutes, an English page with its own wiki's foot
line, a link from a Russian page to it, the Controls and Settings pages, and "175 of 324 guides" in English. Search by a Russian name was checked by tests
only. Still open:
- The new keys have no Russian (`build/locale/guidebook2-to-draft.txt`).
- "Delete the wiki" deleted the language's download only; since later that day it deletes the English pages with it.
- A Russian guidebook downloaded before this keeps plain text for such links until it is deleted and downloaded again.

**Done (2026-12-25): the server's cost.** MetaStation, seed 1, 30 `fiddle` bots, 8 minutes, two runs of each build, alternating:
- **A first comparison with `main` was wrong**: it showed +0.5 ms of replication per tick, +160 MB and +4 s of boot, but each server read the
  `data/persistence` of its own checkout, so one seed gave two different worlds. With fresh data folders for each run the worlds are the same,
  and replication is 3.62 against 3.58 ms, the heap at the end 2,979 against 2,940 MB (two runs of one build differ by up to 30), the boot 70 s for both.
- **What did cost: the garbage collector's pauses**, 11.5 ms per collection against 9.2. The table of kept texts (`I18n.Kept`) had 21,236
  entries after the boot, 12,115 of them pipes' names, and the collector visits each in every collection. Only 3,523 of the texts were different:
  a text made again with the same record is now the same string.
- **Before and after**: 12.0 and 8.9 ms per collection; the world step's 99th percentile 22.6 and 21.2 ms. The mean tick (9.5 and 9.2 ms) and
  the memory did not change by more than two runs of one build differ.

Still open:
- Clients in another language, chat and windows were not measured: these bots show English and do not talk.
- The server keeps every loaded key with its id and template (46,081 keys after the boot); small beside a heap of 3 GB, so left as it is.

**State of 4.6 (2026-12-25).** `main` (1.31.0, protocol 124) is merged into the branch. The full suites ran before the merge
with 43 failures, all of them tests that `main` had brought up to date; after the merge the quick suite is green but for
`BuildInfoTests.TheVersionNamesTheProtocolItSpeaks`, which waits for the release, and the 38 MetaStation tests of those 43 pass.
The server's cost is measured (the part above). Left, and the owner's: a round played in Russian with the untranslated text
collected (`--locale-misses=<file>`) and the release for protocol 125.

## 5. Recommended by the agent, not yet confirmed by the owner

- **Track a message exactly instead of comparing text.** Today the server recognises which message a part of a
  line came from by the text's value, which confuses messages with the same English and loses text joined from
  pieces. With keys a message can carry its identity from where it is made to where it is sent. To be prototyped
  first, because game logic compares these texts.
- **A glossary the checks enforce**, so one term has one translation in every file.

## 6. Open risks

- **Memory and load time** of a whole language in one bundle (about 67 MB for 60,000 messages in the trial).
- **The interface step** is the least known: how many places read a label's text back or compare it is not counted.
- **Draft quality** is unreviewed. Known weak spots: arguments that are a verb, an ending or a pronoun were left
  bare or dropped; fragments that code joins are guesses; helpers chose different words for one term in places.

## 7. State of the Russian text (2026-12-14, before conversion)

| | Human | Machine draft | Missing |
|---|---|---|---|
| Names (23,721) | 5,511 | 17,894 | 316 |
| Messages (23,472) | 4,224 | 18,146 | 1,102 |
| Interface (7,009) | 0 | 6,615 | 394 |
| Descriptions (13,495) | 1,103 | 0 | 12,392 |

The port has since added about 4,000 message calls; how many old translations still match is known after 4.2.

## 8. Sources

- BandaStation: https://github.com/ss220club/BandaStation ; its wiki: https://bs.ss220.club
- Project Fluent: https://projectfluent.org ; Linguini: https://github.com/Ygg01/Linguini
- Space Station 14's Russian (Corvax), for how a sister project writes `.ftl`: https://github.com/space-syndicate/space-station-14
