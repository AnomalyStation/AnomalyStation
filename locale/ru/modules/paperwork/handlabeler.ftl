# machine draft
is-pointing-at-self-going-to-label = { CAPITALIZE(CASE($a1, "nom")) } направляет { CASE($a2, "acc") } на себя. { WORD($a4) } собира{ GENDER($a4) ->
        [plural] ются
       *[other] ется
    } наклеить на себя ярлык «самоубийство»!
# machine draft
no-labels-left = этикетки закончились!
# machine draft
no-text-set = текст не задан!
# machine draft
label-too-long = метка слишком длинная!
# machine draft
cant-label = нельзя пометить!
# machine draft
labelled = подписано
# machine draft
labels-with = { CAPITALIZE(CASE($a1, "nom")) } подписывает { CASE($a2, "acc") }: «{ $a3 }».
# machine draft
you-label-with = Вы подписываете { CASE($a1, "acc") }: «{ $a2 }».
# machine draft
you-dont-have-the-dexterity-to-use = У вас не хватает ловкости, чтобы использовать { CASE($a1, "acc") }!
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
you-turn-on = Вы включаете { CASE($a1, "acc") }.
# machine draft
label-text = Текст метки
# machine draft
set-label = Задать метку
# machine draft
invalid-text = Неверный текст!
# machine draft
you-set-the-text-to = Вы задаёте текст «{ $a1 }».
# machine draft
you-turn-off = Вы выключаете { CASE($a1, "acc") }.
# machine draft
refilled = заправлено
# machine draft
it-looks-like-it-could-label-more = Похоже, им можно промаркировать ещё { $a1 } { $a1 ->
        [one] вещь
       *[few] вещи
        [many] вещей
    }.
# machine draft
its-out-of-labels = Этикетки закончились.
# machine draft
label = метка ({ $a1 })
# machine draft
already-labelled = уже помечено!
# machine draft
label-renamed = метка переименована
# machine draft
label-removed = метка снята
# machine draft
it-has-a-label-with-some-words = Есть этикетка с какой-то надписью. Снимите её ручным этикетировщиком.
# machine draft
name-label = { CASE($a1, "nom") } ({ $a2 })
    .gen = { CASE($a1, "gen") } ({ $a2 })
    .dat = { CASE($a1, "dat") } ({ $a2 })
    .acc = { CASE($a1, "acc") } ({ $a2 })
    .ins = { CASE($a1, "ins") } ({ $a2 })
    .pre = { CASE($a1, "pre") } ({ $a2 })
    .gender = { GENDER($a1) }
