# machine draft
presents = { CAPITALIZE(CASE($a1, "nom")) } представляет { CASE($a2, "acc") }!
# machine draft
breaks-down = { CAPITALIZE(CASE($a1, "nom")) } ломается.
# BandaStation: code/modules/mob/living/living_item_handling.dm
takes-from = { $a1 } берёт { CASE($a2, "acc") } от { CASE($a3, "gen") }.
# BandaStation: code/modules/mob/living/living_item_handling.dm
you-take-from = Вы берёте { CASE($a1, "acc") } от { CASE($a2, "gen") }.
