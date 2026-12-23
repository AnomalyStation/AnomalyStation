# machine draft
melts-away = { CAPITALIZE(CASE($a1, "nom")) } плавится!
# machine draft
looks-like-this-was-some-time-ago = Похоже, когда-то это был{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } { $a1 }.
# machine draft
this-is-a-generation = Это { $a1 }-е поколение { CASE($a2, "gen") }!
# machine draft
scan-shroom-stats = Сканировать параметры грибов
# machine draft
scan-shroom-chemicals = Сканировать химию грибов
