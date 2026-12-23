# machine draft
jumps-out-of = { CAPITALIZE(CASE($a1, "nom")) } выпрыгивает из { CASE($a2, "gen") }!
# machine draft
grows-into = вырастает в
# machine draft
lays = кладёт
# machine draft
text = { CAPITALIZE($a1) } { $a2 ->
         [lays] откладывает { CASE($a3, "acc") }
        *[other] превращается в { CASE($a3, "acc") }
    }.
# machine draft
text-2 = { CAPITALIZE($a1) }
# machine draft
text-3 = { CASE($a1, "acc") }
