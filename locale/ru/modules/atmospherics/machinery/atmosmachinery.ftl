# machine draft
is-on-layer = { CAPITALIZE(CASE($a1, "nom")) } на слое { $a2 }.
# machine draft
alt-click-to-crawl-through-it = Alt-клик, чтобы проползти через это.
# machine draft
you-begin-to-unfasten = Вы начинаете откручивать { CASE($a1, "acc") }...
# machine draft
as-you-begin-unwrenching-a-gush-of = Когда вы начинаете откручивать { CASE($a1, "acc") }, вам в лицо бьёт поток воздуха... может, стоит передумать?
# machine draft
unfastens = { CAPITALIZE(CASE($a1, "nom")) } откручивает { CASE($a2, "acc") }.
# machine draft
you-unfasten = Вы откручиваете { CASE($a1, "acc") }.
# machine draft
you-hear-ratchet = Вы слышите трещотку.
# machine draft
is-sent-flying-by-pressure = { CAPITALIZE(CASE($a1, "nom")) } отброшен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } давлением!
# machine draft
the-pressure-sends-you-flying = Давление отправляет вас в полёт!
