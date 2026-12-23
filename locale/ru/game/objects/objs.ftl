# machine draft
with = { CAPITALIZE(CASE($a1, "nom")) } { WORD($a2) } { CASE($a3, "acc") } с помощью { CASE($a4, "gen") }{ WORD($a5) }
# machine draft
you-with = Вы { WORD($a1) } { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }{ WORD($a4) }
# BandaStation: code/game/objects/objs.dm
renameable = с возможностью переименования
# BandaStation: code/game/objects/objs.dm
use-a-pen-on-it-to-rename = Используйте ручку на предмете, чтобы переименовать его или изменить его описание.
# BandaStation: code/game/objects/objs.dm
conductive = проводящий
# BandaStation: code/game/objects/objs.dm
it-appears-to-be-a-good-conductor = Похоже, это является хорошим проводником электричества.
# BandaStation: code/game/objects/objs.dm
needs-to-be-on-the-floor-to = { CAPITALIZE(CASE($a1, "nom")) } не имеет под собой пол, к которому можно было бы прикрутить!
# BandaStation: code/game/objects/objs.dm
you-fail-to-secure = Вам не удалось прикрутить { CASE($a1, "acc") }.
# machine draft
you-begin-securing = Вы начинаете { $a1 ->
         [un] откреплять
        *[other] закреплять
    } { CASE($a2, "acc") }...
# machine draft
you-secure = Вы { $a1 ->
         [un] открепляете
        *[other] закрепляете
    } { CASE($a2, "acc") }.
