# machine draft
washes-away-units-from-the-powder-pile = { CAPITALIZE(CASE($a1, "nom")) } смывает { $a2 } ед. из кучки порошка. Остаётся { $a3 } ед.
# machine draft
washes-away-units-from-the-puddle-units = { CAPITALIZE(CASE($a1, "nom")) } смывает { $a2 } ед. из лужи. Остаётся { $a3 } ед.
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# machine draft
is-frozen-solid = { CAPITALIZE(CASE($a1, "nom")) } полностью замёрз{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    }.
# machine draft
you-have-to-remove-your-first = Сначала нужно снять свой { CASE($a1, "acc") }!
# machine draft
kneels-down-to-drink-from = { CAPITALIZE(CASE($a1, "nom")) } опускается на колени, чтобы попить из { CASE($a2, "gen") }.
# machine draft
you-kneel-down-to-drink-from = Вы опускаетесь на колени, чтобы попить из { CASE($a1, "gen") }.
# machine draft
drinks-from = { CAPITALIZE(CASE($a1, "nom")) } пьёт из { CASE($a2, "gen") }.
# BandaStation: code/modules/reagents/reagent_containers/cups/_cup.dm
you-swallow-a-gulp-of = Вы делаете глоток из { CASE($a1, "gen") }.
# machine draft
flicks-about = { CAPITALIZE(CASE($a1, "nom")) } машет { CASE($a2, "ins") }.
# machine draft
flicks-some-of-at = { CAPITALIZE(CASE($a1, "nom")) } щёлкает частью { CASE($a2, "gen") } в { CASE($a3, "acc") }!
# machine draft
you-dip-your-hand-in = Вы окунаете руку в { CASE($a1, "acc") }.
# machine draft
your-hand-is-full = рука занята
# machine draft
it-holds-units = Вмещает { $a1 } { $a1 ->
        [one] единицу
       *[few] единицы
        [many] единиц
    }.
