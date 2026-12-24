# BandaStation: code/modules/antagonists/heretic/influences.dm
already-being-drained = уже добывается!
# BandaStation: code/modules/antagonists/heretic/influences.dm
draining-influence = добыча влияния...
# BandaStation: code/datums/elements/wall_tearer.dm
interrupted = прервано!
# BandaStation: code/modules/antagonists/heretic/influences.dm
influence-drained = влияние добыто
# BandaStation: code/modules/antagonists/heretic/influences.dm
begins-to-fade-into-reality = { CAPITALIZE(CASE($a1, "nom")) } начинает проясняться в реальность!
# BandaStation: code/modules/antagonists/heretic/influences.dm
you-know-better-than-to-tempt-forces = Вам лучше не искушать неподвластные вам силы!
# machine draft
an-otherwordly-presence-tears-and-atomiz = Потустороннее присутствие разрывает и распыляет ваш { CASE($a1, "acc") }, когда вы пытаетесь коснуться дыры в самой ткани реальности!
# BandaStation: code/modules/antagonists/heretic/influences.dm
you-pull-your-hand-away-from-the = Вы отдёргиваете руку от отверстия, когда мистическая энергия бьется, пытаясь зацепиться за этот мир!
# machine draft
psychic-endrils-lash-out-from-batting-in = Психические отростки хлещут из { CASE($a1, "gen") }, безрезультатно ударяя по голове { CASE($a2, "gen") }.
# machine draft
psychic-tendrils-lash-out-from-psychical = Псионические щупальца вырываются из { CASE($a1, "gen") }, псионически хватаясь за чувствительный к псионике разум { CASE($a2, "gen") } и отрывая { GENDER($a3) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } голову!
# BandaStation: code/modules/antagonists/heretic/influences.dm
your-mind-burns-as-you-stare-at = Ваш разум горит, когда вы смотрите на разрыв!
# machine draft
text = { WORD($a1) } { WORD($a2) }
    .gen = { CASE($a1, "gen") } { CASE($a2, "gen") }
    .dat = { CASE($a1, "dat") } { CASE($a2, "dat") }
    .acc = { CASE($a1, "acc") } { CASE($a2, "acc") }
    .ins = { CASE($a1, "ins") } { CASE($a2, "ins") }
    .pre = { CASE($a1, "pre") } { CASE($a2, "pre") }
    .gender = { GENDER($a2) }
