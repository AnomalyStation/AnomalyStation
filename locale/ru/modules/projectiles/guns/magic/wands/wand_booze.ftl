# machine draft
puts-the-up-to-mouth-and-starts = { CAPITALIZE(CASE($a1, "nom")) } подносит { CASE($a2, "acc") } ко рту и начинает жадно пить!
# machine draft
pours-a-constant-stream-of-booze-into = { CAPITALIZE(CASE($a1, "nom")) } непрерывно вливает выпивку себе в рот — { WORD($a3) } вот-вот лопн{ GENDER($a3) ->
        [plural] ут
       *[other] ет
    }!
