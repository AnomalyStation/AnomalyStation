# BandaStation: code/game/objects/obj_defense.dm
is-hit-by = { CAPITALIZE(CASE($a2, "nom")) } попадает по { CASE($a1, "dat") }{ $a3 }!
# machine draft
text = , { $a1 }
# machine draft
text-2 = { CAPITALIZE($a1) } { $a2 }.
# BandaStation: code/game/objects/obj_defense.dm
smashes = { CAPITALIZE(CASE($a1, "nom")) } крушит { CASE($a2, "acc") }{ $a3 }!
# BandaStation: code/game/objects/obj_defense.dm
you-smash = Вы крушите { CASE($a1, "acc") }{ $a2 }!
