# BandaStation: code/modules/mob/living/carbon/alien/alien_defense.dm
nuzzles-trying-to-wake-up = { CAPITALIZE(CASE($a1, "nom")) } трётся головой об { CASE($a2, "acc") }, пытаясь { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } разбудить!
# BandaStation: code/modules/mob/living/carbon/alien/alien_defense.dm
bites = { CAPITALIZE(CASE($a1, "nom")) } кусает { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/carbon/alien/alien_defense.dm
bites-you = { CAPITALIZE(CASE($a1, "nom")) } кусает вас!
# BandaStation: code/modules/mob/living/carbon/alien/alien_defense.dm
you-hear-a-chomp = Вы слышите кусание!
# BandaStation: code/modules/mob/living/carbon/alien/alien_defense.dm
you-bite = Вы кусаете { CASE($a1, "acc") }!
# machine draft
is-too-injured-for-that = { CAPITALIZE(CASE($a1, "nom")) } слишком сильно ранен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } для этого.
