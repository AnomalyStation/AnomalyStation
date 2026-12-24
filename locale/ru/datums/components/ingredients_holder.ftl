# machine draft
text = { WORD($a1) } { CASE($a3, "nom") } ({ $a2 })
    .gen = { WORD($a1) } { CASE($a3, "gen") } ({ $a2 })
    .dat = { WORD($a1) } { CASE($a3, "dat") } ({ $a2 })
    .acc = { WORD($a1) } { CASE($a3, "acc") } ({ $a2 })
    .ins = { WORD($a1) } { CASE($a3, "ins") } ({ $a2 })
    .pre = { WORD($a1) } { CASE($a3, "pre") } ({ $a2 })
    .gender = { GENDER($a3) }
# machine draft
it = Это { $a1 }.
# machine draft
contains-making-a-sized = содержит: { CASE($a1, "nom") }; размер блюда «{ CASE($a3, "nom") }»: { WORD($a2) }
# machine draft
does-not-contain-any-ingredients = не содержит ингредиентов
# machine draft
transferring = перенос...
# machine draft
doesnt-go-on-that = это сюда не надевается!
# machine draft
too-full = слишком полно!
# machine draft
add = Добавить
# machine draft
text-2 = Добавить { CASE($a2, "acc") }
