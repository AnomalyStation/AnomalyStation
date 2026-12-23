# machine draft
on-shatter = { GENDER($a1) ->
        [plural] { CAPITALIZE(CASE($a1, "nom")) } на { CASE($a2, "pre") } разлетаются вдребезги!
       *[other] { CAPITALIZE(CASE($a1, "nom")) } на { CASE($a2, "pre") } разлетается вдребезги!
    }
