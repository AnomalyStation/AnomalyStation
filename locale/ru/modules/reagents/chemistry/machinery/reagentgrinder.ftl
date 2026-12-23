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
# BandaStation: code/game/machinery/recharger.dm
youre-too-far-away-to-examine-s = Вы слишком далеко, чтобы рассмотреть содержимое и дисплей { CASE($a1, "gen") }!
# BandaStation: code/modules/reagents/chemistry/machinery/reagentgrinder.dm
currently-holding = Сейчас содержит:
# machine draft
text = { $a1 } { $a2 }
# BandaStation: code/modules/reagents/chemistry/machinery/reagentgrinder.dm
filled-to-capacity = Наполнен на <b>{ $a1 }%</b> вместимости.
# machine draft
a-beaker-of-u-capacity-is-present = Присутствует мензурка вместимостью <b>{ $a1 }u</b>. Содержит:
# machine draft
u-of = { $a1 }u { CASE($a2, "gen") }
# BandaStation: code/modules/food_and_drinks/machinery/stove.dm
nothing = Ничего.
# machine draft
with-empty-hand-to-remove-beaker = <b>ПКМ</b> пустой рукой, чтобы снять мензурку.
# BandaStation: code/modules/reagents/chemistry/machinery/reagentgrinder.dm
its-missing-a-beaker = Нет мензурки.
# machine draft
you-can-drag-a-storage-item-to = Вы можете перетащить предмет-хранилище, чтобы высыпать его содержимое в измельчитель.
# machine draft
it-can-be-loose = Можно <b>открутить</b> от пола.
# machine draft
needs-to-be-in-place-to-work = Чтобы работать, нужно <b>прикрутить</b> на место.
# machine draft
its-maintenance-panel-can-be = { $a2 ->
        [closed] Техническую панель можно <b>привинтить</b> на место.
       *[open] Техническую панель можно <b>отвинтить</b>.
    }
# machine draft
it-can-be-apart = Его можно разобрать <b>ломом</b>.
# machine draft
you-cannot-grind-juice-into-reagents = Нельзя измельчить или выжать { CASE($a1, "acc") } в реагенты!
# machine draft
is-too-big-to-fit-into = { CAPITALIZE(CASE($a1, "nom")) } слишком велик{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    }, чтобы поместиться в { CASE($a2, "acc") }.
# machine draft
was-loaded-into = { CAPITALIZE(CASE($a1, "nom")) } загружен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } в { CASE($a2, "acc") }.
# machine draft
you-add-to = Вы добавляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
no-items-were-added = Предметы не были добавлены.
# machine draft
items-were-added-from-to = { CAPITALIZE($a1) } предметов добавлено из { CASE($a2, "gen") } в { CASE($a3, "acc") }.
# machine draft
was-added-to = { CAPITALIZE(CASE($a1, "nom")) } добавлен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } в { CASE($a2, "acc") }.
# machine draft
you-must-drag-dump-contents-of-into = Нужно перетащить и вывалить содержимое { CASE($a1, "gen") } в { CASE($a2, "acc") }.
# machine draft
you-dumped-items-from-into = Вы высыпаете { $a1 } { $a1 ->
        [one] предмет
       *[few] предмета
        [many] предметов
    } из { CASE($a2, "gen") } в { CASE($a3, "acc") }.
# machine draft
attempts-to-grind-as-many-pieces-of = { CAPITALIZE(CASE($a1, "nom")) } пытается перемолоть как можно больше кусков { CASE($a2, "gen") }.
# machine draft
drag-this-item-onto-to-dump-its = Перетащите этот предмет на { CASE($a1, "acc") }, чтобы высыпать содержимое, или опустошите его, чтобы измельчить сам контейнер.
# machine draft
shorts-out-as-it-tries-to-juice = { CAPITALIZE(CASE($a1, "nom")) } коротит при попытке выжать сок из { CASE($a2, "gen") } и возвращает всё обратно в хранилище.
# machine draft
shorts-out-as-it-tries-to-grind = { CAPITALIZE(CASE($a1, "nom")) } коротит при попытке измельчить { CASE($a2, "acc") } и возвращает всё обратно в хранилище.
# machine draft
still-operating = ещё работает!
# machine draft
deconstruct = Разобрать
# machine draft
insert-beaker = Вставить мензурку
# machine draft
insert-item = Вставить предмет
# machine draft
remove-beaker = Вынуть мензурку
# machine draft
replace-beaker = Заменить мензурку
# machine draft
transfer-contents = Переложить содержимое
