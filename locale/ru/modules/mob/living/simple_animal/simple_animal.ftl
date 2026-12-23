# machine draft
upon-closer-examination-appear-to-be-asl = При ближайшем рассмотрении { WORD($a1) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } спящ{ GENDER($a1) ->
        [female] ей
        [neuter] им
        [plural] ими
       *[male] им
    }.
# machine draft
upon-closer-examination-appear-to-be-dea = При ближайшем рассмотрении { WORD($a1) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } мёртв{ GENDER($a1) ->
        [female] ой
        [neuter] ым
        [plural] ыми
       *[male] ым
    }.
# machine draft
health = Здоровье: { $a1 }%
# machine draft
combat-mode = Боевой режим: { $a1 ->
        [On] включён
       *[Off] выключен
    }
# machine draft
chases-around-to-no-avail = { CAPITALIZE(CASE($a1, "nom")) } безуспешно гоняется за { CASE($a2, "ins") }!
# machine draft
chomps = { CAPITALIZE(CASE($a1, "nom")) } жуёт { CASE($a1, "acc") }!
