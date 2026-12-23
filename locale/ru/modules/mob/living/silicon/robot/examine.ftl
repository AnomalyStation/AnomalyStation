# machine draft
currently-type-cyborg = { WORD($a1) } сейчас киборг <b>типа { $a2 }</b>.
# machine draft
holding = { WORD($a1) } держ{ GENDER($a1) ->
        [plural] ат
       *[other] ит
    } { $a2 } { CASE($a3, "acc") }.
# machine draft
look-slightly-dented = { WORD($a1) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } слегка помят{ GENDER($a1) ->
        [female] ой
        [neuter] ым
        [plural] ыми
       *[male] ым
    }.
# machine draft
look-severely-dented = { WORD($a1) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } сильно помят{ GENDER($a1) ->
        [female] ой
        [neuter] ым
        [plural] ыми
       *[male] ым
    }!
# machine draft
look-slightly-charred = { WORD($a1) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } слегка обугленн{ GENDER($a1) ->
        [female] ой
        [neuter] ым
        [plural] ыми
       *[male] ым
    }.
# machine draft
look-severely-burnt-and-heat-warped = { WORD($a1) } сильно обгорел{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[male] {""}
    } и деформирован{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[male] {""}
    } жаром!
# machine draft
look-barely-operational = { WORD($a1) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } еле работающ{ GENDER($a1) ->
        [female] ей
        [neuter] им
        [plural] ими
       *[male] им
    }.
# machine draft
covered-in-water = { WORD($a1) } покрыт{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[male] {""}
    } водой.
# machine draft
coated-in-something-flammable = { WORD($a1) } покрыт{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[male] {""}
    } чем-то горючим.
# machine draft
cover-is-open-and-the-power-cell = { WORD($a1) } крышка открыта, и батарея установлена.
# machine draft
cover-is-open-and-the-power-cell-2 = { WORD($a1) } крышка открыта, а элемент питания отсутствует.
# machine draft
cover-is-closed = { WORD($a1) } крышка закрыта
# machine draft
though-you-may-unlock-it = , хотя <a href='byond://?src={ $a1 };unlock_self=1'>вы можете его разблокировать</a>
# machine draft
and-looks-unlocked = , и выглядит разблокированным
# machine draft
battery-indicator-is-blinking-red = { WORD($a1) } индикатор батареи мигает красным!
# machine draft
do-nt-seem-to-be-responding = { WORD($a1) } не отвеча{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    }.
# machine draft
appear-to-be-an-active-ai-shell = { WORD($a1) }, похоже, активная оболочка ИИ.
# machine draft
appear-to-be-an-empty-ai-shell = { WORD($a1) }, похоже, пустая оболочка ИИ.
# machine draft
appear-to-be-in-stand-by-mode = { WORD($a1) } наход{ GENDER($a1) ->
        [plural] ятся
       *[other] ится
    } в режиме ожидания.
# machine draft
look-like-its-system-is-corrupted-and = { WORD($a1) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } так, будто { GENDER($a1) ->
        [female] её
        [neuter] его
        [plural] их
       *[male] его
    } система повреждена и требует перезагрузки.
# machine draft
cyborg = киборг
