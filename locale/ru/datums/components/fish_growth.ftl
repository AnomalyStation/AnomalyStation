# machine draft
jumps-out-of = { CAPITALIZE(CASE($a1, "nom")) } выпрыгивает из { CASE($a2, "gen") }!
# machine draft
grows-into = вырастает в
# machine draft
lays = кладёт
# machine draft
text = { $a1 } { $a2 ->
         [lays] откладывает { CASE($a3, "acc") }
        *[other] превращается в { CASE($a3, "acc") }
    }.
