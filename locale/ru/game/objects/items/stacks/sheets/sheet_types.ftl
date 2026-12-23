# machine draft
right-click-on-floor-to-build = ПКМ по полу, чтобы построить:
# machine draft
unanchored-wall-girder = - Незакреплённая балка стены
# machine draft
computer-or-machine-frame-with-circuitbo = - Рама компьютера или машины (с печатной платой)
# machine draft
begins-whacking-self-over-the-head-with = { CAPITALIZE(CASE($a1, "nom")) } начинает колотить { GENDER($a2) ->
       *[male] себя
        [female] себя
        [neuter] себя
        [plural] себя
    } по голове { CASE($a3, "ins") }! Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a4) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
# machine draft
shaped-into-floor-rods-with = { CAPITALIZE(CASE($a1, "nom")) } превращает { CASE($a2, "acc") } в напольные стержни с помощью { CASE($a3, "gen") }.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-hear-welding = Вы слышите звук сварки.
# machine draft
shaped-into-floor-tiles-with = { CAPITALIZE(CASE($a1, "nom")) } превращает { CASE($a2, "acc") } в напольную плитку с помощью { CASE($a3, "gen") }.
# machine draft
cant-place-it-here = сюда не поставить!
# machine draft
something-is-blocking-the-tile = что-то блокирует тайл!
# machine draft
need-metal-sheets = нужно листов металла: { $a1 }!
# machine draft
not-enough-material = материала недостаточно!
# machine draft
frame-created = каркас создан
# machine draft
girder-created = балка создана
# machine draft
starts-to-fix-their = { CAPITALIZE(CASE($a1, "nom")) } начинает чинить свой { CASE($a2, "acc") }.
# machine draft
you-start-fixing = Вы начинаете чинить { CASE($a2, "acc") } { $a1 ->
        [your] у себя
       *[other] у { $a1 }
    }.
# machine draft
you-stamp-the-cardboard-its-a-clown = Вы штампуете картон! Это коробка клоуна! Хонк!
# machine draft
you-stamp-the-cardboard-in-a-sinister = Вы зловеще штампуете картон.
# machine draft
craft-iron-rods = Создать железные прутья
# machine draft
craft-floor-tiles = Создать напольную плитку
# machine draft
s = { CASE($a1, "gen") }
# machine draft
your = свой
