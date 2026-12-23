# machine draft
isnt-thick-enough-to-scoop-up = { CAPITALIZE(CASE($a1, "nom")) } недостаточно густ, чтобы его собрать!
# machine draft
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
you-scoop-up-into = Вы сгребаете { $a1 }{ CASE($a2, "acc") } в { CASE($a3, "acc") }!
# machine draft
some-of = немного{" "}
