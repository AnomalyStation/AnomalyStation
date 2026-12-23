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
- A type's name and description are keyed by the type that declares them.

### 3.2 Files

`locale/<code>/` at the repository root, shared by the server and the client, one `.ftl` file per group, mirroring
the code tree. Small files keep the edits of different sessions apart and put a file's texts in one place.

```ftl
# locale/en/game/objects/items/tools/crowbar.ftl
you-start-prying-with = You start prying { $a1 } with { $a2 }...

# locale/ru/game/objects/items/tools/crowbar.ftl
you-start-prying-with = Вы начинаете вскрывать { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }...

# locale/ru/types/obj.item.ftl
obj-item-crowbar = лом
    .gen = лома
    .acc = лом
    .ins = ломом
    .gender = male
    .desc = Небольшой лом.
```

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
- `I18n.T(string, ...)` stays only for text that has no key yet (text held in data and passed on); the tool lists
  such calls. A text made that way is never recorded for the wire.
- An English text is read by Linguini's parser (`TextGroup.Parse`) into a `Dm.text` template: `{ $a1 }` becomes
  `[]`, quoted text (`{" "}`, `{"{"}`, `{"\u000A"}`) its characters. A selector, a function or a reference in an
  English text is an error: the entry is skipped and reported.
- The server's package carries `locale/en` beside the program (`tools/build-server.sh`).

### 3.4 On the wire

A keyed line (`KeyedText`, protocol 125) names each recognised part of a chat line or balloon alert by the hash of
its key and gives the argument values: a name with the atom's gender and, when the name is its type's own, the
type; a number; a text with its own key; raw text that is never translated. The server sends this only to clients
that asked for it (one flag per session that says nothing about the language) and records what it needs only while
such a client is connected.

### 3.5 On the client

- One `FluentBundle` per language with the functions `CASE(name, form)`, `GENDER(arg)`, `CAPITALIZE(text)`. A name's
  forms and gender are the attributes of its entry; a name with no entry is shown as it is in every form.
- A keyed part is rendered by the language's message; a language that lacks the message shows English.
- The interface is translated through Godot's translation server as now, until its own step (4.4) gives its
  strings keys.
- Text that arrives with no key (labels in window data, hint labels, names set at run time) is still found by its
  English text; each such channel gets keys in step 4.5.

### 3.6 The tool (`tools/Anomaly.Tools.Locale`)

| Command | What it does |
|---|---|
| `assign-keys` | Gives every `I18n.T("English", ...)` a key, writes its text into `en`, rewrites the call. The one-time rewrite, and the step after new code is written. Same text in one file shares a key. |
| `update` | Brings every language up to `en`: new keys listed as missing, a changed English text marks its translation `needs review` and keeps it, a removed key's translation is moved to an `obsolete` file, never deleted silently. |
| `stats`, `check` | Coverage by human text, machine drafts and missing; broken entries (unknown arguments, HTML tags or `%TOKENS` that differ, mixed scripts, a term outside the glossary). `check` also runs in the test suite. |
| `draft-export`, `draft-apply` | Lists for drafting and their return, marked as machine drafts. |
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
| 4.4 | **Interface by key**: the client's own strings and the window files | 2-4 days |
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
5. **Names and descriptions** move to Fluent entries keyed by type, forms as attributes. The client still needs to
   find a name it holds only as English text (name tags, tooltips), so it keeps an index from the English name to
   the entry. Whether the English of names moves into `en` files is the unconfirmed recommendation of section 5.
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
   conversion of its bracket syntax is in the history, commit 0a3f6c032), part 5, and the guide.
6. **The interface drafts stay in `ui.po` until 4.4**: a Fluent entry needs an id, and the interface strings get
   theirs in that step. So the `.po` reader is removed in 4.4, not here; everything else of the first design
   (`NamesFile`, `PluralRule`, `LocaleTemplate`, the templates folder) goes when its data is converted.

## 5. Recommended by the agent, not yet confirmed by the owner

- **Track a message exactly instead of comparing text.** Today the server recognises which message a part of a
  line came from by the text's value, which confuses messages with the same English and loses text joined from
  pieces. With keys a message can carry its identity from where it is made to where it is sent. To be prototyped
  first, because game logic compares these texts.
- **A glossary the checks enforce**, so one term has one translation in every file.
- **Names and descriptions in `en` files too.** Their English comes from tg's source through the type generator;
  keying their translations by type needs no change there, but editing an English name without regenerating means
  changing the generator's output. A separate step, after 4.3.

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
