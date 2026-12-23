# machine draft
begins-putting-head-into-the-clip-of = { CAPITALIZE(CASE($a1, "nom")) } начинает засовывать { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } голову в зажим { CASE($a3, "gen") }! Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a4) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
# machine draft
right-click-to-remove = Правый клик, чтобы убрать { CASE($a1, "acc") }.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
you-remove-from = Вы извлекаете { CASE($a1, "acc") } из { CASE($a2, "acc") }.
# machine draft
you-clip-onto = Вы пристёгиваете { CASE($a1, "acc") } к { CASE($a2, "dat") }.
# machine draft
you-slot-into = Вы вставляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
you-cant-seem-to-find-a-way = Вы не находите способа снять { CASE($a2, "acc") } { CASE($a1, "gen") }.
# machine draft
you-move-to-the-top = Вы перемещаете { CASE($a1, "acc") } наверх.
