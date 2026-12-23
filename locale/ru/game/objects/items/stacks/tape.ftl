# machine draft
you-rip-off-a-piece-of-tape = Вы отрываете кусок ленты.
# machine draft
you-could-rip-a-piece-off-by = Вы можете оторвать кусок пустой рукой.
# machine draft
is-already-coated-in = { CAPITALIZE(CASE($a1, "nom")) } уже покрыт{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { CASE($a2, "ins") }!
# machine draft
begins-wrapping-with = { CAPITALIZE(CASE($a1, "nom")) } начинает обматывать { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
you-begin-wrapping-with = Вы начинаете обматывать { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
you-turn-into-with = Вы превращаете { CASE($a1, "acc") } в { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
you-finish-wrapping-with = Вы заканчиваете оборачивать { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
text = { $a1 } { $a2 }
# machine draft
is-not-damaged = { CAPITALIZE(CASE($a1, "nom")) } не повреждён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
begins-repairing-with = { CAPITALIZE(CASE($a1, "nom")) } начинает чинить { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
you-begin-repairing-with = Вы начинаете чинить { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
you-finish-repairing-with = Вы заканчиваете чинить { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
cannot-be-repaired-with-duct-tape = нельзя починить скотчем!
