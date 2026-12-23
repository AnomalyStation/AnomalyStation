# machine draft
look-like-you-could-smash-with = { CAPITALIZE(CASE($a1, "nom")) } выгляд{ GENDER($a1) ->
       *[male] ит
        [female] ит
        [neuter] ит
        [plural] ят
    } так, будто вы можете разбить { CASE($a2, "acc") } с помощью <b>{ CASE($a3, "gen") }</b>.
# machine draft
look-nearly-dry = { CAPITALIZE(CASE($a1, "nom")) } выглядит почти сухим.
# machine draft
look-a-little-wet = { CAPITALIZE(CASE($a1, "nom")) } выгляд{ $a2 } немного мокрым.
# machine draft
look-freshly-poured = { CAPITALIZE(CASE($a1, "nom")) } выгляд{ $a2 } только что налитым.
# machine draft
you-start-smashing = Вы начинаете разбивать { CASE($a1, "acc") }...
# machine draft
you-break = Вы ломаете { CASE($a1, "acc") }.
# machine draft
you-reshape = Вы переформовываете { CASE($a1, "acc") }.
