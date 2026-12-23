# machine draft
look-slightly-dented = { CAPITALIZE(CASE($a1, "nom")) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } слегка помят{ GENDER($a1) ->
        [female] ой
        [neuter] ым
        [plural] ыми
       *[other] ым
    }.
# machine draft
look-severely-dented = { CAPITALIZE(CASE($a1, "nom")) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } сильно помят{ GENDER($a1) ->
        [female] ой
        [neuter] ым
        [plural] ыми
       *[other] ым
    }!
