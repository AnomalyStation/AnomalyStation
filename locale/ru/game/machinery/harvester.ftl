# machine draft
auto-autopsy = авто-вскрытие
# machine draft
you-change-s-output-settings-setting-the = Вы меняете настройки вывода { CASE($a1, "gen") }, задавая выход { $a2 }.
# machine draft
subject-may-not-have-abiotic-items-on = На субъекте не должно быть абиотических предметов.
# machine draft
subject-is-not-organic = Субъект не органический.
# machine draft
subject-is-still-alive = Субъект всё ещё жив.
# machine draft
is-about-to-be-ground-up-by = { CAPITALIZE(CASE($a1, "nom")) } вот-вот будет измельчён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } неисправным комбайном для органов!
# machine draft
gruesome = Жуть!
# machine draft
begins-warming-up = { CAPITALIZE(CASE($a1, "nom")) } начинает разогреваться!
# machine draft
initializing-harvest-protocol = Инициализация протокола сбора урожая.
# machine draft
protocol-interrupted-aborting-harvest = Протокол прерван. Сбор урожая отменён.
# machine draft
subject-has-been-successfully-harvested = Сбор материала у субъекта завершён успешно.
# machine draft
is-currently-occupied = { CAPITALIZE(CASE($a1, "nom")) } сейчас занят{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
must-be-closed-to-its-maintenance-hatch = { CAPITALIZE(CASE($a1, "nom")) } должен быть закрыт, чтобы { $a2 ->
         [open] открыть
        *[close] закрыть
    } его люк техобслуживания!
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
close = перекрыть
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# machine draft
lifesign-scanners-overloaded = сканеры признаков жизни перегружены
# BandaStation: code/modules/bitrunning/netpod/container.dm
emerges-from = { CAPITALIZE($a1) } покидает { CASE($a2, "acc") }!
# BandaStation: code/modules/bitrunning/netpod/container.dm
you-climb-out-of = Вы выбираетесь из { CASE($a1, "gen") }!
# machine draft
is-active-and-cant-be-opened = { CAPITALIZE(CASE($a1, "nom")) } активен и не может быть открыт!
# machine draft
must-be-closed-before-harvesting = Перед сбором урожая нужно закрыть { CASE($a1, "acc") }.
# machine draft
alt-click-to-start-harvesting = Alt-клик по { CASE($a1, "dat") }, чтобы начать сбор урожая.
# machine draft
the-status-display-reads-harvest-speed-a = Дисплей состояния показывает: скорость сбора <b>{ $a1 }</b> сек. на орган. Вывод в <b>{ $a2 }</b>.
