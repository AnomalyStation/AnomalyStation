# machine draft
is-unable-to-be-dunked-in = { CAPITALIZE(CASE($a1, "nom")) } нельзя макнуть!
# machine draft
you-dunk-into = Вы макаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# machine draft
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
