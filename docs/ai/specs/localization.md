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
- **The word files**: `misc/pronouns`, `misc/zones`, `misc/verbs`, `misc/jobs`, `misc/says` and `misc/channels` hold the small words code
  passes into sentences (a pronoun, a body zone, an attack verb, a job's title and its superiors, a say verb, a radio channel). Their entries have forms and a gender as names have. A translation asks for
  them with a function (3.5); they never translate a whole text.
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

A line above a head (`RunechatMessage.Record`) carries the record of its text when its words are the game's.

The answer to a hover carries the record of the name at the crosshair (`ContextHintsMessage.NameRecord`) and of the labels of what a click
would do (`LabelRecords`), for the same clients.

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
- Text that arrives with no key (labels in window data, a mob's name tag, an item's name in a storage) is still found by its
  English text; each such channel gets keys in step 4.5.

### 3.6 The tool (`tools/Anomaly.Tools.Locale`)

| Command | What it does |
|---|---|
| `assign-keys` | Gives every `I18n.T("English", ...)` a key, writes its text into `en`, rewrites the call. The one-time rewrite, and the step after new code is written. Same text in one file shares a key. |
| `update` | Brings every language up to `en`: new keys listed as missing, a changed English text marks its translation `needs review` and keeps it, a removed key's translation is moved to an `obsolete` file, never deleted silently. |
| `stats`, `check` | Coverage by human text, machine drafts and missing; broken entries (unknown arguments, HTML tags or `%TOKENS` that differ, mixed scripts, a term outside the glossary). `check` also runs in the test suite. |
| `draft-export`, `draft-apply` | Lists for drafting and their return, marked as machine drafts. `--keys FILE` lists chosen keys with the Russian they have and their call sites; `--replace` puts an answer over a translation that is there. `--name` names the lists. |
| `words` | Adds to `misc/verbs`, `misc/zones`, `misc/jobs`, `misc/says`, `misc/channels` and `misc/emote_messages` the attack verbs, zone names, job titles, say verbs, radio channels and emote texts of the types' data that they lack: run after the types are generated anew. |
| `pieces` | Lists the messages whose call passes a bare English word (`build/locale/pieces.txt`), for `draft-export --keys`. |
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
  sixty sentences lose a detail or still show such a value; each needs a key, or one sentence per case, in code.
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
- Not in the word files: the verbs of petting and pushing animals (`response_help_continuous` and its kin, 140 texts).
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
- **Names outside the examine box, messages and the crosshair**: a mob's name tag, an item in a storage's grid or in a hand, and
  window data are sent as English text only and found by it, so a name with values shows in English there. The replicated
  name would need a record beside it (`NetField.Name`, every snapshot), which is not small.
- **Copies lose the record**: `Dm.text("[]", name)`, `replacetext`, `capitalize`, `+`. About 50 names are set so.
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
