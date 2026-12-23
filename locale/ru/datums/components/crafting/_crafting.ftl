# machine draft
must-not-be-built-directly-adjacent-to = { CAPITALIZE(CASE($a1, "nom")) } нельзя строить вплотную к другому!
# machine draft
construction-failed = Строительство не удалось{ $a1 }
# machine draft
crafted = { CAPITALIZE(CASE($a1, "nom")) } изготовлен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
you-made-item = Вы сделали { $a1 } { $a1 ->
        [one] предмет
       *[few] предмета
        [many] предметов
    }{ $a2 }.
# machine draft
add-all-ingredients-into = Добавьте все ингредиенты в { CASE($a1, "acc") }
# machine draft
mix-all-ingredients-together = Смешайте все ингредиенты вместе
# machine draft
heat-up-to-k = Нагреть до { $a1 }K
