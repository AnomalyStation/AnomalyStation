# machine draft
swoops-up-high = { CAPITALIZE(CASE($a1, "nom")) } взмывает вверх!
# machine draft
is-thrown-clear-of = { CAPITALIZE(CASE($a1, "nom")) } отброшен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } от { CASE($a2, "gen") }!
# machine draft
lava-starts-to-pool-up-around-you = Лава начинает скапливаться вокруг вас!
# machine draft
encases-you-in-an-arena-of-fire = { CAPITALIZE(CASE($a1, "nom")) } заключает вас в арену из огня!
