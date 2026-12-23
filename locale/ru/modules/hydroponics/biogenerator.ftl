# machine draft
is-welded-to-the-floor = { CAPITALIZE(CASE($a1, "nom")) } приварен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к полу!
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
starts-to-cut-free-from-the-floor = { CAPITALIZE(CASE($a1, "nom")) } начинает отваривать { CASE($a2, "acc") } от пола.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-start-to-cut-free-from-the = Вы начинаете отваривать { CASE($a1, "acc") } от пола...
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-hear-welding = Вы слышите звук сварки.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-cut-free-from-the-floor = Вы отварили { CASE($a1, "acc") } от пола.
# machine draft
needs-to-be-wrenched-to-the-floor = { CAPITALIZE(CASE($a1, "nom")) } нужно прикрутить к полу гаечным ключом!
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
starts-to-weld-to-the-floor = { CAPITALIZE(CASE($a1, "nom")) } начинает приваривать { CASE($a2, "acc") } к полу.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-start-to-weld-to-the-floor = Вы начинаете приваривать { CASE($a1, "acc") } к полу...
# machine draft
cancelled = отменено!
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-weld-to-the-floor = Вы приварили { CASE($a1, "acc") } к полу.
# machine draft
the-status-display-reads = Дисплей состояния показывает:
# machine draft
productivity-at = {" "}- Производительность <b>{ $a1 }%</b>.
# machine draft
converting-pieces-of-food-per-cycle = {" "}- Преобразует <b>{ $a1 }</b> { $a1 ->
        [one] порцию
       *[few] порции
        [many] порций
    } еды за цикл.
# machine draft
matter-consumption-at = {" "}- Потребление материи: <b>{ $a1 }</b>%.
# machine draft
internal-biomass-converter-capacity-at-p = {" "}- Ёмкость встроенного преобразователя биомассы: <b>{ $a1 }</b> { $a1 ->
        [one] порция
        [few] порции
       *[many] порций
    } еды, сейчас внутри: <b>{ $a2 }</b>.
# machine draft
biomass-spills-from-s-biomass-tank = Биомасса вытекает из бака с биомассой { CASE($a1, "gen") }!
# machine draft
close-the-maintenance-panel-first = Сначала закройте техническую панель!
# machine draft
is-already-full-activate-it-to-free = { CAPITALIZE(CASE($a1, "nom")) } уже полон{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }! Активируйте, чтобы освободить место.
# machine draft
you-empty-into = Вы выливаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
you-fill-from-to-its-capacity = Вы наполняете { CASE($a1, "acc") } из { CASE($a2, "gen") } до краёв.
# machine draft
you-fill-from = Вы наполняете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
you-insert-in = Вы вставляете { CASE($a1, "acc") } в { CASE($a2, "acc") }
# machine draft
you-cannot-put-in = Вы не можете поместить { CASE($a1, "acc") } в { CASE($a2, "acc") }!
# machine draft
you-swap-out-in-for = Вы меняете { CASE($a1, "acc") } в { CASE($a2, "pre") } на { CASE($a3, "acc") }.
# machine draft
you-add-to = Вы добавляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/deep_fryer.dm
you-eject-from = Вы вытаскиваете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
you-eject-from-onto-the-ground = Вы выбрасываете { CASE($a1, "acc") } из { CASE($a2, "gen") } на землю.
# machine draft
its-moored-firmly-to-the-floor-you = Он надёжно прикреплён к полу. Крепления можно снять с помощью <b>сварочного аппарата</b>.
# machine draft
already-working = Уже работает!
# machine draft
no-food-items-found = Пищевые продукты не найдены!
# machine draft
warning-attached-container-does-not-have = Внимание: в присоединённой ёмкости недостаточно свободного места!
