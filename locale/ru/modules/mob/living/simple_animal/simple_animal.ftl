# machine draft
upon-closer-examination-appear-to-be-asl = При ближайшем рассмотрении { CAPITALIZE(CASE($a1, "nom")) } выгляд{ GENDER($a1) ->
       *[male] ит
        [female] ит
        [neuter] ит
        [plural] ят
    } спящ{ GENDER($a1) ->
       *[male] им
        [female] ей
        [neuter] им
        [plural] ими
    }.
# machine draft
upon-closer-examination-appear-to-be-dea = При ближайшем рассмотрении { CAPITALIZE(CASE($a1, "nom")) } выгляд{ GENDER($a1) ->
       *[male] ит
        [female] ит
        [neuter] ит
        [plural] ят
    } мёртв{ GENDER($a1) ->
       *[male] ым
        [female] ой
        [neuter] ым
        [plural] ыми
    }.
# machine draft
health = Здоровье: { $a1 }%
# machine draft
combat-mode = Боевой режим: { $a1 }
# machine draft
chases-around-to-no-avail = { CAPITALIZE(CASE($a1, "nom")) } безуспешно гоняется за { CASE($a2, "ins") }!
# machine draft
chomps = { CAPITALIZE(CASE($a1, "nom")) } жуёт { CASE($a1, "acc") }!
