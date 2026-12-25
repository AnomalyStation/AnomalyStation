# Translating the game

Anomaly Station is written in English and can show its text in other languages. Russian is the first translation.
This guide is for people who improve a translation or add a language. No programming is needed: a translation is a set
of text files, and any text editor opens them (save them as UTF-8). The later sections are for developers and for new
languages.

## Where a language lives

```
locale/
  en/          the English text of the game
  ru/          the Russian text, the same folders and file names as en/
    game/objects/items/tools/engineering/crowbar.ftl    messages
    types/obj.item.ftl                                  names and descriptions of things
    client/Hud/OptionsPanel.ftl                         the interface: menus, settings, HUD, windows
    misc/names.ftl                                      other names
    misc/emotes.ftl                                     emote names
    misc/pronouns.ftl, zones.ftl, verbs.ftl, jobs.ftl,
      says.ftl, channels.ftl                            words the game puts into sentences
    misc/emote_messages.ftl                             what an emote shows: "laughs."
    misc/speech.ftl                                     what animals and robots say and do: "Woof!"
    misc/messages.ftl                                   whole messages from the game data: moods, quirks, reactions
    misc/labels.ftl                                     other interface labels
godot/assets/locale/
  ru/
    language.toml    the language's own name, genders and keyboard layout
    guidebook.toml   the wiki the in-game guidebook downloads its guides from in this language
  fonts/             fonts for letters the game's pixel fonts lack
```

To translate a text, search `locale/en` for its English words. The translation goes into the file with the same
path under `locale/ru`, with the same key.

English is a language too. The game reads its English text from `locale/en`. To change a sentence, edit it there and
restart: nothing has to be rebuilt. Restart the game to see edits to a translation, too.

A text with no translation is shown in English, so a language can be used before it is complete.

## The message files

