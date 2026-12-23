# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
unweld-first = нужно отварить!
# machine draft
its-currently-anchored-to-the-floor-you = Он сейчас закреплён на полу. Вы можете закрепить его швартовы <b>сварочным аппаратом</b> или снять <b>гаечным ключом</b>.
# machine draft
its-status-display-is-currently-turned-o = Его дисплей состояния сейчас выключен.
# machine draft
its-status-display-is-glowing-faintly = Его дисплей состояния слабо светится.
# machine draft
power-consumption-at = Потребление энергии: <b>{ $a1 }</b>.
# machine draft
needs-to-be-firmly-secured-to-the = { CAPITALIZE(CASE($a1, "nom")) } сначала нужно надёжно прикрепить к полу!
# machine draft
isnt-connected-to-a-wire = { CAPITALIZE(CASE($a1, "nom")) } не подключен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к проводу!
# machine draft
the-controls-are-locked = Управление заблокировано!
# machine draft
you-turn = Вы { $a1 ->
        [on] включаете
       *[off] выключаете
    } { CASE($a2, "acc") }.
# machine draft
rips-free-from-its-moorings = { CAPITALIZE(CASE($a1, "nom")) } вырывает { CASE($a2, "acc") } из креплений!
# machine draft
turn-off-first = Сначала выключите { CASE($a1, "acc") }!
# machine draft
is-welded-to-the-floor = { CAPITALIZE(CASE($a1, "nom")) } приварен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к полу!
# machine draft
turn-off-first-2 = Сначала выключите { CASE($a1, "acc") }!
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
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-weld-to-the-floor = Вы приварили { CASE($a1, "acc") } к полу.
# machine draft
the-lock-seems-to-be-broken = Замок, похоже, сломан!
# BandaStation: code/modules/antagonists/space_ninja/equipment/ninja_explosive.dm
access-denied = Доступ запрещен.
# machine draft
the-controls-can-only-be-locked-when = Управление можно заблокировать, только когда { CAPITALIZE(CASE($a1, "nom")) } включён!
# machine draft
you-the-controls = Вы { $a1 ->
        [lock] блокируете
       *[unlock] разблокируете
    } управление.
# machine draft
remove-the-diode-disk-before-inserting-a = Извлеките диодный диск перед установкой оружия.
# machine draft
stuck-in-hand = застряло в руке!
# machine draft
disks-swapped = диски поменялись!
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
disk-inserted = диск вставлен
# machine draft
you-update-the-s-diode-configuration-wit = Вы обновляете конфигурацию диодов { CASE($a1, "gen") } с помощью { CASE($a2, "gen") }.
# machine draft
wont-fit = { CAPITALIZE(CASE($a1, "nom")) } не влезет!
# machine draft
id-lock-shorted-out = замок ID замкнуло
# machine draft
its-moored-firmly-to-the-floor-you = Прочно закреплён на полу. Крепления можно снять <b>сварочным аппаратом</b>.
# machine draft
its-not-anchored-to-the-floor-you = Не закреплён на полу. Его можно зафиксировать <b>гаечным ключом</b>.
# machine draft
its-status-display-reads-emitting-one-be = Дисплей состояния гласит: испускается один луч с интервалом от <b>{ $a1 }</b> до <b>{ $a2 }</b>.
# machine draft
switch-to-manual-firing = перейти на ручную стрельбу
    .gen = перейти на ручную стрельбу
    .dat = перейти на ручную стрельбу
    .acc = перейти на ручную стрельбу
    .ins = перейти на ручную стрельбу
    .pre = перейти на ручную стрельбу
    .gender = neuter
# machine draft
the-emitter-will-only-fire-on-your = Излучатель будет стрелять только по вашей команде и в указанную вами цель.
# machine draft
switch-to-automatic-firing = Включить автоматический огонь
# machine draft
emitters-will-switch-to-periodic-firing = Эмиттеры перейдут на периодическую стрельбу по вашей последней цели
