# BandaStation: code/modules/food_and_drinks/machinery/food_cart.dm
the-stands-griddle-is-completely-broken = <b>Гриль</b> стойки сломан!
# BandaStation: code/modules/food_and_drinks/machinery/food_cart.dm
the-stands-griddle-is-intact = <b>Гриль</b> стойки целый.
# BandaStation: code/modules/food_and_drinks/machinery/food_cart.dm
the-stands-fridge-seems-fine = <b>Холодильник</b> стойки целый.
# BandaStation: code/modules/food_and_drinks/machinery/food_cart.dm
the-stands-table-seems-fine = <b>Стол</b> стойки целый.
# BandaStation: code/modules/food_and_drinks/machinery/food_cart.dm
retracts-all-of-its-unpacked-components = { CAPITALIZE(CASE($a1, "nom")) } втягивает все свои распакованные части.
# BandaStation: code/modules/food_and_drinks/machinery/food_cart.dm
there-isnt-enough-room-to-unpack-here = Здесь не хватит места, чтобы все распаковать! Плохие места отмечены красным цветом.
# BandaStation: code/modules/food_and_drinks/machinery/food_cart.dm
expands-into-a-full-stand = { CAPITALIZE(CASE($a1, "nom")) } расширяется, превращаясь в полноценную стойку.
# BandaStation: code/modules/food_and_drinks/machinery/food_cart.dm
is-completely-busted = { CAPITALIZE(CASE($a1, "nom")) } полностью разрушена.
# machine draft
you-attempt-to = Вы пытаетесь { $a1 ->
        [unpack] разложить
       *[other] сложить
    } { CASE($a2, "acc") }...
# BandaStation: code/modules/food_and_drinks/machinery/food_cart.dm
pack-up = распаковать
# BandaStation: code/modules/food_and_drinks/machinery/food_cart.dm
unpack = разобрать
# machine draft
your-packing-of-was-interrupted = { $a1 ->
        [un] Распаковка
       *[other] Упаковка
    } { CASE($a2, "gen") } прервана!
