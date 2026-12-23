# machine draft
an-evidence-bag-containing = Пакет для улик с { CASE($a1, "ins") }. { $a2 }
# machine draft
is-empty = { CAPITALIZE(CASE($a1, "nom")) } пуст{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
empties = { CAPITALIZE(CASE($a1, "nom")) } опустошает { CASE($a2, "acc") }.
# machine draft
you-empty = Вы опустошаете { CASE($a1, "acc") }.
# machine draft
you-hear-someone-rustle-around-in-a = Вы слышите, как кто-то шуршит в пластиковом пакете и вынимает что-то.
