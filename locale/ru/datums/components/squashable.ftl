# machine draft
carefully-steps-over = { CAPITALIZE(CASE($a1, "nom")) } осторожно перешагивает через { CASE($a2, "acc") }.
# machine draft
you-carefully-step-over-to-avoid-hurting = Вы осторожно перешагиваете через { CASE($a1, "acc") }, чтобы не навредить.
# machine draft
squashed = { CAPITALIZE(CASE($a1, "nom")) } раздавил{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] и
       *[other] {""}
    } { CASE($a2, "acc") }.
# machine draft
you-squashed = Вы раздавили { CASE($a1, "acc") }.
# machine draft
avoids-getting-crushed = { CAPITALIZE(CASE($a1, "nom")) } избегает участи быть раздавленным.
# machine draft
is-crushed-under = { CAPITALIZE(CASE($a2, "nom")) } давит { CASE($a1, "acc") }.
