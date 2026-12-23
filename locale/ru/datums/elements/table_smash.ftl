# machine draft
places-onto = { CAPITALIZE(CASE($a1, "nom")) } помещает { CASE($a2, "acc") } на { CASE($a3, "acc") }.
# machine draft
you-place-onto = Вы помещаете { CASE($a1, "acc") } на { CASE($a2, "acc") }.
# machine draft
is-buckled-to = { CAPITALIZE(CASE($a1, "nom")) } пристёгнут{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к { CASE($a2, "dat") }!
# BandaStation: code/modules/food_and_drinks/machinery/deep_fryer.dm
you-need-a-better-grip-to-do = Для этого нужно усилить захват!
# machine draft
begins-to-place-onto = { CAPITALIZE(CASE($a1, "nom")) } начинает класть { CASE($a2, "acc") } на { CASE($a3, "acc") }...
# machine draft
expertly = {" "}умело
# BandaStation: code/modules/mob/living/carbon/human/human.dm
quickly = {" "}быстро
# machine draft
begins-to-place-onto-2 = { CAPITALIZE(CASE($a1, "nom")) } начинает{ $a2 } класть { CASE($a3, "acc") } на { CASE($a4, "acc") }...
# machine draft
throwing-onto-the-table-might-hurt-them = Бросок { CASE($a1, "gen") } на стол может навредить { GENDER($a1) ->
       *[male] ему
        [female] ей
        [neuter] ему
        [plural] им
    }!
# machine draft
slams-onto = { CAPITALIZE(CASE($a1, "nom")) } швыряет { CASE($a2, "acc") } на { CASE($a3, "acc") }!
# machine draft
slams-you-onto = { CAPITALIZE(CASE($a1, "nom")) } швыряет вас на { CASE($a2, "acc") }!
# machine draft
smashes-s-against = { CAPITALIZE(CASE($a1, "nom")) } ударяет { CASE($a3, "acc") } { CASE($a2, "gen") } о { CASE($a4, "acc") }!
# machine draft
smashes-your-against = { CAPITALIZE(CASE($a1, "nom")) } бьёт вас { CASE($a2, "ins") } о { CASE($a3, "acc") }
# machine draft
shoves-onto = { CAPITALIZE(CASE($a1, "nom")) } запихивает { CASE($a2, "acc") } на { CASE($a3, "acc") }!
# machine draft
youre-shoved-onto-by = { CAPITALIZE(CASE($a2, "nom")) } толкает вас на { CASE($a1, "acc") }!
# BandaStation: code/modules/mob/living/carbon/human/human_defense.dm
you-hear-aggressive-shuffling-followed-b = Вы слышите агрессивное шарканье с последующим громким стуком!
# machine draft
you-shove-onto = Вы запихиваете { CASE($a1, "acc") } на { CASE($a2, "acc") }!
