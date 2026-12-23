# machine draft
twists-s-arm-sending-their-back-towards = { CAPITALIZE(CASE($a1, "nom")) } выкручивает руку { CASE($a2, "gen") }, отправляя { CASE($a3, "acc") } обратно к нему!
# BandaStation: code/datums/martial/cqc.dm
making-sure-to-avoid-s-you-twist = Стараясь избежать { CASE($a2, "gen") } { CASE($a1, "acc") }, вы выкручиваете { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } руку, направляя оружие обратно в { GENDER($a1) ->
       *[male] него
        [female] нее
        [neuter] него
        [plural] них
    }!
# machine draft
and-twists-s-arm-behind-back = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [dodges] уклоняется от атаки
       *[blocks] блокирует атаку
    } ({ $a3 }) и выкручивает { CASE($a4, "dat") } руку за спину!
# machine draft
you = { $a1 ->
        [block] Вы блокируете атаку: { $a2 }!
        [dodge] Вы уклоняетесь от атаки: { $a2 }!
        [kick] Вы пинаете { CASE($a2, "acc") }!
        [stomp] Вы топчете { CASE($a2, "acc") }!
       *[other] Вы проводите приём CQC против { CASE($a2, "gen") }!
    }
# BandaStation: code/datums/martial/cqc.dm
slams-into-the-ground = { CAPITALIZE($a1) } швыряет { CASE($a2, "acc") } на землю!
# machine draft
youre-slammed-into-the-ground-by = { CAPITALIZE(CASE($a1, "nom")) } впечатывает вас в землю!
# BandaStation: code/datums/elements/high_fiver.dm
you-hear-a-sickening-sound-of-flesh = Вы слышите противный звук удара плоти о плоть!
# BandaStation: code/datums/martial/cqc.dm
you-slam-into-the-ground = Вы швыряете { CASE($a1, "acc") } на землю!
# machine draft
kicks-s-head-knocking-out = { CAPITALIZE(CASE($a1, "nom")) } пинает { CASE($a2, "acc") } в голову, вырубая!
# BandaStation: code/datums/martial/boxing.dm
youre-knocked-unconscious-by = Вас вырубает { $a1 }!
# machine draft
you-kick-s-head-knocking-out = Вы пинаете { CASE($a1, "acc") } в голову, вырубая!
# BandaStation: code/datums/martial/cqc.dm
kicks-back = { CAPITALIZE(CASE($a1, "nom")) } отбрасывает { CASE($a2, "acc") } назад!
# BandaStation: code/datums/martial/cqc.dm
youre-kicked-back-by = Вы были отброшены { CASE($a1, "ins") }!
# BandaStation: code/datums/martial/cqc.dm
you-kick-back = Вы отбрасываете { CASE($a1, "acc") } назад!
# BandaStation: code/datums/martial/cqc.dm
punches-s-neck = { CAPITALIZE($a1) } бьёт { CASE($a2, "acc") } в шею!
# BandaStation: code/datums/martial/cqc.dm
your-neck-is-punched-by = Вас бьёт в шею { $a1 }!
# BandaStation: code/datums/martial/cqc.dm
you-punch-s-neck = Вы бьёте { CASE($a1, "acc") } в шею!
# BandaStation: code/datums/martial/cqc.dm
locks-into-a-restraining-position = { CAPITALIZE($a1) } берёт { CASE($a2, "acc") } в захват!
# BandaStation: code/datums/martial/cqc.dm
youre-locked-into-a-restraining-position = { CAPITALIZE(CASE($a1, "nom")) } берёт вас в захват!
# BandaStation: code/datums/martial/cqc.dm
you-hear-shuffling-and-a-muffled-groan = Вы слышите шарканье и приглушенный стон!
# BandaStation: code/datums/martial/cqc.dm
you-lock-into-a-restraining-position = Вы берёте { CASE($a1, "acc") } в захват!
# BandaStation: code/datums/martial/cqc.dm
strikes-s-abdomen-neck-and-back-consecut = { $a1 } последовательно наносит удары в живот, шею и спину { CASE($a2, "dat") }.
# BandaStation: code/datums/martial/cqc.dm
your-abdomen-neck-and-back-are-struck = Вы чувствуете, как { $a1 } наносит последовательные удары в ваш живот, шею и спину!
# BandaStation: code/datums/martial/cqc.dm
you-strike-s-abdomen-neck-and-back = Вы наносите последовательные удары по животу, шее и спине { CASE($a1, "dat") }!
# BandaStation: code/datums/martial/cqc.dm
violently-grabs = { CAPITALIZE($a1) } яростно хватает { CASE($a2, "acc") }!
# BandaStation: code/datums/martial/cqc.dm
youre-grabbed-violently-by = Вас яростно хватает { $a1 }!
# BandaStation: code/datums/martial/cqc.dm
you-hear-sounds-of-aggressive-fondling = Вы слышите звуки яростной борьбы!
# BandaStation: code/datums/martial/cqc.dm
you-violently-grab = Вы яростно хватаете { CASE($a1, "acc") }!
# BandaStation: code/datums/martial/cqc.dm
snaps-the-neck-of = { CAPITALIZE($a1) } сворачивает шею { CASE($a2, "dat") }!
# BandaStation: code/datums/martial/sleeping_carp.dm
your-neck-is-snapped-by = { CAPITALIZE(CASE($a1, "nom")) } свернул вашу шею!
# BandaStation: code/datums/martial/cqc.dm
you-hear-a-sickening-snap = Вы слышите мерзкий хруст!
# BandaStation: code/datums/martial/cqc.dm
in-a-swift-motion-you-snap-the = Одним быстрым движением вы сворачиваете шею { CASE($a1, "gen") }!
# BandaStation: code/datums/martial/cqc.dm
leg-sweeps = { CAPITALIZE($a1) } делает подсечку { CASE($a2, "dat") }!
# BandaStation: code/datums/martial/cqc.dm
your-legs-are-sweeped-by = { CAPITALIZE(CASE($a1, "nom")) } делает вам подсечку!
# BandaStation: code/datums/martial/cqc.dm
you-leg-sweep = Вы делаете подсечку { CASE($a1, "dat") }!
# machine draft
ed = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [kick] пинает { CASE($a3, "acc") }
        [stomp] топчет { CASE($a3, "acc") }
       *[other] проводит приём CQC против { CASE($a3, "gen") }
    }!
