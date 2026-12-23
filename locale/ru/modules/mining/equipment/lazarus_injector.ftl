# BandaStation: code/modules/mob/living/basic/vermin/mouse.dm
invalid-creature = недопустимое существо!
# machine draft
its-not-dead = оно не мертво!
# machine draft
injects-with-reviving-it = { CAPITALIZE(CASE($a1, "nom")) } вводит { CASE($a2, "dat") } { CASE($a3, "acc") }, возвращая { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } к жизни.
# machine draft
is-empty = { CAPITALIZE(CASE($a1, "nom")) } пуст{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
the-display-on-seems-to-be-flickering = Дисплей { CASE($a1, "gen") } мерцает.
