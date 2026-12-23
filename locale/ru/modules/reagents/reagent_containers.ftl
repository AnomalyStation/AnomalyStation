# machine draft
left-click-or-right-click-in-hand = Щёлкните левой или правой кнопкой в руке, чтобы увеличить или уменьшить объём переноса. Сейчас установлено { $a1 } { $a1 ->
        [one] единица
       *[few] единицы
        [many] единиц
    }.
# machine draft
left-click-or-right-click-in-hand-2 = Щёлкните левой или правой кнопкой в руке, чтобы увидеть количество переноса.
# machine draft
transferring-u = перенос { $a1 }u
# machine draft
pours-the-powder-from-onto = { CAPITALIZE(CASE($a1, "nom")) } высыпает порошок из { CASE($a2, "gen") } на { CASE($a3, "acc") }.
# machine draft
splashes-the-contents-of-onto = { CAPITALIZE(CASE($a1, "nom")) } выплёскивает содержимое { CASE($a2, "gen") } на { CASE($a3, "acc") }{ $a4 }
# machine draft
you-pour-the-powder-from-onto = Вы высыпаете порошок из { CASE($a1, "gen") } на { CASE($a2, "acc") }.
# machine draft
you-splash-the-contents-of-onto = Вы выплёскиваете содержимое { CASE($a1, "gen") } на { CASE($a2, "acc") }{ $a3 }
# machine draft
splashes-the-contents-of-onto-you = { CAPITALIZE(CASE($a1, "nom")) } выплёскивает содержимое { CASE($a2, "gen") } на вас!
# machine draft
you-feel-drenched = Вы насквозь мокрый!
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# machine draft
you-have-to-remove-first = Сначала нужно снять { $a1 ->
        [your] {""}
       *[other] { WORD($a1) }{" "}
    }{ $a2 ->
        [headgear] головной убор
       *[mask] маску
    }!
# machine draft
is-splashed-with-something = { CAPITALIZE(CASE($a1, "nom")) } обрызган{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } чем-то!
# machine draft
lands-onto-without-spilling-a-single-dro = { CAPITALIZE(CASE($a1, "nom")) } приземляется на { CASE($a2, "acc") }, не пролив ни капли.
# machine draft
spills-its-contents-all-over = { CAPITALIZE(CASE($a1, "nom")) } проливает своё содержимое на { CASE($a2, "acc") }.
# BandaStation: code/modules/antagonists/heretic/items/eldritch_flask.dm
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон.
# machine draft
you-transfer-unit-of-the-solution-to = Вы переливаете { $a1 } { $a1 ->
        [one] единицу
       *[few] единицы
        [many] единиц
    } раствора в { CASE($a2, "acc") }.
# machine draft
is-empty-and-cant-be-refilled = { CAPITALIZE(CASE($a1, "nom")) } пуст и не может быть пополнен!
# machine draft
you-fill-with-unit-of-the-contents = Вы наполняете { CASE($a1, "acc") } { $a2 } { $a2 ->
        [one] единицей
       *[few] единицами
        [many] единицами
    } содержимого { CASE($a3, "gen") }.
