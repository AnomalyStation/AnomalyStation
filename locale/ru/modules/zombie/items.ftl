# machine draft
is-ripping-brains-out-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } вырывает себе мозги! Похоже, { GENDER($a1) ->
        [female] она пытается
        [neuter] оно пытается
        [plural] они пытаются
       *[male] он пытается
    } покончить с собой!
# machine draft
you-see-twitch-for-a-moment-as = Вы видите, как { CASE($a1, "nom") } на мгновение дёргается, а голову { CASE($a1, "gen") } покрывает { CASE($a3, "nom") } — заражение произошло.
