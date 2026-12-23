# BandaStation: code/game/machinery/recharger.dm
youre-too-far-away-to-examine-s = Вы слишком далеко, чтобы рассмотреть содержимое и дисплей { CASE($a1, "gen") }!
# BandaStation: code/modules/food_and_drinks/machinery/coffeemaker.dm
contains = { CAPITALIZE(CASE($a1, "nom")) } содержит:
# machine draft
text = { CAPITALIZE($a1) }.
# BandaStation: code/game/machinery/recharger.dm
the-status-display-reads = Статус дисплей показывает:
# BandaStation: code/game/machinery/recharger.dm
recharging-efficiency = - Эффективность зарядки: <b>{ $a1 }%</b>.
# BandaStation: code/game/machinery/recharger.dm
s-cell-is-at = - Заряд батареи { CASE($a1, "gen") }: <b>{ $a2 }%</b>.
# BandaStation: code/game/machinery/recharger.dm
s-system-degradation-is-at-stage-of = - Деградация системы { CASE($a1, "gen") }: стадия { $a2 } из { $a3 }</b>.
# BandaStation: code/game/machinery/recharger.dm
s-degradation-buffer-is-at = - Буфер деградации { CASE($a1, "gen") }: <b>{ $a2 }%</b>.
# BandaStation: code/game/machinery/recharger.dm
is-not-reporting-a-power-level = - { CAPITALIZE(CASE($a1, "nom")) } не передаёт уровень заряда.
# BandaStation: code/game/machinery/recharger.dm
isnt-connected-to-anything = { CAPITALIZE(CASE($a1, "nom")) } не подключён ни к чему!
# BandaStation: code/game/machinery/recharger.dm
blinks-red-as-you-try-to-insert = { CAPITALIZE(CASE($a1, "nom")) } мигает красным при попытке вставить { CASE($a2, "acc") }.
# BandaStation: code/game/machinery/recharger.dm
your-gun-has-no-external-power-connector = Ваше оружие не имеет внешнего разъёма питания.
# BandaStation: code/game/machinery/recharger.dm
remove-the-charging-item-first = Для начала вытащите заряжающийся предмет!
# machine draft
you = Вы { $a1 ->
        [attached] прикручиваете
       *[detached] откручиваете
    } { CASE($a2, "acc") }.
# machine draft
has-finished-recharging = { CAPITALIZE(CASE($a1, "nom")) } завершает перезарядку!
# machine draft
has-finished-recalibrating = { CAPITALIZE(CASE($a1, "nom")) } завершает перекалибровку!
