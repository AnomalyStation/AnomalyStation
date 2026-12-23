# machine draft
hooks-self-to-the-electropack-and-spams = { CAPITALIZE(CASE($a1, "nom")) } подключает { GENDER($a2) ->
       *[male] себя
        [female] себя
        [neuter] себя
        [plural] себя
    } к электропакету и жмёт на спуск! Похоже, { GENDER($a3) ->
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
you-need-help-taking-this-off = Вам нужна помощь, чтобы снять это!
# machine draft
is-stuck-to-your-hand-you-cannot = { CAPITALIZE(CASE($a1, "nom")) } прилип к вашей руке, вы не можете прикрепить { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } к { CASE($a2, "dat") }!
# machine draft
you-feel-a-sharp-shock = Вы чувствуете резкий удар током!
# machine draft
you-disassemble = Вы разбираете { CASE($a1, "acc") }.
