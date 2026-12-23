# machine draft
text = { $a1 } { $a2 } { $a3 }.
# machine draft
you = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } вас.
# machine draft
you-2 = Вы { $a1 } { $a2 }.
# BandaStation: code/modules/mob/living/living_defense.dm
you-dont-want-to-hurt = Вы не хотите причинить вред { CASE($a1, "dat") }!
# BandaStation: code/modules/mob/living/basic/basic_defense.dm
s-punch = удар { CASE($a1, "gen") }
# machine draft
you-3 = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } вас!
# BandaStation: code/datums/martial/cqc.dm
you-4 = Вы { $a1 } { $a2 }!
# machine draft
text-3 = { $a1 } { $a2 } { $a3 }{ $a4 }!
# machine draft
pushing = , толкая { CASE($a1, "acc") }
# machine draft
you-5 = Вы { $a1 } { $a2 }{ $a3 }!
# BandaStation: code/datums/martial/kaza_ruk.dm
you-hear-aggressive-shuffling = Вы слышите агрессивное шарканье!
# machine draft
youre-by = { CAPITALIZE(CASE($a2, "nom")) } { $a1 ->
        [pushed] отталкивает
       *[shoved] толкает
    } вас!
# BandaStation: code/modules/mob/living/basic/basic_defense.dm
pushed = подталкивает
# BandaStation: code/modules/mob/living/basic/basic_defense.dm
shoved = толкает
# BandaStation: code/modules/mob/living/basic/basic_defense.dm
punches = { CAPITALIZE(CASE($a1, "nom")) } бьет { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/basic/basic_defense.dm
youre-punched-by = Вас бьет { $a1 }!
# BandaStation: code/modules/mob/living/basic/basic_defense.dm
you-punch = Вы бьете { CASE($a1, "acc") }!
# BandaStation: code/modules/mob/living/basic/basic_defense.dm
slashes-at = { CAPITALIZE(CASE($a1, "nom")) } режет { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/basic/basic_defense.dm
youre-slashed-at-by = Вас режет { $a1 }!
# BandaStation: code/modules/mob/living/basic/basic_defense.dm
you-slash-at = Вы режете { CASE($a1, "acc") }!
# BandaStation: code/modules/mob/living/basic/basic_defense.dm
shakes-violently-its-parts-coming-loose = { CAPITALIZE(CASE($a1, "nom")) }] сильно трясется, а детали разбалтываются!
# BandaStation: code/modules/mob/living/basic/basic_defense.dm
suddenly-bursts-apart = { CAPITALIZE(CASE($a1, "nom")) }] внезапно разрывается на части!
