# BandaStation: code/modules/surgery/operations/operation_autopsy.dm
the-patient-must-be-deceased = пациент должен быть мёртвым
# BandaStation: code/modules/surgery/operations/operation_revival.dm
the-patient-must-be-in-a-revivable = пациент должен быть в состоянии, пригодном для реанимации
# BandaStation: code/modules/surgery/operations/operation_revival.dm
you-prepare-to-give-s-brain-the = Вы готовитесь дать мозгу { $a1 } искру жизни с помощью { CASE($a2, "acc") }.
# BandaStation: code/modules/surgery/operations/operation_revival.dm
prepares-to-give-s-brain-the-spark = { CAPITALIZE($a1) } готовится дать мозгу { $a2 } искру жизни с помощью { CASE($a3, "acc") }.
# BandaStation: code/modules/surgery/operations/operation_revival.dm
prepares-to-give-s-brain-the-spark-2 = { CAPITALIZE($a1) } готовится дать мозгу { $a2 } искру жизни.
# BandaStation: code/modules/surgery/operations/operation_revival.dm
someone-is-trying-to-zap-your-brain = Кто‑то пытается дать разряд вашему мозгу.
# BandaStation: code/modules/surgery/operations/operation_revival.dm
you-successfully-shock-s-brain-with = Вам удаётся успешно ударить мозг { $a1 } разрядом с помощью { CASE($a2, "acc") }...
# BandaStation: code/modules/surgery/operations/operation_revival.dm
sends-a-powerful-shock-to-s-brain = { CAPITALIZE($a1) } посылает мощный разряд в мозг { $a2 } с помощью { CASE($a3, "acc") }...
# BandaStation: code/modules/surgery/operations/operation_revival.dm
sends-a-powerful-shock-to-s-brain-2 = { CAPITALIZE($a1) } посылает мощный разряд в мозг { $a2 }...
# BandaStation: code/modules/surgery/operations/operation_revival.dm
wakes-up-alive-and-aware = ...{ $a1 } приходит в себя - живой и в сознании!
# machine draft
convulse-then-lie-still = ...{ WORD($a1) } дёрга{ GENDER($a1) ->
        [female] ется
        [neuter] ется
        [plural] ются
       *[male] ется
    } в конвульсиях и замира{ GENDER($a1) ->
        [female] ет
        [neuter] ет
        [plural] ют
       *[male] ет
    }.
# machine draft
you-shock-s-brain-with-but-nt = Вы бьёте током мозг { CASE($a1, "gen") } с помощью { CASE($a2, "gen") }, но реакции нет.
# machine draft
shocks-s-brain-with-but-nt-react = { CAPITALIZE(CASE($a1, "nom")) } бьёт током мозг { CASE($a2, "gen") } с помощью { CASE($a3, "gen") }, но реакции нет.
