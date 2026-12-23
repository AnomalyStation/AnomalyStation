# BandaStation: code/modules/mob/living/carbon/human/human_helpers.dm
fingers-are-too-big = слишком большие пальцы!
# BandaStation: code/modules/mob/living/carbon/human/human_helpers.dm
you-cant-bring-yourself-to-use-a = Использовать огнестрельное оружие?! Ну уж нет.
# BandaStation: code/modules/mob/living/carbon/human/human_helpers.dm
is-already-in-good-condition = { CAPITALIZE(CASE($a1, "nom")) } уже в хорошем состоянии!
# BandaStation: code/modules/mob/living/carbon/human/human_helpers.dm
and-on = { $a1 } и { $a2 }
# machine draft
on = { $a1 } на
# BandaStation: code/modules/mob/living/carbon/human/human_helpers.dm
fixes-some-of-the-s = { CAPITALIZE(CASE($a1, "nom")) } исправляет { $a2 } на { CASE($a4, "pre") } у { CASE($a3, "gen") }.
# machine draft
you-fix-some-of-the = Вы частично залечиваете { $a1 } { CASE($a3, "pre") }{ $a2 ->
        [your] {""}
       *[other] {" "}у { $a2 }
    }.
# BandaStation: code/datums/wounds/burns.dm
your = вас
# machine draft
s = { CASE($a1, "gen") }
