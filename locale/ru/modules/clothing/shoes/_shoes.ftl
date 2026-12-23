# machine draft
toggle-shoes-under-uniforms = Переключить обувь под униформой
# machine draft
wearing-uniforms = { $a1 ->
        [under] носятся под формой
       *[over] носятся поверх формы
    }
# machine draft
under = под
# machine draft
over = над
# machine draft
begins-fastening-up-waaay-too-tightly-it = { CAPITALIZE(CASE($a1, "nom")) } начинает затягивать { CASE($a2, "acc") } ооочень туго! Похоже, { GENDER($a3) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a3) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
# machine draft
is-bashing-own-head-in-with-aint = { CAPITALIZE(CASE($a1, "nom")) } разбивает себе голову с помощью { CASE($a3, "gen") }! Вот это удар по голове!
# machine draft
the-are = { CAPITALIZE($a1) } — { $a2 }.
# machine draft
the-are-all-knotted-together = { CAPITALIZE(CASE($a1, "nom")) } все спутаны вместе.
# machine draft
you-arent-close-enough-to-interact-with = Вы недостаточно близко, чтобы взаимодействовать с { CASE($a2, "ins") } { CASE($a1, "gen") }!
# BandaStation: code/datums/wounds/_wounds.dm
youre-already-interacting-with = Вы уже взаимодействуете с { CASE($a1, "ins") }!
# machine draft
unknotting = развязывание
# machine draft
you-begin-the-of-your = Вы начинаете { $a1 ->
        [unknotting] развязывать
        [tying] завязывать
        [fastening] застёгивать
       *[other] теребить
    } { $a2 ->
        [shoelaces] шнурки
        [straps] ремешки
       *[other] липучки
    } на { CASE($a3, "pre") }...
# machine draft
you-the-of-your = Вы { $a1 ->
        [unknot] развязываете
        [tie] завязываете
       *[fasten] застёгиваете
    } { $a2 ->
        [shoelaces] шнурки
        [straps] ремешки
       *[other] липучки
    } на { CASE($a3, "pre") }.
# machine draft
unknot = развязать
# machine draft
you-must-be-on-the-floor-to = Нужно лежать на полу, чтобы взаимодействовать с { CASE($a1, "ins") }!
# machine draft
the-on-s-are-already-a-hopelessly = { CAPITALIZE(CASE($a1, "nom")) } на { CASE($a3, "pre") } { CASE($a2, "gen") } уже безнадёжно запутаны!
# machine draft
you-quietly-set-to-work-s = Вы тихо принимаетесь { $a1 ->
        [untying] развязывать
        [unfastening] расстёгивать
       *[knotting] связывать
    } { CASE($a3, "acc") } { CASE($a2, "gen") }...
# machine draft
un = не{ $a1 }
# machine draft
knotting = завязывание
# machine draft
you-the-on-s = Вы { $a1 ->
        [untie] развязываете
        [unfasten] расстёгиваете
       *[knot] связываете
    } { $a2 ->
        [shoelaces] шнурки
        [straps] ремешки
       *[other] липучки
    } на { CASE($a4, "pre") } { CASE($a3, "gen") }.
# machine draft
knot = узел
# machine draft
stamps-on-s-hand-mid = { CAPITALIZE(CASE($a1, "nom")) } топчет руку { CASE($a2, "gen") } прямо во время { $a3 ->
        [knotting] связывания шнурков
        [untying] развязывания шнурков
        [unfastening] расстёгивания застёжек
       *[other] возни с обувью
    }!
# machine draft
ow-stamps-on-your-hand = Ой! { $a1 } топчет вашу руку!
# machine draft
you-stamp-on-s-hand-what-the = Вы наступаете на руку { CASE($a1, "gen") }! Что за... { GENDER($a1) ->
        [female] она возилась
        [neuter] оно возилось
        [plural] они возились
       *[male] он возился
    } с вашими { $a5 ->
        [shoelaces] шнурками
        [straps] ремнями
       *[other] липучками
    }!
# machine draft
trips-on-knotted-and-falls-what-a = { CAPITALIZE(CASE($a1, "nom")) } спотыкается о свои связанные { $a3 ->
        [shoelaces] шнурки
        [straps] ремни
       *[other] липучки
    } и падает! Вот это неуклюжесть!
# machine draft
you-trip-on-your-knotted-and-fall = Вы спотыкаетесь о свой узловатый { CASE($a1, "acc") } и падаете!
# machine draft
trips-on-and-falls-what-a-klutz = { CAPITALIZE(CASE($a1, "nom")) } спотыкается о свои { $a4 ->
        [shoelaces] развязанные шнурки
        [straps] болтающиеся ремни
       *[other] болтающиеся липучки
    } и падает! Вот это неуклюжесть!
# machine draft
you-trip-on-your-and-fall-over = Вы спотыкаетесь о свои { $a1 } { $a2 } и падаете!
# machine draft
you-stumble-on-your-and-lurch-forward = Вы спотыкаетесь о свой { $a1 } { $a2 } и валитесь вперёд!
# machine draft
you-trip-on-your-a-bit = Вы слегка спотыкаетесь о свой { CASE($a1, "acc") }{ $a2 }!
# machine draft
flinging-what-you-were-holding = , отбрасывая то, что вы держали
# machine draft
you-stumble-a-bit-on-your = Вы слегка спотыкаетесь о свой { $a1 } { $a2 }!
# machine draft
you-begin-the-on = Вы начинаете { $a1 ->
        [un] { $a2 ->
            [tying] развязывать
           *[other] расстёгивать
        }
       *[other] { $a2 ->
            [tying] завязывать
           *[other] застёгивать
        }
    } { $a3 ->
        [shoelaces] шнурки
        [straps] ремни
       *[other] липучки
    } на { CASE($a4, "pre") }...
# machine draft
you-the-on = Вы { $a1 ->
        [un] { $a2 ->
            [tie] развязываете
           *[other] расстёгиваете
        }
       *[other] { $a2 ->
            [tie] завязываете
           *[other] застёгиваете
        }
    } { $a3 ->
        [shoelaces] шнурки
        [straps] ремни
       *[other] липучки
    } на { CASE($a4, "pre") }.
# machine draft
begins-the-of = { CAPITALIZE(CASE($a1, "nom")) } начинает { $a2 ->
        [tying] завязывать
        [fastening] застёгивать
       *[other] распутывать
    } { $a3 ->
        [shoelaces] шнурки
        [straps] ремни
       *[other] липучки
    } на { CASE($a5, "pre") }.
