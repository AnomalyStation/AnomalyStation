# machine draft
you-turn = Вы { $a2 ->
         [on] включаете
        *[off] выключаете
    } { CASE($a1, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/stove_component.dm
on = включить
# BandaStation: code/datums/components/seclight_attachable.dm
off = выключается
