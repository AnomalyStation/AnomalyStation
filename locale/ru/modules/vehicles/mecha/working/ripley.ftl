# machine draft
you-lean-on-the-back-of-and = Вы наваливаетесь на заднюю часть { CASE($a1, "gen") } и начинаете толкать, чтобы он выпал из { CASE($a2, "gen") }.
# machine draft
you-successfully-pushed-out-of = Вы успешно выталкиваете { CASE($a1, "acc") } из { CASE($a2, "gen") }!
# machine draft
you-fail-to-push-out-of = Вам не удаётся вытолкнуть { CASE($a1, "acc") } из { CASE($a2, "gen") }!
# machine draft
you-unload = Вы разряжаете { CASE($a1, "acc") }.
# machine draft
you-dont-have-the-room-to-remove = У вас нет места, чтобы извлечь { CASE($a1, "acc") }!
# machine draft
you-begin-attempting-a-breakout-this-wil = Вы начинаете попытку вырваться. (Это займёт около { $a1 }, и { $a2 } должн{ GENDER($a2) ->
       *[male] ен
        [female] на
        [neuter] но
        [plural] ны
    } оставаться на месте.)
# machine draft
you-break-out-of-the = Вы вырываетесь из { CASE($a1, "gen") }.
# machine draft
has-managed-to-open-the-hatch-and = { CAPITALIZE(CASE($a1, "dat")) } удаётся открыть люк, и вы вываливаетесь наружу вместе с { GENDER($a1) ->
        [female] ней
        [plural] ними
       *[male] ним
    }. Вы свободны!
