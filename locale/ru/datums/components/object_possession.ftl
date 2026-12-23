# machine draft
is-too-powerful-for-you-to-possess = { CAPITALIZE(CASE($a1, "nom")) } слишком могуществен{ GENDER($a1) ->
        [female] на
        [neuter] но
        [plural] ны
       *[other] {""}
    }, чтобы вы могли в { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } вселиться.
