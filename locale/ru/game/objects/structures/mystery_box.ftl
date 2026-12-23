# machine draft
presents = { CAPITALIZE(CASE($a1, "nom")) } представляет { CASE($a2, "acc") }!
# machine draft
breaks-down = { CAPITALIZE(CASE($a1, "nom")) } ломается.
# BandaStation: code/modules/mob/living/living_item_handling.dm
takes-from = { CAPITALIZE($a1) } берёт { CASE($a2, "acc") } от { CASE($a3, "gen") }.
# BandaStation: code/modules/mob/living/living_item_handling.dm
you-take-from = Вы берёте { CASE($a1, "acc") } от { CASE($a2, "gen") }.
# machine draft
refuses-to-open-to-you-anymore-perhaps = { CAPITALIZE(CASE($a1, "nom")) } больше не открывается вам. Возможно, стоит показать это кому-то другому...
