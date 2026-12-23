# machine draft
on-s-falls-away-in-rags = { CAPITALIZE(CASE($a1, "nom")) } на { CASE($a3, "pre") } { CASE($a2, "gen") } рассыпается лохмотьями.
# machine draft
on-your-falls-away-in-rags = { CAPITALIZE(CASE($a1, "nom")) } на вашем { CASE($a2, "pre") } рассыпается лохмотьями.
# machine draft
starts-carefully-removing-from = { CAPITALIZE(CASE($a1, "nom")) } начинает осторожно снимать { CASE($a2, "acc") } с { CASE($a4, "gen") }{ $a3 ->
        [his] {""}
        [her] {""}
        [their] {""}
        [its] {""}
       *[other] {" "}у { $a3 }
    }.
# machine draft
s = { CASE($a1, "gen") }
# machine draft
you-start-carefully-removing-from = Вы начинаете осторожно снимать { CASE($a1, "acc") } с { CASE($a3, "gen") } у { $a2 ->
        [your] вас
       *[other] { $a2 }
    }...
# BandaStation: code/datums/wounds/burns.dm
your = вас
# machine draft
removing-gauze = снятие марли...
# machine draft
removing-your-gauze = снятие вашей марли...
# machine draft
finishes-removing-from = { CAPITALIZE(CASE($a1, "nom")) } заканчивает снимать { CASE($a2, "acc") } с { CASE($a4, "gen") }{ $a3 ->
        [his] {""}
        [her] {""}
        [their] {""}
        [its] {""}
       *[other] {" "}у { $a3 }
    }.
# machine draft
you-finish-removing-from = Вы заканчиваете снимать { CASE($a1, "acc") } с { CASE($a3, "gen") } у { $a2 ->
        [your] вас
       *[other] { $a2 }
    }.
# machine draft
gauze-removed = марля снята
