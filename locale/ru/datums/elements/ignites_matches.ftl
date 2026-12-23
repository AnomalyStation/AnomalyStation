# machine draft
swipes-over-but-nothing-happens = { CAPITALIZE(CASE($a1, "nom")) } проводит { CASE($a2, "ins") } над { CASE($a3, "ins") }, но ничего не происходит.
# machine draft
you-swipe-over-but-it-fails-to = Вы проводите { CASE($a1, "ins") } по { CASE($a2, "dat") }, но он не загорается.
# machine draft
swipes-over-accidentally-snapping-it = { CAPITALIZE(CASE($a1, "nom")) } проводит { CASE($a2, "ins") } над { CASE($a3, "ins") } и случайно ломает { CASE($a2, "acc") }.
# machine draft
you-swipe-over-too-fast-snapping-it = Вы слишком быстро проводите { CASE($a1, "ins") } над { CASE($a2, "ins") } и ломаете { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } пополам.
# machine draft
swipes-over-igniting-it = { CAPITALIZE(CASE($a1, "nom")) } проводит { CASE($a2, "ins") } по { CASE($a3, "dat") }, поджигая его.
# machine draft
you-swipe-over-igniting-it = Вы проводите { CASE($a1, "ins") } по { CASE($a2, "dat") }, поджигая его.
