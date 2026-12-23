# machine draft
looks-dirty-and-not-safe-to-consume = { CAPITALIZE(CASE($a1, "nom")) } { GENDER($a1) ->
       *[male] выглядит грязным и небезопасным
        [female] выглядит грязной и небезопасной
        [neuter] выглядит грязным и небезопасным
        [plural] выглядят грязными и небезопасными
    } для употребления.
