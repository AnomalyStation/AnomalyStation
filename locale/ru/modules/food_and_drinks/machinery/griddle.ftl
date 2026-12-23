# BandaStation: code/modules/food_and_drinks/machinery/griddle.dm
begins-to-cook-on = { CAPITALIZE(CASE($a1, "nom")) } начинает жариться на { CASE($a2, "pre") }.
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
# BandaStation: code/modules/food_and_drinks/machinery/griddle.dm
cant-fit-more-items = { CAPITALIZE(CASE($a1, "nom")) } не может уместить больше предметов!
# BandaStation: code/modules/food_and_drinks/machinery/griddle.dm
you-place-on = Вы помещаете { CASE($a1, "acc") } на { CASE($a2, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/griddle.dm
you-dump-out-onto = Вы перемещаете содержимое из { CASE($a1, "gen") } на { CASE($a2, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/griddle.dm
doesnt-seem-to-be-doing-too-great = Кажется, { $a1 } не очень удачно готовится на { CASE($a2, "pre") }!
