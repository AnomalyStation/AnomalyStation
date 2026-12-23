# Translating the game

Anomaly Station is written in English, and every text a player reads can be shown in another language. Russian is the
first translation. This guide is for people who improve a translation or add a new language. No programming is needed:
a language is a folder of text files.

## Where a language lives

```
godot/assets/locale/
  templates/        the English texts, generated from the code (never edited by hand)
    messages.pot      game messages
    names.pot         names of objects, mobs, areas, actions
    descriptions.pot  descriptions
    ui.pot            the interface: menus, settings, HUD, machine windows
  fonts/            fallback fonts for letters the game's pixel fonts lack
  ru/               one folder per language, named by its code
    language.toml     the language's name, plural rule and genders
    messages.po  descriptions.po  ui.po
    names.toml        names with their grammatical forms
```

The game reads these files as they are, also in a built game (`assets/locale` beside the executable). The language
appears in Settings → Gameplay → Language as soon as its folder has a `language.toml`. A text with no translation is
shown in English, so a language can be used long before it is complete.

## The files

### `language.toml`

```toml
name = "Русский"
plural = "nplurals=3; plural=(n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);"
genders = "male female neuter plural"
```

- `name`: the language's own name, as the Language list shows it.
- `plural`: gettext's `Plural-Forms` line for the language. The gettext manual lists it for every language; for one
  with a single form for 1 and another for the rest (German, Spanish) leave the line out.
- `genders`: the order of the words in a gender choice (see below). The game's own genders are `male`, `female`,
  `neuter` and `plural`. Leave the line out for a language without grammatical gender.

### The `.po` files

Standard gettext files: any PO editor opens them (Poedit is free), and so does a text editor. `msgid` is the English
text and is never changed; `msgstr` is the translation, empty when there is none.

```po
#: src/Core/Tg/game/objects/items/tools/crowbar.cs:120
msgid "You start prying [] with []..."
msgstr "Вы начинаете вскрывать [1:acc] с помощью [2:gen]..."
```

### `names.toml`

A language whose nouns change form keeps its names here, one table per English name. The first form is the plain one;
the form names are the language's own choice and are what templates ask for.

```toml
["crowbar"]
nominative = "лом"
genitive = "лома"
dative = "лому"
accusative = "лом"
instrumental = "ломом"
prepositional = "ломе"
gender = "male"
```

A language whose names do not change form can leave `names.toml` out and translate `names.pot` as `names.po`.

## Machine drafts and human text

Much of the Russian text is a machine-made draft. A draft is shown in the game like any other text, but it is marked
in the files so it can be found and reviewed:

- in a `.po` file: the flag `#, fuzzy` and the comment `# machine draft` above the entry. PO editors show fuzzy entries
  as "needs work" and clear the flag when you change the text; in a text editor, delete both lines after fixing the
  entry.
- in `names.toml`: the line `machine = "true"` in the entry. Delete it after checking the forms.

Human text taken from BandaStation carries the comment `# BandaStation: <file>`.

`stats` (below) counts human text, machine drafts and untranslated keys per file; `stats --machine` lists the drafts.

## Writing a message

A message is a template. `[]` in the English text stands for something put in when the message is shown: a name, a
number, another text. In a translation:

| Write | Meaning |
|---|---|
| `[]` | the next argument in order, as English does |
| `[1]`, `[2]` | argument 1, argument 2: use numbers when the order of the words changes |
| `[1:acc]` | the name in the form `acc`: any form of your `names.toml`, and its first letters are enough (`acc` finds `accusative`) |
| `[1:Acc]` | the same with a capital first letter, for the start of a sentence |
| `[1?он\|она\|оно\|они]` | a word chosen by the gender of argument 1, in the order of `genders` |
| `[1#лист\|листа\|листов]` | a word form chosen by the number in argument 1, by the plural rule |
| `\[` | a real bracket |

Rules that keep a translation working:

- Use every argument the English text has, and no others.
- Keep HTML tags (`<b>`, `<br>`, `<span class='notice'>`) as they are; translate only the words between them.
- English text may hold marks such as `\the`, `\a`, `\He`, `\s`: they are English grammar. Leave them out, and say the
  same with forms and choices (`\He` after argument 1 becomes `[1?Он|Она|Оно|Они]`).
- A name that the language has no forms for (a player's name) is shown as it is in every form, so write the sentence
  so that it still reads well. A verb in the present tense needs no gender.
- Text that players write (speech, radio, paper) is never translated here.

## The tool

Run from the repository root (`dotnet build tools/Anomaly.Tools.Locale` once, then):

```
dotnet run --project tools/Anomaly.Tools.Locale -- COMMAND [--lang CODE]
```

| Command | What it does |
|---|---|
| `extract` | writes the English templates from the code |
| `update` | brings every language's `.po` files up to the templates: new keys added empty, gone keys dropped |
| `stats` | per file: human text, machine drafts, untranslated |
| `check` | lists broken translations: an argument the English lacks, HTML tags that differ |

Before a pull request with translations, run `check`; it must print `no problems`.

## Adding a language

1. Make `godot/assets/locale/<code>/` and write its `language.toml`.
2. Run `update --lang <code>`: it creates the `.po` files with every key.
3. Translate. Start with `ui.po` and the names; they are what a player sees first.
4. If the pixel fonts lack your letters, put a font into `godot/assets/locale/fonts/` named after the face it stands in
   for (`Grand9K_Pixel.<anything>.ttf`), with its licence in `LICENSE.txt` there. Only fonts whose licence allows
   redistribution.
5. Start the game, choose the language in Settings, and look. Running the client with `--locale-misses=FILE` writes
   every text it showed in English to FILE when it closes.

Translations are reviewed like code: open a pull request.
