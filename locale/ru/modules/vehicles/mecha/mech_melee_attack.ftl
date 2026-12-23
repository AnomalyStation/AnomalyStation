# machine draft
hits = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a2, "acc") }!
# machine draft
you-hit = Вы бьёте { CASE($a1, "acc") }!
# machine draft
smashes = { CAPITALIZE(CASE($a1, "nom")) } разбивает { CASE($a2, "acc") }!
# machine draft
you-smash = Вы разбиваете { CASE($a1, "acc") }!
# machine draft
pushes-out-of-the-way = { CAPITALIZE(CASE($a1, "nom")) } отталкивает { CASE($a2, "acc") } с дороги.
# machine draft
pushes-you-out-of-the-way = { CAPITALIZE(CASE($a1, "nom")) } отталкивает вас с дороги.
# BandaStation: code/datums/martial/kaza_ruk.dm
you-hear-aggressive-shuffling = Вы слышите агрессивное шарканье!
# BandaStation: code/modules/clothing/clothing.dm
you-push-out-of-the-way = Вы убираете { $a1 }.
# BandaStation: code/_onclick/item_attack.dm
you-dont-want-to-harm-other-living = Вы не хотите причинять вред другим живым существам!
# machine draft
your-armor-has-protected-your = Ваша броня защитила вам { CASE($a1, "acc") }!
# machine draft
your-armor-has-softened-a-hit-to = Ваша броня смягчила удар в { CASE($a1, "acc") }!
# machine draft
you = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [hits] бьёт
       *[other] { WORD($a2) }
    } вас!
# machine draft
you-hear-a-sickening-sound-of-flesh = Вы слышите тошнотворный звук удара плоти о плоть!
# machine draft
you-2 = Вы { $a1 ->
        [hit] бьёте
       *[other] { WORD($a1) }
    } { CASE($a2, "acc") }!
# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [hit] бьёт
       *[other] { WORD($a2) }
    } { CASE($a3, "acc") }!
# machine draft
the = удар меха
    .gen = удара меха
    .dat = удару меха
    .acc = удар меха
    .ins = ударом меха
    .pre = ударе меха
    .gender = male
