# machine draft
gores-with = { CAPITALIZE(CASE($a1, "nom")) } бодает { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }!
# machine draft
you-gore-with-which-doesnt-accomplish-mu = Вы пронзаете { CASE($a1, "acc") } { CASE($a2, "ins") }, что мало что даёт, но всё же немного улучшает самочувствие.
# machine draft
gores-with-bringing-them-to-a-halt = { CAPITALIZE(CASE($a1, "nom")) } бодает { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }, заставляя остановиться!
# machine draft
you-gore-with-bringing-them-to-a = Вы бодаете { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }, заставляя остановиться!
# machine draft
gores-with-ripping-into-them = { CAPITALIZE(CASE($a1, "nom")) } поддевает { CASE($a2, "acc") } { CASE($a3, "ins") }, раздирая { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    }!
# machine draft
you-gore-with-ripping-into-them = Вы пронзаете { CASE($a1, "acc") } { CASE($a2, "ins") }, разрывая { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    }!
# machine draft
critical-strike-ready = критический удар готов
