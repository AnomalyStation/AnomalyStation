# BandaStation: code/modules/surgery/operations/operation_core.dm
operate-on-a-deceased-slime = оперирование умершего слайма
# BandaStation: code/modules/surgery/operations/operation_core.dm
you-begin-to-extract-s-core = Вы начинаете извлекать ядро из { CASE($a1, "gen") }...
# BandaStation: code/modules/surgery/operations/operation_core.dm
begins-to-extract-s-core = { CAPITALIZE($a1) } начинает извлекать ядро из { CASE($a2, "gen") }.
# machine draft
you-successfully-extract-core-from = Вы успешно извлекаете из { CASE($a3, "gen") } { $a1 } { $a1 ->
        [one] ядро
        [few] ядра
       *[many] ядер
    }.
# machine draft
successfully-extracts-core-from = { CAPITALIZE(CASE($a1, "nom")) } успешно извлекает из { CASE($a4, "gen") } { $a2 } { $a2 ->
        [one] ядро
        [few] ядра
       *[many] ядер
    }!
# BandaStation: code/modules/surgery/operations/operation_core.dm
there-arent-any-cores-left-in = Не осталось ни одного ядра в { CASE($a1, "gen") }!
