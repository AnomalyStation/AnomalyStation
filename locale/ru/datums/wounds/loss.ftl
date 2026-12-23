# BandaStation: code/datums/wounds/loss.dm
is-split-open-causing-internal-organs-to = рассекается, вызывая выпадение { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } внутренних органов!
# BandaStation: code/datums/wounds/loss.dm
is-split-open-causing-your-internal-orga = рассекается, вызывая выпадение ваших внутренних органов!
# machine draft
s = { CAPITALIZE(CASE($a2, "nom")) } { CASE($a1, "gen") } { WORD($a3) }
# machine draft
your = { GENDER($a1) ->
        [male] Ваш
        [neuter] Ваше
        [plural] Ваши
       *[female] Ваша
    } { WORD($a1) } { WORD($a2) }
# BandaStation: code/datums/wounds/loss.dm
is-outright-smashed-to-a-gross-pulp = разбивается в отвратительное месиво, отрываясь!
# BandaStation: code/datums/wounds/loss.dm
is-outright-slashed-off-severing-it-comp = чисто срезается, полностью отсекаясь!
# BandaStation: code/datums/wounds/loss.dm
is-outright-blasted-apart-severing-it-co = разрывается, полностью отсекаясь!
# BandaStation: code/datums/wounds/loss.dm
is-outright-incinerated-falling-to-dust = сгорает, превратившись в пыль!
# BandaStation: code/datums/wounds/loss.dm
is-shattered-through-the-last-holding-it = теряет от удара последнюю { $a1 }, что удерживала конечность!
# BandaStation: code/datums/wounds/loss.dm
is-slashed-through-the-last-holding-it = теряет от разреза последнюю { $a1 }, что удерживала конечность!
# BandaStation: code/datums/wounds/loss.dm
is-pierced-through-the-last-holding-it = теряет от прокалывания последнюю { $a1 }, что удерживала конечность!
# BandaStation: code/datums/wounds/loss.dm
is-completely-incinerated-falling-to-dus = сгорает, превратившись в пыль!
