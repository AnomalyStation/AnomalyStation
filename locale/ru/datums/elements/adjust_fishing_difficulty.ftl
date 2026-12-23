# machine draft
holding = Держит { CASE($a1, "acc") }
# machine draft
wearing = Носит { CASE($a1, "acc") }
# machine draft
buckling-to = Пристёгивание к { GENDER($a1) ->
        [female] ней
        [plural] ним
       *[other] нему
    }
# machine draft
will-make-fishing-easier = { CAPITALIZE(CASE($a1, "nom")) } облегчит рыбалку{ $a2 }.
# machine draft
will-make-fishing-harder = { CAPITALIZE(CASE($a1, "nom")) } затруднит рыбалку{ $a2 }.
