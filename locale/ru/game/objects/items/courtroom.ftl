# machine draft
strikes-with = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
has-sentenced-self-to-death-with-it = { CAPITALIZE(CASE($a1, "nom")) } { GENDER($a1) ->
        [female] приговорила
        [neuter] приговорило
        [plural] приговорили
       *[male] приговорил
    } себя к смерти { CASE($a3, "ins") }! Похоже, это попытка покончить с собой!
