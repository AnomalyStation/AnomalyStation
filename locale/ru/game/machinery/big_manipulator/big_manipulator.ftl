# machine draft
nchor = { $a1 ->
        [Una] Открепить
       *[A] Закрепить
    }
# machine draft
panel = { $a1 ->
        [Close] Закрыть
       *[Open] Открыть
    } панель
# machine draft
is-activated = { CAPITALIZE(CASE($a1, "nom")) } активирован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
is-locked-behind-id-authentication = { CAPITALIZE(CASE($a1, "nom")) } заперт{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } за аутентификацией по ID!
# machine draft
isnt-attached-to-the-ground = { CAPITALIZE(CASE($a1, "nom")) } не прикреплён к земле!
# machine draft
you-can-see-a-poor-buckled-to = Вы видите, как бедняга { $a1 } пристёгнут к { CASE($a2, "dat") }. Интересно, достаточно ли ему платят.
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
activated = активирован
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
anchor-first = нужно прикрутить к полу!
# BandaStation: code/__HELPERS/roundend.dm
deactivated = деактивирован
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
disk-inserted = диск вставлен
# machine draft
interrupted = прервано
# machine draft
loaded = заряжено
# BandaStation: code/game/machinery/slotmachine.dm
no-power = нет энергии!
# machine draft
task-limit-reached = достигнут лимит задач!
# machine draft
overloaded = перегрузка
# machine draft
turn-it-off-first = сначала выключите!
# machine draft
successfully-locked = успешно заблокировано
# machine draft
locked-by-another-id = заблокировано другой ID-картой
# machine draft
successfully-unlocked = успешно разблокировано
# machine draft
trying-to-unbuckle = отстёгивание...
# machine draft
unbuckled = отстёгнуто
# machine draft
too-smart = слишком умное!
# machine draft
trying-to-buckle = пристёгивание...
# machine draft
buckled = пристёгнуто
# machine draft
unresponsive = не отвечает!
# machine draft
stopping-in-progress = идёт остановка!
# machine draft
tasking-index-reset = индекс задач сброшен
# machine draft
disk-ejected = диск извлечён
# machine draft
disk-dropped = диск выпал
# machine draft
disk-protected = диск защищён
# machine draft
cleared = очищено
# machine draft
written = записано
# machine draft
deconstruct = Разобрать
# machine draft
interact-with-wires = Заняться проводами
# machine draft
open-ui = Открыть интерфейс
# machine draft
rotate-clockwise = Повернуть по часовой стрелке
# machine draft
toggle = Переключить
# machine draft
eject-disk = Извлечь диск
