# machine draft
is-huffing-it-looks-like-trying-to = { CAPITALIZE(CASE($a1, "nom")) } вдыхает { CASE($a2, "acc") }! Похоже, { $a3 } пытается покончить с собой!
# machine draft
is-scratching-back-as-hard-as-can = { CAPITALIZE(CASE($a1, "nom")) } чешет { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } спину с помощью { CASE($a4, "gen") } изо всех сил, на которые { GENDER($a3) ->
       *[male] способен
        [female] способна
        [neuter] способно
        [plural] способны
    }! Похоже, { GENDER($a5) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a5) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
# machine draft
steps-on-causing-the-handle-to-hit = { CAPITALIZE(CASE($a1, "nom")) } наступает на { CASE($a2, "acc") }, и рукоять бьёт { CASE($a3, "acc") } прямо по лицу!
# machine draft
you-step-on-causing-the-handle-to = Вы наступаете на { CASE($a1, "acc") }, и рукоять бьёт вас прямо по лицу!
# machine draft
is-chopping-at-self-with-it-looks = { CAPITALIZE(CASE($a1, "nom")) } рубит себя { CASE($a3, "ins") }! Похоже на попытку самоубийства!
# machine draft
is-beheading-self-with-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } отрубает себе голову { CASE($a3, "ins") }! Похоже на попытку самоубийства!
