# BandaStation: code/modules/bitrunning/netpod/container.dm
emerges-from = { CAPITALIZE($a1) } покидает { CASE($a2, "acc") }!
# BandaStation: code/modules/bitrunning/netpod/container.dm
you-climb-out-of = Вы выбираетесь из { CASE($a1, "gen") }!
# machine draft
is-currently-occupied = { CAPITALIZE(CASE($a1, "nom")) } сейчас занят{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
must-be-closed-to-close-its-maintenance = { CAPITALIZE(CASE($a1, "nom")) } должен быть закрыт, чтобы закрыть технический люк!
# machine draft
must-be-closed-to-open-its-maintenance = { CAPITALIZE(CASE($a1, "nom")) } должен быть закрыт, чтобы открыть технический люк!
# machine draft
alt-click-to-close-it = Alt-клик по { CASE($a1, "dat") }, чтобы закрыть.
# machine draft
alt-click-to-open-it = Alt-клик по { CASE($a1, "dat") }, чтобы открыть.
# machine draft
chemical-system-re-route-detected-result = Обнаружено перенаправление химической системы, результаты могут отличаться от ожидаемых!
# machine draft
interface-scrambled = интерфейс искажён
