# machine draft
you-attach-wire-to-he = Вы присоединяете провод к { CASE($a1, "dat") }.
# machine draft
you-need-one-rod-and-one-sheet = Для изготовления армированного стекла нужен один стержень и один лист стекла!
# machine draft
is-slitting-with-the-shard-of-glass = { CAPITALIZE(CASE($a1, "nom")) } режет { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } { CASE($a3, "acc") } осколком стекла! Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a4) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой.
# machine draft
cuts-into-your-hand = { CAPITALIZE(CASE($a1, "nom")) } режет вам руку!
# machine draft
you-begin-to-wrap-the-around-the = Вы начинаете обматывать { CASE($a1, "acc") } вокруг { CASE($a2, "gen") }...
# machine draft
you-wrap-the-around-the-forming-a = Вы оборачиваете { CASE($a1, "acc") } вокруг { CASE($a2, "gen") }, создавая самодельное оружие.
# machine draft
you-melt-down-into = Вы переплавляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
