# BandaStation: code/modules/mob/mob_say.dm
message-not-sent-due-to-slowmode-please = Сообщение не было отправлено из-за слоумода. Пожалуйста, ждите { $a1 } секунд между сообщениями.{"\u000A"}"{ $a2 }"
# BandaStation: code/modules/mob/living/living_say.dm
something-but-the-motions-are-too-subtle = { $a1 } { $a2 } что-то, но движения едва заметны, чтобы разобрать их.
# machine draft
something-but-you-are-too-far-away = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } что-то, но вы слишком далеко, чтобы услышать { CASE($a3, "acc") }.
# BandaStation: code/modules/mob/living/living_say.dm
something-but-you-cannot-hear = { $a1 } { $a2 } что-то, но вы не слышите { GENDER($a3) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    }.
# BandaStation: code/modules/mob/living/living_say.dm
you-cant-hear-yourself = Вы не слышите себя!
# machine draft
in-last-breath = { CAPITALIZE(CASE($a1, "nom")) } в { CASE($a2, "pre") } последнем вздохе
# BandaStation: modular_bandastation/translations/public/ru_verbs.toml
loosely-signs = размашисто жестикулирует
# BandaStation: modular_bandastation/translations/public/ru_verbs.toml
slurs = ругается
# BandaStation: modular_bandastation/translations/public/ru_verbs.toml
shakily-signs = неуверенно жестикулирует
# BandaStation: modular_bandastation/translations/public/ru_verbs.toml
stammers = заикается
# BandaStation: modular_bandastation/translations/public/ru_verbs.toml
incoherently-signs = бессвязно жестикулирует
# BandaStation: modular_bandastation/translations/public/ru_verbs.toml
gibbers = тараторит
