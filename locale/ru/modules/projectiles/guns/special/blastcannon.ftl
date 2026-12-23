# machine draft
a-bomb-is-loaded-inside = Внутри заложена бомба.
# machine draft
detaches-from = { CAPITALIZE(CASE($a1, "nom")) } отсоединяет { CASE($a2, "acc") } от { CASE($a3, "gen") }.
# machine draft
is-already-attached-to = { CAPITALIZE(CASE($a1, "nom")) } уже прикреплён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к { CASE($a2, "dat") }!
# machine draft
what-good-would-an-incomplete-bomb-do = Какой смысл в незаконченной бомбе?
# machine draft
seems-to-be-stuck-to-your-hand = { CAPITALIZE(CASE($a1, "nom")) }, похоже, прилип к вашей руке!
# machine draft
attaches-to = { CAPITALIZE(CASE($a1, "nom")) } прикрепляет { CASE($a2, "acc") } к { CASE($a3, "dat") }!
# machine draft
you-attach-bomb-to-attach-to = Вы прикрепляете bomb_to_attach к { CASE($a1, "dat") }.
# machine draft
points-at = { CAPITALIZE(CASE($a1, "nom")) } направляет { CASE($a2, "acc") } на { CASE($a3, "acc") }!
# machine draft
you-point-at = Вы направляете { CASE($a1, "acc") } на { CASE($a2, "acc") }!
# machine draft
opens-on-and-points-at = { CAPITALIZE(CASE($a1, "nom")) } открывает { CASE($a2, "acc") } на { CASE($a4, "pre") } и направляет { GENDER($a4) ->
        [female] её
        [neuter] его
        [plural] их
       *[male] его
    } на { CASE($a6, "acc") }!
# machine draft
you-open-on-your-and-point-at = Вы открываете { CASE($a1, "acc") } на { CASE($a2, "pre") } и направляете { GENDER($a2) ->
        [female] её
        [neuter] его
        [plural] их
       *[male] его
    } на { CASE($a4, "acc") }!
# machine draft
lets-out-a-little-phut = { CAPITALIZE(CASE($a1, "nom")) } издаёт тихое «пхут».
# machine draft
fires-a-blast-wave-at = { CAPITALIZE(CASE($a1, "nom")) } выпускает ударную волну в { CASE($a2, "acc") }!
# machine draft
you-fire-a-blast-wave-at = Вы выпускаете ударную волну в { CASE($a1, "acc") }!
# machine draft
suddenly-goes-off = { CAPITALIZE(CASE($a1, "nom")) } внезапно срабатывает{ $a2 }!
# machine draft
in-s-hands = {" "}в руках { CASE($a1, "gen") }
# machine draft
in-your-hands = {" "}в ваших руках
# machine draft
suddenly-goes-off-2 = { CAPITALIZE(CASE($a1, "nom")) } внезапно срабатывает!
