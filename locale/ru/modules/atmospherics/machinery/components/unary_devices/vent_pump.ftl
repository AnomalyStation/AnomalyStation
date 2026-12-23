# machine draft
you-begin-welding-the-vent = Вы начинаете заваривать вентиляцию...
# machine draft
welds-the-vent-shut = { CAPITALIZE(CASE($a1, "nom")) } заваривает вентиляцию.
# machine draft
you-weld-the-vent-shut = Вы завариваете вентиляцию.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-hear-welding = Вы слышите звук сварки.
# machine draft
unwelded-the-vent = { CAPITALIZE(CASE($a1, "nom")) } разваривает вентиляцию.
# machine draft
you-unweld-the-vent = Вы завариваете вентиляцию.
# machine draft
you-can-link-it-with-an-air = Вы можете связать это с датчиком воздуха с помощью мультитула.
# machine draft
it-is-currently-overclocked-causing-it-t = Сейчас он разогнан, из-за чего со временем получает урон.
# machine draft
the-fan-is-broken = Вентилятор сломан.
# machine draft
it-seems-welded-shut = Похоже, заварено намертво.
# machine draft
vent-saved-in-buffer = вентиляция сохранена в буфере
# machine draft
repairing-vent = починка вентиляции...
# machine draft
vent-repaired = вент отремонтирован
# BandaStation: code/datums/elements/wall_tearer.dm
interrupted = прервано!
# BandaStation: code/modules/antagonists/heretic/magic/flesh_surgery.dm
perfect = превосходно
# BandaStation: code/__DEFINES/food.dm
good = вкусная
# BandaStation: code/__DEFINES/food.dm
okay = неплохая
# machine draft
bad = плохо
# machine draft
terrible = ужасный
# machine draft
the-fan-is-in-condition = Состояние вентилятора: { $a1 ->
        [perfect] отличное
        [good] хорошее
        [okay] нормальное
        [bad] плохое
       *[terrible] ужасное
    }.
# machine draft
furiously-claws-at = { CAPITALIZE(CASE($a1, "nom")) } яростно царапает { CASE($a2, "acc") }!
# machine draft
you-manage-to-clear-away-the-stuff = Вам удаётся расчистить то, что блокировало вентиляцию.
# machine draft
you-hear-loud-scraping-noises = Вы слышите громкий скрежет.
# machine draft
text = { CASE($a2, "nom") } { $a3 } ({ $a1 })
    .gen = { CASE($a2, "gen") } { $a3 } ({ $a1 })
    .dat = { CASE($a2, "dat") } { $a3 } ({ $a1 })
    .acc = { CASE($a2, "acc") } { $a3 } ({ $a1 })
    .ins = { CASE($a2, "ins") } { $a3 } ({ $a1 })
    .pre = { CASE($a2, "pre") } { $a3 } ({ $a1 })
    .gender = { GENDER($a2) }
# machine draft
repair = Починить
# machine draft
log-to-link-later-with-air-sensor = Запомнить для привязки к датчику воздуха
# machine draft
you-cannot-unwrench-turn-it-off-first = Нельзя открутить { CASE($a1, "acc") }, сначала выключите!
