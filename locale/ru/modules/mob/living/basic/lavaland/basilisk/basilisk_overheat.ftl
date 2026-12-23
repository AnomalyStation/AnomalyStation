# machine draft
is-getting-fired-up = { CAPITALIZE(CASE($a1, "nom")) } разогревается!
# machine draft
seems-to-have-cooled-down = { CAPITALIZE(CASE($a1, "nom")) }, похоже, остыл{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    }.
