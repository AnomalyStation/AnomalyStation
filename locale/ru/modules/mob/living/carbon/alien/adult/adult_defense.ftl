# machine draft
s = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [slam] швыряет
       *[other] бьёт
    } { CASE($a3, "acc") }!
# machine draft
s-you = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [slam] швыряет
       *[other] бьёт
    } вас!
# BandaStation: code/datums/elements/high_fiver.dm
you-hear-a-sickening-sound-of-flesh = Вы слышите противный звук удара плоти о плоть!
# machine draft
you = Вы { $a1 ->
        [slam] швыряете
       *[other] бьёте
    } { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/basic/basic_defense.dm
punches = { CAPITALIZE(CASE($a1, "nom")) } бьет { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/carbon/alien/adult/adult_defense.dm
punches-you = { CAPITALIZE(CASE($a1, "nom")) } бьет вас!
# BandaStation: code/modules/mob/living/basic/basic_defense.dm
you-punch = Вы бьете { CASE($a1, "acc") }!
# BandaStation: code/modules/mob/living/carbon/alien/adult/adult_defense.dm
knocks-down = { CAPITALIZE(CASE($a1, "nom")) } сбивает { CASE($a2, "acc") } с ног!
# BandaStation: code/modules/mob/living/basic/tree.dm
knocks-you-down = { CAPITALIZE(CASE($a1, "nom")) } сбивает вас с ног!
# BandaStation: code/modules/mob/living/carbon/alien/adult/adult_defense.dm
you-knock-down = Вы сбиваете { CASE($a1, "acc") } с ног!
# BandaStation: code/modules/mob/living/carbon/alien/adult/adult_defense.dm
s-punch-misses = Удар { CASE($a1, "gen") } промахивается по { CASE($a2, "dat") }!
# BandaStation: code/modules/mob/living/carbon/alien/adult/adult_defense.dm
you-avoid-s-punch = Вы уворачиваетесь от удара { CASE($a1, "gen") }!
# BandaStation: code/datums/martial/cqc.dm
you-hear-a-swoosh = Вы слышите свист!
# BandaStation: code/modules/mob/living/carbon/alien/adult/adult_defense.dm
your-punch-misses = Вы промахиваетесь по { CASE($a1, "dat") }!
