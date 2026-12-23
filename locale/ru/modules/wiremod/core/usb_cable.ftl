# machine draft
it-is-attached-to = Прикреплено к { CASE($a1, "dat") }.
# machine draft
wrong-way-god-damnit = не туда, чёрт возьми
# machine draft
connected-to-circuit-connect-to-a-port = подключено к схеме{"\u000A"}подключается к порту
# BandaStation: code/modules/events/sandstorm.dm
port = левого борта
# machine draft
computer = компьютер
# BandaStation: code/game/machinery/_machinery.dm
machine = машина
# machine draft
connected-to = подключено к { $a1 ->
        [computer] компьютеру
        [machine] машине
       *[port] порту
    }
# machine draft
detached-too-far-away = отсоединено, слишком далеко
# machine draft
is-wrapping-around-neck-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } обматывает { CASE($a2, "acc") } вокруг своей шеи! Похоже, { GENDER($a1) ->
        [female] она пытается
        [neuter] оно пытается
        [plural] они пытаются
       *[male] он пытается
    } покончить с собой!
