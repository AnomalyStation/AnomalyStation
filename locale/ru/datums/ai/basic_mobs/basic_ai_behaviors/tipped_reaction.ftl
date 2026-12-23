# machine draft
looks-at = { CAPITALIZE(CASE($a1, "nom")) } смотрит на { CASE($a2, "acc") } { $a3 }.
# machine draft
you-look-at = Вы смотрите на { CASE($a1, "acc") } { $a2 }.
# machine draft
seems-resigned-to-its-fate = { CAPITALIZE(CASE($a1, "nom")) }, кажется, смирил{ GENDER($a1) ->
       *[male] ся
        [female] ась
        [neuter] ось
        [plural] ись
    } со своей судьбой.
# machine draft
you-resign-yourself-to-your-fate = Вы смиряетесь со своей судьбой.
