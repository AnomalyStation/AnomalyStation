# machine draft
is-and-the-hatch-is = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
         [on] включён
        *[off] выключен
    }, а люк { $a3 ->
         [open] открыт
        *[closed] закрыт
    }.
# BandaStation: code/modules/food_and_drinks/machinery/stove_component.dm
on = включить
# BandaStation: code/datums/components/seclight_attachable.dm
off = выключается
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# BandaStation: code/game/machinery/_machinery.dm
closed = закрыта
# machine draft
the-charge-meter-reads = Индикатор заряда показывает { $a1 }%.
# machine draft
there-is-no-power-cell-installed = Элемент питания не установлен.
# machine draft
right-click-to-toggle = <b>Щёлкните правой кнопкой</b>, чтобы { $a1 ->
         [off] выключить
        *[on] включить
    }.
# machine draft
the-status-display-reads-heating-power-a = Дисплей состояния показывает:<br>Мощность нагрева: <b>{ $a1 }, КПД { $a2 }%.</b><br>Целевая температура: <b>{ $a3 }°C [{ $a4 }°C – { $a5 }°C]</b>{"\u000A"}
# machine draft
s-the-hatch-on = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [open] открывает
       *[close] закрывает
    } люк { CASE($a3, "gen") }.
# machine draft
you-the-hatch-on = Вы { $a1 ->
        [open] открываете
       *[close] закрываете
    } люк { CASE($a2, "gen") }.
# machine draft
the-hatch-must-be-open-to-insert = Чтобы вставить элемент питания, люк должен быть открыт!
# machine draft
there-is-already-a-power-cell-inside = Внутри уже есть батарея!
# machine draft
inserts-into = { CAPITALIZE(CASE($a1, "nom")) } вставляет { CASE($a2, "acc") } в { CASE($a3, "acc") }.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
you-insert-into = Вы вставляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
no-cell = нет батареи!
# BandaStation: code/modules/mod/modules/modules_ninja.dm
no-charge = нет заряда!
# machine draft
not-operational = не работает!
# machine draft
turned = { $a1 ->
        [on] включено
       *[off] выключено
    }
# machine draft
reagent-conduction-power-j = Мощность проводимости реагентов: <b>{ $a1 }/J</b>
# machine draft
you-add-to-s-water-bath = Вы добавляете { CASE($a1, "acc") } в водяную баню { CASE($a2, "gen") }.
# machine draft
inserts-a-power-cell-into = { CAPITALIZE(CASE($a1, "nom")) } вставляет элемент питания в { CASE($a2, "acc") }.
# machine draft
you-insert-the-power-cell-into = Вы вставляете энергоячейку в { CASE($a1, "acc") }.
# machine draft
anchor = Закрепить
# machine draft
open-hatch = Открыть люк
# machine draft
toggle-power = Включить или выключить
