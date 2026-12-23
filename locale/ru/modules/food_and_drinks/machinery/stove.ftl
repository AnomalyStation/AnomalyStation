# machine draft
theres-room-for-more-ingredients-or-more = Там ещё есть место для <b>{ $a1 }</b> { $a1 ->
        [one] ингредиента
       *[few] ингредиентов
        [many] ингредиентов
    } или <b>{ $a2 }</b> { $a2 ->
        [one] единицы
       *[few] единиц
        [many] единиц
    } реагентов.
# BandaStation: code/modules/food_and_drinks/machinery/stove.dm
inside-you-can-see = Внутри вы можете увидеть:
# machine draft
text = &bull; { $a1 } { $a2 }
# BandaStation: code/game/atom/atom_examine.dm
units-of = &bull; { $a1 } юнитов { CAPITALIZE(CASE($a2, "gen")) }
# machine draft
units-of-unknown-reagents = &bull; { $a1 } ед. неизвестных реагентов
# BandaStation: code/modules/food_and_drinks/machinery/stove.dm
the-contents-of-have-a-temperature-of = Содержимое { CASE($a1, "gen") } имеет температуру в { $a2 }K.
# BandaStation: code/modules/food_and_drinks/machinery/stove.dm
the-contents-of-are-boiling = Содержимое { CASE($a1, "gen") } кипит.
# BandaStation: code/modules/food_and_drinks/machinery/stove.dm
nothing = Ничего.
# BandaStation: code/modules/food_and_drinks/machinery/stove.dm
it-is-currently-mixing = Прямо сейчас смешиваются!
# BandaStation: code/modules/food_and_drinks/machinery/microwave.dm
its-full = заполнено!
# machine draft
you-insert-items-into = Вы вставляете { $a1 } предметов в { CASE($a2, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/stove.dm
too-many-ingredients = слишком много ингредиентов!
# BandaStation: code/modules/food_and_drinks/machinery/stove.dm
cant-add-that = нельзя это добавить!
# BandaStation: code/modules/food_and_drinks/machinery/stove.dm
ingredient-added = ингредиент добавлен
# BandaStation: code/modules/food_and_drinks/machinery/stove.dm
ingredient-removed = ингредиент убран
# machine draft
remove-ingredient = Убрать ингредиент
# machine draft
add-ingredient = Добавить ингредиент
