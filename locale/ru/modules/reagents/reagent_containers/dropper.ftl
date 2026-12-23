# BandaStation: code/modules/antagonists/heretic/items/eldritch_flask.dm
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон.
# machine draft
you-cannot-transfer-reagents-to = Вы не можете перелить реагенты в { CASE($a1, "acc") }!
# machine draft
tries-to-squirt-something-into-s-eyes = { CAPITALIZE(CASE($a1, "nom")) } пытается брызнуть чем-то в глаза { CASE($a2, "gen") }, но терпит неудачу!
# machine draft
tries-to-squirt-something-into-your-eyes = { CAPITALIZE(CASE($a1, "nom")) } пытается брызнуть чем-то вам в глаза, но терпит неудачу!
# machine draft
you-transfer-unit-of-the-solution = Вы переливаете { $a1 } { $a1 ->
        [one] единицу
       *[few] единицы
        [many] единиц
    } раствора.
# machine draft
does-not-seem-to-have-any-eyes = У { CASE($a1, "gen") }, похоже, нет глаз!
# machine draft
squirts-something-into-s-eyes = { CAPITALIZE(CASE($a1, "nom")) } брызгает чем-то в глаза { CASE($a2, "gen") }!
# machine draft
squirts-something-into-your-eyes = { CAPITALIZE(CASE($a1, "nom")) } брызгает чем-то вам в глаза!
# machine draft
you-cannot-directly-remove-reagents-from = Нельзя напрямую удалить реагенты из { CASE($a1, "gen") }!
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# machine draft
you-fill-with-unit-of-the-solution = Вы наполняете { CASE($a1, "acc") } { $a2 } { $a2 ->
        [one] единицей
       *[few] единицами
        [many] единицами
    } раствора.
