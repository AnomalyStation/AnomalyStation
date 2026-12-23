# machine draft
sweating-bullets = { CAPITALIZE(WORD($a1)) } облива{ GENDER($a1) ->
        [female] ется
        [neuter] ется
        [plural] ются
       *[male] ется
    } потом!
# machine draft
shivering = { CAPITALIZE(WORD($a1)) } дрож{ GENDER($a1) ->
        [female] ит
        [neuter] ит
        [plural] ат
       *[male] ит
    }!
