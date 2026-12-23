# machine draft
currently-type-cyborg = { CAPITALIZE(CASE($a1, "nom")) } сейчас киборг <b>типа { $a2 }</b>.
# machine draft
holding = { CAPITALIZE(CASE($a1, "nom")) } держит { $a2 } { CASE($a3, "acc") }.
# machine draft
look-slightly-dented = { CAPITALIZE(CASE($a1, "nom")) } выгляд{ $a2 } слегка помятым.
# machine draft
look-severely-dented = { CAPITALIZE(CASE($a1, "nom")) } выгляд{ $a2 } сильно помятым!
# machine draft
look-slightly-charred = { CAPITALIZE(CASE($a1, "nom")) } выглядит слегка обугленным{ $a2 }.
# machine draft
look-severely-burnt-and-heat-warped = { CAPITALIZE(CASE($a1, "nom")) } сильно обгорел{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } и деформирован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } жаром!
# machine draft
look-barely-operational = { CAPITALIZE(CASE($a1, "nom")) } выглядит еле работающим{ $a2 }.
# machine draft
covered-in-water = { CAPITALIZE(CASE($a1, "nom")) } покрыт{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } водой.
# machine draft
coated-in-something-flammable = { CAPITALIZE(CASE($a1, "nom")) } покрыт чем-то горючим.
# machine draft
cover-is-open-and-the-power-cell = Крышка { CASE($a1, "gen") } открыта, и батарея установлена.
# machine draft
cover-is-open-and-the-power-cell-2 = Крышка { CASE($a1, "gen") } открыта, а элемент питания отсутствует.
# machine draft
cover-is-closed = крышка { CASE($a1, "gen") } закрыта
# machine draft
though-you-may-unlock-it = , хотя <a href='byond://?src={ $a1 };unlock_self=1'>вы можете его разблокировать</a>
# machine draft
and-looks-unlocked = , и выглядит разблокированным
# machine draft
battery-indicator-is-blinking-red = Индикатор батареи { CASE($a1, "gen") } мигает красным!
# machine draft
do-nt-seem-to-be-responding = { CAPITALIZE(CASE($a1, "nom")) } не отвечает.
# machine draft
appear-to-be-an-active-ai-shell = { CAPITALIZE(CASE($a1, "nom")) }, похоже, активная оболочка ИИ.
# machine draft
appear-to-be-an-empty-ai-shell = { CAPITALIZE(CASE($a1, "nom")) }, похоже, пустая оболочка ИИ.
# machine draft
appear-to-be-in-stand-by-mode = { CAPITALIZE(CASE($a1, "nom")) } находится в режиме ожидания.
# machine draft
look-like-its-system-is-corrupted-and = { CAPITALIZE(CASE($a1, "nom")) } выглядит так, будто { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } система повреждена и требует перезагрузки.
# machine draft
cyborg = киборг