# machine draft
youre-ed-by = { $a1 ->
        [kick] { CAPITALIZE(CASE($a2, "nom")) } пинает вас!
        [stomp] { CAPITALIZE(CASE($a2, "nom")) } топчет вас!
       *[other] { CAPITALIZE(CASE($a2, "nom")) } проводит против вас приём CQC!
    }
# BandaStation: code/datums/martial/cqc.dm
puts-into-a-chokehold = { CAPITALIZE($a1) } берёт { CASE($a2, "acc") } на удушающий захват!
# BandaStation: code/datums/martial/cqc.dm
youre-put-into-a-chokehold-by = { CAPITALIZE(CASE($a1, "nom")) } берёт вас на удушающий захват!
# BandaStation: code/datums/martial/cqc.dm
you-put-into-a-chokehold = Вы берёте { CASE($a1, "acc") } в удушающий захват!
# machine draft
strikes-s-jaw-with-their-hand = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a2, "acc") } рукой в челюсть{ $a3 }!
# machine draft
strikes-your-jaw-leaving-you-disoriented = { CAPITALIZE(CASE($a1, "nom")) } бьёт вас в челюсть, { $a2 } вы дезориентированы!
# machine draft
you-strike-s-jaw-leaving-disoriented = Вы бьёте { CASE($a1, "acc") } в челюсть,{ $a2 } дезориентируя { CASE($a3, "acc") }!
# BandaStation: code/datums/martial/cqc.dm
fails-to-disarm = У { $a1 } не выходит разоружить { CASE($a2, "acc") }!
# BandaStation: code/datums/martial/cqc.dm
youre-nearly-disarmed-by = { CAPITALIZE(CASE($a1, "dat")) } почти удалось вас разоружить!
# BandaStation: code/datums/martial/cqc.dm
you-hear-a-swoosh = Вы слышите свист!
# BandaStation: code/datums/martial/cqc.dm
you-fail-to-disarm = У вас не выходит разоружить { CASE($a1, "acc") }!
# BandaStation: code/datums/martial/cqc.dm
you-try-to-remember-some-of-the = <b><i>Вы пытаетесь вспомнить некоторые основы CQC.</i></b>
# machine draft
grab-punch-slam-opponent-into-the-ground = { CAPITALIZE(CASE($a1, "nom")) }: Захват, Удар. Впечатывает противника в землю, сбивая с ног.
# machine draft
punch-punch-knocks-opponent-away-knocks = { $a1 }: Удар Удар. Отбрасывает противника. Вырубает оглушённых противников и наносит урон выносливости.
# machine draft
grab-grab-locks-opponents-into-a-restrai = { $a1 }: Захват Захват. Фиксирует противников в удерживающей позиции, обезоружьте, чтобы вырубить удушающим приёмом.
# machine draft
shove-grab-decent-stamina-damage = { $a1 }: Толчок-захват. Приличный урон выносливости.
# BandaStation: code/datums/martial/cqc.dm
in-addition-by-having-your-throw-mode = <b><i>В дополнение, включив режим броска при нападении, вы переходите в режим активной защиты, где у вас есть шанс заблокировать удары противника, а иногда даже провести контратаку.</i></b>
# machine draft
shove-shove-punch-mainly-offensive-move = { $a1 }: толчок, толчок, удар. В основном атакующий приём: огромный урон и приличный урон выносливости.
# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [dodges] уклоняется от атаки
       *[blocks] блокирует атаку
    }: { $a3 }!
# machine draft
disarming-of = , выбивая из рук { CASE($a2, "acc") }
# machine draft
disarming-you-of-and = {" "}выбивает у вас из рук { CASE($a1, "acc") }, и
# machine draft
disarming-of-and = {" "}выбивая из рук { CASE($a2, "acc") } и
# machine draft
cqc-kick = Пинок CQC
# machine draft
consecutive-cqc = Комбо CQC
