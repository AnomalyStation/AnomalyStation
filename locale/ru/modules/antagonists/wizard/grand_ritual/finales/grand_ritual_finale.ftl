# machine draft
this-ritual-will-be-available-to-begin = {" "}<i>Этот ритуал можно будет начать проводить через { $a1 }</i>
# machine draft
kill-the-one-who-did-this = Убейте { CASE($a1, "acc") }, того, кто это сделал.
# machine draft
no-this-isnt-right = Нет! Это неправильно!
# machine draft
summoned-magic = { CAPITALIZE(CASE($a1, "nom")) } призвал{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } магию
