# BandaStation: code/modules/food_and_drinks/machinery/microwave.dm
you-smell-a-burnt-smell-coming-from = Вы чуете запах гари из { CASE($a1, "gen") }!
# BandaStation: code/modules/food_and_drinks/machinery/oven.dm
you-put-in = Вы помещаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/oven.dm
you-open = Вы открываете { CASE($a1, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/oven.dm
you-close = Вы закрываете { CASE($a1, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/microwave.dm
its-full = заполнено!
# BandaStation: code/modules/food_and_drinks/machinery/griddle.dm
you-start-dumping-out-the-contents-of = Вы начинаете вываливать содержимое { CASE($a1, "gen") } на { CASE($a2, "acc") }...
# machine draft
you-insert-item-into = Вы вставляете { $a1 } { $a1 ->
        [one] предмет
       *[few] предмета
        [many] предметов
    } в { CASE($a2, "acc") }.
