# BandaStation: code/modules/projectiles/guns/ballistic.dm
already-loaded = оружие уже заряжено!
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# machine draft
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# BandaStation: code/game/objects/items/granters/martial_arts/cqc.dm
explodes = { CAPITALIZE(CASE($a1, "nom")) } взрывается!
# machine draft
accepts-gunpowder-or-welding-fuel = { CAPITALIZE(CASE($a1, "nom")) } принимает порох или сварочное топливо.
# machine draft
using-welding-fuel-will-weaken-the-force = Сварочное топливо ослабит силу выпущенного снаряда.
# machine draft
its-gonna-fire = сейчас выстрелит!
# machine draft
loaded-a = заряжено: { CASE($a1, "nom") }
# machine draft
needs-u-of-charge = нужно { $a1 } ед. заряда!
# machine draft
needs-15u-of-charge-to-load = Для заряжания { CASE($a1, "dat") } нужно 15 ед. заряда!
# machine draft
doesnt-have-at-least-15u-of-gunpowder = В { CASE($a1, "pre") } нет хотя бы 15 ед. пороха, чтобы наполнить { CASE($a2, "acc") }!
# machine draft
loaded-with-gunpowder = { CAPITALIZE(CASE($a1, "nom")) }: порох заряжен
# machine draft
loaded-with-welding-fuel = { CAPITALIZE(CASE($a1, "nom")) }: заряжено сварочное топливо
# machine draft
falls-apart-from-operation = { CAPITALIZE(CASE($a1, "nom")) } разваливается от работы!
