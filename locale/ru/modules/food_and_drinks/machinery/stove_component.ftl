# BandaStation: code/game/machinery/slotmachine.dm
no-power = нет энергии!
# machine draft
burners = Конфорки { $a1 ->
        [on] включены
       *[off] выключены
    }
# BandaStation: code/modules/food_and_drinks/machinery/stove_component.dm
on = включить
# BandaStation: code/datums/components/seclight_attachable.dm
off = выключается
# machine draft
you-wouldnt-dare-try-to-cook-two = Вы не осмелитесь готовить две вещи на одной плите одновременно. А вдруг произойдёт перекрёстное заражение?
# BandaStation: code/modules/food_and_drinks/machinery/stove_component.dm
you-put-onto = Вы перемещаете { CASE($a1, "acc") } на { CASE($a2, "acc") }.
# machine draft
you-can-turn-the-stovetop-burners-with = Конфорки плиты можно { $a1 ->
        [off] выключить
       *[on] включить
    } <i>правым кликом</i>.
# machine draft
turn-burner = { $a1 ->
    [off] Выключить горелку
   *[on] Включить горелку
 }
# machine draft
place-container = Поставить ёмкость
