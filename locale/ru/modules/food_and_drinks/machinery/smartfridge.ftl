# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
starts-to-cut-free-from-the-floor = { CAPITALIZE(CASE($a1, "nom")) } начинает отваривать { CASE($a2, "acc") } от пола.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-start-to-cut-free-from-the = Вы начинаете отваривать { CASE($a1, "acc") } от пола...
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-hear-welding = Вы слышите звук сварки.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-cut-free-from-the-floor = Вы отварили { CASE($a1, "acc") } от пола.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
wrench-it-first = не прикручено!
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
starts-to-weld-to-the-floor = { CAPITALIZE(CASE($a1, "nom")) } начинает приваривать { CASE($a2, "acc") } к полу.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-start-to-weld-to-the-floor = Вы начинаете приваривать { CASE($a1, "acc") } к полу...
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-weld-to-the-floor = Вы приварили { CASE($a1, "acc") } к полу.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
no-repair-needed = ремонт не требуется!
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
is-repairing = { CAPITALIZE(CASE($a1, "nom")) } начинает ремонтировать { CASE($a2, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-begin-repairing = Вы начинаете ремонтировать { CASE($a1, "acc") }...
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-repair = Вы отремонтировали { CASE($a1, "acc") }
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
unweld-first = нужно отварить!
# machine draft
its-moorings-are-firmly-to-the-floor = Его крепления надёжно <b>приварены</b> к полу.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
welded = приварены
# machine draft
its-moorings-are-loose-and-can-be = Его крепления не закреплены, их можно <b>приварить</b> к полу.
# machine draft
it-is-down-on-the-floor = Он <b>прикручен</b> к полу.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
wrenched = прикручена
# machine draft
it-could-be-down = Его можно <b>прикрутить</b> к полу.
# machine draft
s-magnetic-door-wont-open-without-power = Магнитная дверь { CASE($a1, "gen") } не откроется без питания!
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
no-space = заполнено!
# machine draft
adds-to = { CAPITALIZE(CASE($a1, "nom")) } добавляет { CASE($a2, "acc") } в { CASE($a3, "acc") }.
# machine draft
you-add-to = Вы добавляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
there-is-nothing-in-to-put-in = В { CASE($a1, "pre") } нет ничего, что можно положить в { CASE($a2, "acc") }!
# machine draft
loads-with = { CAPITALIZE(CASE($a1, "nom")) } заряжает { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
you-with = Вы { $a1 ->
        [fill] наполняете
       *[load] загружаете
    } { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
fill = наполнить
# machine draft
load = загрузка
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
some-items-are-refused = Некоторые предметы не влазят.
# machine draft
smartly-refuses = { CAPITALIZE(CASE($a1, "nom")) } ловко отказывается от { CASE($a2, "gen") }.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
is-stuck-to-your-hand-you-cannot = { CAPITALIZE(CASE($a1, "nom")) } застревает на вашей руке - нельзя переместить { CASE($a1, "acc") } в { CASE($a2, "acc") }!
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
does-not-respect-your-authority = { CAPITALIZE(CASE($a1, "nom")) } вне зоны вашего контроля!
# machine draft
it-looks-like-this-unit-can-hold = Похоже, этот блок вмещает максимум <b>{ $a1 }</b> { $a1 ->
        [one] предмет
       *[few] предмета
        [many] предметов
    }.
# machine draft
the-whole-rack-can-be-apart = Всю стойку можно разобрать <b>ломом</b>.
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
pried = ломом
# machine draft
the-status-display-reads-this-unit-can = На дисплее состояния написано: это устройство вмещает не более <b>{ $a1 }</b> предметов.
# machine draft
chor = { $a1 ->
    [Unan] Открепить
   *[An] Закрепить
 }
# machine draft
deconstruct = Разобрать
# machine draft
nchor = { $a1 ->
    [Una] Открепить
   *[A] Закрепить
 }
# machine draft
panel = { $a1 ->
    [Close] Закрыть панель
    [close] Закрыть панель
   *[Open] Открыть панель
 }
# machine draft
repair = Починить
# machine draft
unweld = Разварить
# machine draft
weld-down = Приварить
