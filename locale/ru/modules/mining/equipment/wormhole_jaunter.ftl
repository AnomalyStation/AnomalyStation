# machine draft
activates = { CAPITALIZE(CASE($a1, "nom")) } активирует { CASE($a2, "acc") }!
# machine draft
youre-having-difficulties-getting-to-wor = У вас не получается заставить { CASE($a1, "acc") } работать.
# machine draft
found-no-beacons-in-the-world-to = { CAPITALIZE(CASE($a1, "nom")) } не нашёл{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } в мире маяков, к которым можно привязать червоточину.
# machine draft
found-no-beacons-in-the-world-to-2 = { CAPITALIZE(CASE($a1, "nom")) } не нашёл{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } в мире маяков, к которым можно привязать червоточину!
# machine draft
your-overloads-and-activates = Ваш { $a1 } перегружается и активируется!
# machine draft
overloads-and-activates = { CAPITALIZE(CASE($a1, "nom")) } перегружается и активируется!
# machine draft
your-activates-saving-you-from = Ваш { $a1 } активируется, спасая вас от { CASE($a2, "gen") }!
# machine draft
falls-into = { CAPITALIZE(CASE($a1, "nom")) } падает в { CASE($a2, "acc") }!
