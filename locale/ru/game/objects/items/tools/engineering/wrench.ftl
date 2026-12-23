# machine draft
for-some-reason-it-reminds-you-of = По какой-то причине это напоминает вам { CASE($a1, "acc") }.
# machine draft
is-praying-to-the-medical-wrench-to = { CAPITALIZE(CASE($a1, "nom")) } молится медицинскому гаечному ключу, чтобы тот забрал { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } душу! Похоже, { GENDER($a3) ->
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
text = { $a1 } { $a2 }
