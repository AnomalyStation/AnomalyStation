# machine draft
you-know-the-arts-of = Вы знаете искусство { CASE($a1, "gen") }!
# machine draft
you-suddenly-forget-the-arts-of = Вы внезапно забываете искусства { CASE($a1, "gen") }...
# machine draft
sweeps = { CAPITALIZE(CASE($a1, "nom")) } подсекает { CASE($a3, "acc") } { $a2 ->
        [tail] хвостом
       *[leg] ногой
    }!
# BandaStation: code/datums/martial/cqc.dm
your-legs-are-sweeped-by = { CAPITALIZE(CASE($a1, "nom")) } делает вам подсечку!
# BandaStation: code/datums/elements/high_fiver.dm
you-hear-a-sickening-sound-of-flesh = Вы слышите противный звук удара плоти о плоть!
# machine draft
you-sweep = Вы подсекаете { CASE($a2, "acc") } { $a1 ->
        [tail] хвостом
       *[leg] ногой
    }!
# machine draft
pounds-on-the-chest = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a2, "acc") } в грудь!
# machine draft
your-chest-is-slammed-by-you-cant = Ваша грудь получает удар от { CASE($a1, "gen") }! Вы не можете дышать!
# machine draft
you-pound-on-the-chest = Вы бьёте { CASE($a1, "acc") } в грудь!
# machine draft
karate-chops-s-neck = { CAPITALIZE(CASE($a1, "nom")) } бьёт каратистским ударом по шее { CASE($a2, "gen") }!
# machine draft
your-neck-is-karate-chopped-by-rendering = Вас бьют ребром ладони по шее { CASE($a1, "ins") }, лишая возможности говорить!
# machine draft
you-karate-chop-s-neck-rendering-unable = Вы наносите карате-удар по шее { CASE($a1, "gen") }, лишая { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } возможности говорить!
# BandaStation: code/modules/mob/living/carbon/human/human_defense.dm
disarms = { CAPITALIZE(CASE($a1, "nom")) } обезоруживает { CASE($a2, "acc") }!
# machine draft
youre-disarmed-by = Вас обезоруживает { CASE($a1, "nom") }!
# BandaStation: code/datums/martial/kaza_ruk.dm
you-hear-aggressive-shuffling = Вы слышите агрессивное шарканье!
# BandaStation: code/modules/mob/living/carbon/human/human_defense.dm
you-disarm = Вы обезоруживаете { CASE($a1, "acc") }!
# machine draft
follows-up-with-against = { CAPITALIZE(CASE($a1, "nom")) } продолжает атаку, добивая { CASE($a3, "acc") }!
# machine draft
you-deliver-against = Вы наносите добивающий удар по { CASE($a2, "dat") }!
# machine draft
assumes-a-neutral-stance = { CAPITALIZE(CASE($a1, "nom")) } принимает нейтральную стойку.
# machine draft
your-next-attack-is-cleared = <b><i>Ваша следующая атака сброшена.</i></b>
# machine draft
assumes-the-neck-chop-stance = { CAPITALIZE(CASE($a1, "nom")) } принимает стойку Удара по шее!
# machine draft
your-next-attack-will-be-a-neck = <b><i>Ваша следующая атака будет Ударом по шее.</i></b>
# machine draft
assumes-the-low-sweep-stance = { CAPITALIZE(CASE($a1, "nom")) } принимает стойку Низкой подсечки!
# machine draft
your-next-attack-will-be-a-low = <b><i>Ваша следующая атака будет Низкой подсечкой.</i></b>
# machine draft
assumes-the-lung-punch-stance = { CAPITALIZE(CASE($a1, "nom")) } принимает стойку Удара в лёгкие!
# machine draft
your-next-attack-will-be-a-lung = <b><i>Ваша следующая атака будет Ударом в лёгкие.</i></b>
# machine draft
place-your-cursor-over-a-move-at = Наведите курсор на приём в верхней части экрана, чтобы узнать, что он делает.
# machine draft
cleared = сброшено
# machine draft
neck-chop = рубящий удар по шее
# machine draft
low-sweep = низкая подсечка
# machine draft
lung-punch = удар в лёгкие
