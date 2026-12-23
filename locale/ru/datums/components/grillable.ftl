# machine draft
turns-into = <span class='{ $a1 }'>{ CAPITALIZE(CASE($a2, "nom")) } превращается в { CASE($a3, "acc") }!</span>
# machine draft
can-be-into-some = { CAPITALIZE(CASE($a1, "acc")) } можно <b>поджарить на гриле</b> и получить { CASE($a3, "acc") }.
# machine draft
grilled = на гриле
# machine draft
can-be-into = { CAPITALIZE(CASE($a1, "acc")) } можно <b>поджарить на гриле</b> и получить { CASE($a3, "acc") }.
# machine draft
probably-needs-to-be-cooked-a-bit = { CAPITALIZE(CASE($a1, "nom")) }, вероятно, нужно приготовить ещё немного!
# machine draft
seems-to-be-almost-finished-cooking = { CAPITALIZE(CASE($a1, "nom")) }, похоже, почти доготовлен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
should-probably-not-be-put-on-the = { CAPITALIZE(CASE($a1, "nom")) } лучше не класть на гриль.
