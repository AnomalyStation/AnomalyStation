# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { WORD($a2) } { CASE($a3, "acc") }.
# machine draft
you = { CAPITALIZE(CASE($a1, "nom")) } { WORD($a2) } вас.
# machine draft
you-2 = Вы { WORD($a1) } { CASE($a2, "acc") }.
# BandaStation: code/modules/mob/living/living_defense.dm
you-dont-want-to-hurt = Вы не хотите причинить вред { CASE($a1, "dat") }!
# machine draft
s-punch = удар { CASE($a1, "gen") }
    .gen = удара { CASE($a1, "gen") }
    .dat = удару { CASE($a1, "gen") }
    .acc = удар { CASE($a1, "gen") }
    .ins = ударом { CASE($a1, "gen") }
    .pre = ударе { CASE($a1, "gen") }
    .gender = male
# machine draft
you-3 = { CAPITALIZE(CASE($a1, "nom")) } { WORD($a2) } вас!
# machine draft
you-4 = Вы { WORD($a1) } { CASE($a2, "acc") }!
# machine draft
text-3 = { CAPITALIZE(CASE($a1, "nom")) } { WORD($a2) } { CASE($a3, "acc") }{ $a4 }!
# machine draft
pushing = , толкая { CASE($a1, "acc") }
# machine draft
you-5 = Вы { WORD($a1) } { CASE($a2, "acc") }{ $a3 }!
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
# machine draft
text-2 = { CAPITALIZE(CASE($a1, "nom")) } { WORD($a2) } { CASE($a3, "acc") }!
