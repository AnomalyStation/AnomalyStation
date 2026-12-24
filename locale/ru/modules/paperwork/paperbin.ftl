# machine draft
the-stack-of-paper-collapses = Стопка бумаги рушится!
# machine draft
you-take-out-of = Вы вынимаете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# BandaStation: code/modules/food_and_drinks/machinery/oven.dm
you-put-in = Вы помещаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
it-contains = Содержит { CASE($a1, "acc") }.
# machine draft
papers = { $a1 ->
        [one] { $a1 } лист бумаги
        [few] { $a1 } листа бумаги
       *[many] { $a1 } листов бумаги
    }
# machine draft
one-paper = один лист бумаги
# machine draft
it-doesnt-contain-anything = Ничего не содержит.
# machine draft
wont-fit-into = { CAPITALIZE(CASE($a1, "nom")) } не помещается в { CASE($a2, "acc") }.
# machine draft
you-slice-the-cable-from = Вы перерезаете кабель от { CASE($a1, "gen") }.
# machine draft
non-natural = {" "}Неестественный.
