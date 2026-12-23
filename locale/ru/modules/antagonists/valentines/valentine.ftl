# machine draft
protect-your-date-all-other-laws-still = Защищайте своего спутника, { CASE($a1, "acc") }. Все остальные законы по-прежнему действуют в ситуациях, не касающихся вашего спутника.
# machine draft
protect-your-date-all-other-laws-still-2 = Защищайте своего спутника, { CASE($a1, "acc") }. Все остальные законы по-прежнему действуют в ситуациях, не связанных с вашим спутником.
# machine draft
youre-on-a-date-with-protect-at = Вы на свидании с { CASE($a1, "ins") }! Защищайте { CASE($a2, "acc") } любой ценой. Это приоритетнее всех остальных ваших обязательств.
# machine draft
had-no-date = У { CASE($a1, "gen") } не было даты!
# machine draft
and-had-a-successful-date = { CAPITALIZE(CASE($a1, "nom")) } и { CAPITALIZE(CASE($a2, "nom")) } успешно сходили на свидание!
# machine draft
failed-to-protect-date = { CAPITALIZE(CASE($a1, "dat")) } не удалось защитить { CASE($a2, "acc") } — свою пару на свидании!
# machine draft
and-both-failed-to-protect-each-other = { CAPITALIZE(CASE($a1, "nom")) } и { CAPITALIZE(CASE($a2, "nom")) } оба не смогли защитить друг друга на своём свидании!
# machine draft
was-a-third-wheel-but-protected = { CAPITALIZE(CASE($a1, "nom")) } { GENDER($a1) ->
       *[male] был лишним
        [female] была лишней
        [neuter] было лишним
        [plural] были лишними
    }, но { GENDER($a1) ->
       *[male] защитил
        [female] защитила
        [neuter] защитило
        [plural] защитили
    } { CASE($a2, "acc") }!
# machine draft
was-a-third-wheel-but-failed-to = { CAPITALIZE(CASE($a1, "nom")) } был{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } третьим лишним, но не смог{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } защитить { CASE($a2, "acc") }!
# machine draft
protect-your-date = Защитите { CASE($a1, "acc") }, вашу пару.
# machine draft
be-a-good-wingman-for-your-master = Будьте хорошим помощником в любовных делах своему ведущему ИИ. Помогите ему защитить его пару — { CASE($a2, "acc") }.
