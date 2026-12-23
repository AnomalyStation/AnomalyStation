# machine draft
looks-at = { CAPITALIZE(CASE($a1, "nom")) } { $a3 ->
        [imploringly] умоляюще
        [pleadingly] с мольбой
       *[other] с покорным видом
    } смотрит на { CASE($a2, "acc") }.
# machine draft
you-look-at = Вы { $a2 ->
        [imploringly] умоляюще
        [pleadingly] с мольбой
       *[other] с покорным видом
    } смотрите на { CASE($a1, "acc") }.
# machine draft
seems-resigned-to-its-fate = { CAPITALIZE(CASE($a1, "nom")) }, кажется, смирил{ GENDER($a1) ->
       *[male] ся
        [female] ась
        [neuter] ось
        [plural] ись
    } со своей судьбой.
# machine draft
you-resign-yourself-to-your-fate = Вы смиряетесь со своей судьбой.
