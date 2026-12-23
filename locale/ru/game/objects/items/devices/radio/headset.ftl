# machine draft
begins-putting-s-antenna-up-nose-it = { CAPITALIZE(CASE($a1, "nom")) } начинает засовывать антенну { CASE($a2, "gen") } в { GENDER($a3) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } нос! Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a4) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } заразить { GENDER($a5) ->
       *[male] себя
        [female] себя
        [neuter] себя
        [plural] себя
    } раком!
# BandaStation: code/game/objects/items/devices/radio/headset.dm
a-small-screen-on-the-headset-flashes = Маленький экран на наушнике мигает, но его не разобрать, только если вы не держите или носите наушник.
# BandaStation: code/game/objects/items/devices/radio/headset.dm
for-the-currently-tuned-frequency = <li><b>{ $a1 }</b> для текущей настроенной частоты</li>
# BandaStation: code/game/objects/items/devices/radio/headset.dm
for = <li><b>{ $a1 } для { $a2 }</b></li>
# BandaStation: code/game/objects/items/devices/radio/headset.dm
or-for = <li><b>{ $a1 }</b> или <b>{ $a2 }</b> для <b>{ $a3 }</b></li>
# BandaStation: code/game/objects/items/devices/radio/headset.dm
for-2 = <li><b>{ $a1 }</b> для <b>{ $a2 }</b></li>
# BandaStation: code/game/objects/items/devices/radio/headset.dm
a-small-screen-on-the-headset-displays = Маленький экран на дисплее наушника показывает следующие доступные частоты:
# BandaStation: code/game/objects/items/devices/radio/headset.dm
alt-click-to-toggle-the-high-volume = <b>Альт-Клик</b> для переключения режима повышенной громкости.
# machine draft
cannot-hold-a-third-key = нельзя держать третий ключ!
# machine draft
cannot-install = нельзя установить!
# machine draft
encryption-key-installed = ключ шифрования установлен
# machine draft
you-toggle-high-volume-mode = Вы { $a1 ->
        [on] включаете
       *[off] выключаете
    } режим повышенной громкости.
# machine draft
use-ctrl-click-to-enable-or-disable = Используйте ctrl-клик, чтобы включить или отключить подсказки.
