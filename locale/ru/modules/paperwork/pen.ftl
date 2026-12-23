# machine draft
clicked = щелчок
# machine draft
is-scribbling-numbers-all-over-self-with = { CAPITALIZE(CASE($a1, "nom")) } исписывает { GENDER($a2) ->
       *[male] себя
        [female] себя
        [neuter] себя
        [plural] себя
    } цифрами с помощью { CASE($a3, "gen") }! Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a4) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } совершить судоку...
# machine draft
you-must-be-holding-the-pen-to = Чтобы продолжить, нужно держать ручку!
# machine draft
what-angle-would-you-like-to-rotate = На какой угол вы хотите повернуть кончик ручки? (0-360)
# machine draft
rotate-pen-head = Повернуть головку ручки
# machine draft
you-rotate-the-top-of-the-pen = Вы поворачиваете верх ручки на { $a1 } { $a1 ->
        [one] градус
       *[few] градуса
        [many] градусов
    }.
# machine draft
you-stab-with-the-pen = Вы тыкаете { CASE($a1, "acc") } ручкой.
# BandaStation: code/modules/antagonists/heretic/items/eldritch_flask.dm
you-feel-a-tiny-prick = Вы чувствуете крошечный укол!
# machine draft
will-now-write-in = { CAPITALIZE(CASE($a1, "nom")) } теперь будет писать { $a2 ->
        [red] красным
        [green] зелёным
        [blue] синим
       *[black] чёрным
    }.
# machine draft
its-a-fancy-four-color-ink-pen = Это изящная четырёхцветная ручка, выбран цвет: { $a1 ->
        [red] красный
        [green] зелёный
        [blue] синий
       *[black] чёрный
    }.
# machine draft
the-blade-of-the-retracts-as-is = Лезвие { CASE($a1, "gen") } втягивается, когда { CAPITALIZE(CASE($a2, "nom")) } извлекается из { CASE($a3, "gen") }!
# machine draft
the-blade-of-the-retracts-as-is-2 = Лезвие { CASE($a1, "gen") } втягивается, когда { CAPITALIZE(CASE($a2, "nom")) } убирают от вас!
# machine draft
you-hear-an-energy-blade-retract = Вы слышите, как втягивается энергетический клинок!
# machine draft
forcefully-rams-the-pen-into-their-mouth = { CAPITALIZE(CASE($a1, "nom")) } с силой засовывает ручку себе в рот!
# machine draft
text = { $a1 }: { $a2 ->
        [active] активный режим
       *[concealed] скрытый режим
    }
# machine draft
active = активен
# machine draft
concealed = скрытый
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
extended = вытянут
# machine draft
retracted = втянуто
# machine draft
to-initiate-the-surrender-prompt-simply = Чтобы вызвать запрос на сдачу, просто нажмите на человека рядом с вами.
# BandaStation: code/modules/antagonists/changeling/powers/mutations.dm
not-ready = не готово!
# machine draft
created-a-security-hologram = { CAPITALIZE(CASE($a1, "nom")) } создаёт голограмму службы безопасности!
# machine draft
its-an-expensive-fountain-pen-the-nib = Это дорогая { $a1 } перьевая ручка. Перо довольно острое.
# machine draft
is-holding-a-pen-up-to-their = { CAPITALIZE(CASE($a1, "nom")) } подносит ручку ко рту! Похоже на попытку самоубийства!
# machine draft
requests-your-immediate-surrender-you-ar = { CAPITALIZE(CASE($a1, "nom")) } требует вашей немедленной капитуляции! У вас 30 секунд, чтобы подчиниться!
