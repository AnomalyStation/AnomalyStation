# machine draft
is-uttering-last-words-into-it-looks = { CAPITALIZE(CASE($a1, "nom")) } произносит { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } последние слова в { CASE($a3, "acc") }! Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a4) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
# BandaStation: code/game/objects/items/devices/megaphone.dm
aaaaaaaaaaaarghhhhh = АААААААААААААА!!!!
# machine draft
needs-to-recharge = { CAPITALIZE(CASE($a1, "nom")) } нужно перезарядить!
# machine draft
voice-synthesizer-overloaded = голосовой синтезатор перегружен
