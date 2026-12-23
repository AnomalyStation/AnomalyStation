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
