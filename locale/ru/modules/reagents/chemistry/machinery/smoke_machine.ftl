# machine draft
panel = { $a1 ->
        [Close] Закрыть панель
       *[Open] Открыть панель
    }
# machine draft
nchor = { $a1 ->
        [Una] Открепить
       *[A] Закрепить
    }
# machine draft
reagent-capacity = Ёмкость реагентов <b>{ $a1 }/{ $a2 }</b>.
# machine draft
operating-at-efficiency = Работает с эффективностью <b>{ $a1 }%</b>.
# machine draft
its-maintenance-panel-can-be = { $a2 ->
        [closed] Техническую панель можно <b>привинтить</b> на место.
       *[open] Техническую панель можно <b>отвинтить</b>.
    }
# machine draft
it-can-be-apart = Его можно разобрать <b>ломом</b>.
# machine draft
it-can-be-loose = Можно <b>открутить</b> от пола.
# machine draft
it-needs-to-be-in-place-to = Чтобы работать, нужно <b>прикрутить</b> на место.
# machine draft
you-transfer-units-of-the-solution-to = Вы переливаете { $a1 } { $a1 ->
        [one] единицу
       *[few] единицы
        [many] единиц
    } раствора в { CASE($a2, "acc") }.
# machine draft
turn-off-first = сначала выключите!
# machine draft
deconstruct = Разобрать
# machine draft
inject-reagents = Залить реагенты
