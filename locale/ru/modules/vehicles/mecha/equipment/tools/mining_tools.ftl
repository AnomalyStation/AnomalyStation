# machine draft
starts-to-drill = { CAPITALIZE(CASE($a1, "nom")) } начинает сверлить { CASE($a2, "acc") }.
# machine draft
starts-to-drill-you = { CAPITALIZE(CASE($a1, "nom")) } начинает сверлить вас!
# machine draft
you-hear-drilling = Вы слышите сверление.
# machine draft
is-drilling-with = { CAPITALIZE(CASE($a1, "nom")) } сверлит { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }!
# machine draft
is-drilling-you-with = { CAPITALIZE(CASE($a1, "nom")) } сверлит вас с помощью { CASE($a2, "gen") }!
# machine draft
is-too-durable-to-drill-through = { CAPITALIZE(CASE($a1, "nom")) } слишком прочен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }, чтобы просверлить.
# machine draft
active-gibtonite-ore-deposit-detected-sa = Обнаружено активное месторождение гибтонитовой руды! Протоколы безопасности не дают продолжить бурение.