The `.ftl` files use [Project Fluent](https://projectfluent.org/fluent/guide/). An entry is `key = text`:

```ftl
# locale/en/game/objects/items/tools/engineering/crowbar.ftl
cannot-pry-open = cannot pry open!

# locale/ru/game/objects/items/tools/engineering/crowbar.ftl
# machine draft
cannot-pry-open = нельзя вскрыть!
```

A line that starts with `#` is a comment. A long text continues on indented lines.

**Never change a key, and do not invent one.** A key comes from the English file and stays the same even when the
English text changes. A translation under a key that English does not have is never shown, and `check` reports it.

### Arguments

`{ $a1 }`, `{ $a2 }` and so on stand for what the game puts in: a name, a number, another text. The numbers follow the
order in which the game gives the values, so a translation can put them in any order.

```ftl
# English
new-progress-made-for = New progress made for { $a1 }: <B>{ $a2 }!</B>
# Russian
new-progress-made-for = Новый прогресс для { CASE($a1, "gen") }: <B>{ $a2 }!</B>
```

Keep HTML tags such as `<B>` and `<span class='notice'>`, and keep words like `%NAME%` (`%` on both sides). Translate
only the text around them.

### Spaces and brackets

Fluent drops spaces at the start of a text, and at the end. Where one is needed, write it in quotes:

```ftl
has-called-the-shuttle-at = {" "}вызвал шаттл в { CASE($a1, "pre") }.
```

`{""}` means "nothing". English entries write a square bracket that is real text with a backslash, as in `\[ghost\]`.
In a translation write it without one, `[ghost]`: a backslash there would be shown.

### Grammatical case

`CASE($a1, "acc")` puts a name in a grammatical case. The forms are `gen`, `dat`, `acc`, `ins` and `pre` (genitive,
dative, accusative, instrumental, prepositional). A name with no such form is shown in its plain form. A bare
`{ $a1 }` shows the plain form too.

`CAPITALIZE(...)` gives the first letter a capital, for the start of a sentence.

### Gender

`GENDER($a1)` gives the gender of what `$a1` names. Use it to choose a word ending:

```ftl
restocked = { CAPITALIZE(CASE($a1, "nom")) } пополнен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
```

The line marked `*` is used when no other line fits. Every choice needs one.

### Plurals

A number can choose the word form. The words in square brackets are the standard Unicode plural categories of your
language (such as `one`, `few`, `many`, `other`):

```ftl
initializations-complete-within-second = Инициализация завершена за { $a1 } { $a1 ->
        [one] секунду
       *[few] секунды
        [many] секунд
    }!
```

The choice works only when the game sends a number. If it sends the count as text, the `*` line is used.

### English grammar marks

English texts may contain marks such as `\the`, `\a` or `\s`. They are English grammar. Leave them out of a
translation and say the same with cases and choices.

## Names and descriptions

Each kind of thing has its own entries in `types/`. The name is one entry, and the description is another with
`--desc` at the end:

```ftl
# locale/en/types/obj.item.ftl
obj-item-crowbar = pocket crowbar
obj-item-crowbar--desc = A small crowbar. This handy tool is useful for lots of things, such as prying floor tiles or opening unpowered doors.

# locale/ru/types/obj.item.ftl
obj-item-crowbar = карманный лом
    .gen = карманного лома
    .dat = карманному лому
    .acc = карманный лом
    .ins = карманным ломом
    .pre = карманном ломе
    .gender = male
```

The text after `=` is the plain form. The indented lines are what `CASE` and `GENDER` in messages read. `.gender` must
be one of the genders listed in `language.toml`. English names have no forms. If your language does not change nouns,
leave the forms out.

`misc/names.ftl` holds names that have no type entry yet. It works the same way.

Some names are made while the game runs, and are messages in the file of the code that makes them: "broken bottle", "Ann's ID
Card (Assistant)". They have forms too, with the values in them. Such a name can take its gender from the thing inside it:

```ftl
# English: { $a1 } ({ $a2 })
text = { $a1 } ({ WORD($a2) })
    .gen = { CASE($a1, "gen") } ({ WORD($a2) })
    .acc = { CASE($a1, "acc") } ({ WORD($a2) })
    .gender = { GENDER($a1) }
```

### Words inside sentences

The game also puts small words into its sentences: a pronoun ("he"), a part of the body ("left arm"), an attack verb
("slashes"), a job ("Assistant"), how something is said ("whispers"), a radio channel ("Common"). They are in
`misc/pronouns.ftl`, `zones.ftl`, `verbs.ftl`, `jobs.ftl`, `says.ftl` and `channels.ftl`, with forms and a gender like names:

```ftl
# locale/ru/misc/zones.ftl
left-arm = левая рука
    .acc = левую руку
    .gender = female
```

A plain `{ $a2 }` shows such a word in English, because the game cannot tell it from something a player wrote. Say in the
translation that it is a word:

| Write | Get |
|---|---|
| `{ WORD($a2) }` | the word in your language: "левая рука" |
| `{ CASE($a2, "acc") }` | one of its forms: "левую руку" |
| `{ GENDER($a2) -> ... }` | a choice by its gender: of "he" it is `male` |

```ftl
# English: { $a1 } { $a2 } { $a3 } in the { $a4 }!
hits-in-the = { $a1 } { WORD($a2) } { CASE($a3, "acc") } в { CASE($a4, "acc") }!
```

- An attack verb must be one that takes its target in the same form in every sentence. In Russian that is the accusative.
- Keep the plain quotation marks `"` around what is said: the client finds the words by them (`misc/says.ftl` has the verbs, `game/say.ftl` the line).
  What a player says is never translated, whatever the sentence asks for.
- Leave out words your language does not need, such as "is", "has" or the ending "s". The Russian files have no entry for them.
- For a word that is in none of these files, such as "open" or "on", choose by the English word:
  `{ $a1 -> [open] открыта *[closed] закрыта }`.

A name the language has no entry for (a player's name, for example) stays as it is in every case. Write sentences so
that they still read well then.

## Machine drafts and human text

Much of the Russian text is an unreviewed machine draft. A comment above the entry tells its state:

| Comment | Meaning |
|---|---|
| `# machine draft` | made by AI, nobody has checked it |
| `# BandaStation: <file>` | human text taken from the BandaStation project |
| `# needs review: the English was "..."` | the English changed after this was translated |

When you have checked a draft, **delete its `# machine draft` line**. The tool counts an entry without that line as
human text. For `# needs review`, compare the old English in the comment with the current text in `locale/en`, fix the
translation, then delete the line.

## Interface text

The interface works as the messages do. Its files are in `client/`, one for each code file that shows the text, so the
texts of one window or settings page are together:

```ftl
# locale/en/client/ConnectScreen.ftl
cancel = Cancel

# locale/ru/client/ConnectScreen.ftl
# machine draft
cancel = Отмена
```

A text with no arguments is found by its English when it is drawn. So if two files have the same English text without
arguments, the game may show one of the two translations in both places: give both the same translation.

`misc/labels.ftl` holds labels that have no file under `client/` yet: values the server sends, such as a criminal
status, and some fixed texts. `misc/emotes.ftl` holds the names of emotes.

## The tool

Run it from the repository folder. You need the .NET 10 SDK.

```sh
dotnet run --project tools/Anomaly.Tools.Locale -- stats
dotnet run --project tools/Anomaly.Tools.Locale -- check --lang ru
```

Before a pull request, run `check` and `stats`. `check` must report no problems.

| Command | What it does |
|---|---|
| `stats` | counts human text, machine drafts and missing text |
| `check` | finds broken translations: invalid Fluent, unknown keys or arguments, different HTML tags or `%` words, words that mix alphabets, wrong forms or genders |
| `update` | brings translations up to date with English (see below) |
| `draft-export` | writes the untranslated entries as numbered lists into `build/locale/drafts` |
| `draft-apply` | puts the answered lists back, marked as machine drafts; `--replace` also changes entries that have a translation |
| `words` | for developers: adds new attack verbs, body parts, jobs, say verbs, radio channels and emote texts of the game's data to `misc/verbs.ftl`, `misc/zones.ftl`, `misc/jobs.ftl`, `misc/says.ftl`, `misc/channels.ftl` and `misc/emote_messages.ftl`, what animals and robots say to `misc/speech.ftl`, whole messages of the data to `misc/messages.ftl`, and labels that windows get from the data (program names, access names, design categories, vending advertisements and the like) to `misc/labels.ftl` |
| `unkeyed` | for developers: lists the messages that the code shows to a player with no key; `--wrap` prepares them for `assign-keys` |
| `pieces` | lists the messages that get an English word from the code, for `draft-export --keys` |
| `assign-keys` | for developers: gives new text in the code a key and writes it into `locale/en`; `--client` does it for the interface |
| `wiki-pages` | asks the wiki named in the language's `guidebook.toml` what it calls the guidebook's pages, and writes their titles there; it uses the network |
| `import-banda` | does not work at the moment |

`--lang CODE` limits `update`, `stats` and `check` to one language. The two draft commands use `ru` without it.

`check` does not notice an argument you left out, so compare with the English yourself.

`update` does two things:

- moves translations whose key is gone to `locale/<code>/_obsolete/`;
- marks `# needs review` where the English differs from the last commit. Use `--since REF` to compare with another
  commit or branch, for example `update --since main`.

Translations are reviewed like code: open a pull request.

## Editing the English text (developers)

Edit the text in `locale/en`, both for messages and for names and descriptions. Then run `update`, so that the other
languages are marked for review.

- **Names can affect the game.** The code compares some names, for example a landmark called `start`. Changing such a
  name changes behaviour, and no build error tells you.
- Keep the marks `\improper`, `\proper`, `\the`, `\a` and the escaped brackets `\[`.
- An English entry is plain text with `{ $a1 }` arguments and quoted text such as `{" "}`. Choices and functions are
  not allowed: such an entry is skipped and reported.
- Do not add or delete entries under `locale/en/types` by hand. The type generator does that. It keeps your edits to
  the text of existing entries.
- A built server has its own copy of `locale/en` beside the program. Edit that one and restart the server.

## Adding interface text (developers)

Write the text in the client's code as a plain English string, then run `assign-keys --client`. It gives each shown text
a key, writes the English into `locale/en/client/` and changes the code to name the key: `Tx.cancel.Text`, or
`Loc.T(Tx.connecting_to, host, port)` for a text with values. Look at the diff before you commit it.

`build/locale/client-left.txt` lists the strings the tool left alone, each with the reason. If one of them is shown to
the player, change the code so that the tool can see it, or add its English to `locale/en/misc/labels.ftl`.

**Some shown labels are also used by the code.** A label may be sent to the server, or compared in the code with a fixed
string. Changing its English in `locale/en/client` breaks that, and no build error tells you. Before you change a short
label, search the code for it. The entries marked `pattern` in `client-left.txt` are labels the code matches this way.
The English in `misc/labels.ftl` is also written in the code or sent by the server: change both together, or the
translation is no longer found. Translations are always safe to change.

## Adding a language

1. Make `godot/assets/locale/<code>/language.toml`. The folder name is the language code, such as `de`. The Russian
   file is:

   ```toml
   name = "Русский"
   genders = "male female neuter plural"
   layout = "йцукенгшщзхъфывапролджэячсмитьбю"
   layout_latin = "qwertyuiop[]asdfghjkl;'zxcvbnm,."
   ```

   - `name`: the language's own name, as the language list shows it.
   - `genders`: what `.gender` may be. Leave it out if your language has no grammatical gender.
   - `layout` and `layout_latin`: for a non-Latin keyboard, your letters and the Latin keys in the same places, so
     that radio channel keys work without switching the layout. The two must be the same length. Otherwise leave
     both out.

2. Make the folder `locale/<code>/`. `update` does not create its files: add a file with the same path as in `locale/en` and
   write only the entries you translate. Do not copy English text into it, or it counts as translated.
   `stats` shows how much is missing, and `draft-export --lang <code>` lists it.
3. Start with the interface (`client/`) and the names: players see them first.
4. If the pixel fonts lack your letters, add a `.ttf` font to `godot/assets/locale/fonts/`, named after the font it
   stands in for (for example `Pixellari.<anything>.ttf`). Note its licence in `LICENSE.txt` there; the licence must
   allow redistribution.
5. If there is a Space Station 13 wiki in your language that runs on MediaWiki, the guidebook can download its guides from
   it. Make `godot/assets/locale/<code>/guidebook.toml` with the wiki's `name`, `host` and `articles` (what comes before a
   page's title in its address, such as `/index.php/`), and `licence` and `licence_url` if the wiki states a licence. Then
   run `wiki-pages --lang <code>`, which adds the titles of its pages. Never copy the wiki's text or pictures into the game.
   Pages your wiki does not have are downloaded from the English /tg/station wiki. Without this file the guidebook uses only that one.
6. Start the game and choose the language in the settings. The option `--locale-misses=FILE` (with a full path) writes
   the texts that had no translation to FILE, one a line, when the game closes.

## Not translated yet

- Most descriptions have no Russian text.
- Some names and descriptions are set by the game's code, some of them while it runs. These have no type entry.
- Some text still appears in English, for example the messages shown when you join.
- What players write (speech, radio, paper) is never translated.
