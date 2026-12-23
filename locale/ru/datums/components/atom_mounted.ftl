# machine draft
is-currently-supporting-deconstruction-o = { CAPITALIZE(CASE($a1, "nom")) } сейчас поддерживает { CASE($a2, "acc") }. Разборка или чрезмерный урон приведут к тому, что { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } { $a3 }.
# machine draft
text = { $a1 }
# machine draft
fall-to-the-ground = падают на землю
# machine draft
falls-apart = { CAPITALIZE(CASE($a1, "nom")) } разваливается!
