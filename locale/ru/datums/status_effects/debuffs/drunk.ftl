# machine draft
slightly-flushed = { CAPITALIZE(CASE($a1, "nom")) } слегка покраснел{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    }.
# machine draft
flushed = { $a1 } { $a2 } смыт{ GENDER($a2) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
quite-flushed-and-breath-smells-of-alcoh = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } совсем раскраснел{ GENDER($a1) ->
       *[male] ся
        [female] ась
        [neuter] ось
        [plural] ись
    }, и { $a3 } дыхание пахнет алкоголем.
# machine draft
look-like-a-drunken-mess = { CAPITALIZE(CASE($a1, "nom")) } выглядит как пьяное месиво{ $a2 }.
# machine draft
a-shitfaced-slobbering-wreck = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } пьяную, пускающую слюни развалину.
# machine draft
maybe-you-should-lie-down-for-a = Может, вам стоит немного полежать...
# machine draft
you-stumbled-and-fall-over = Вы спотыкаетесь и падаете!
# machine draft
youre-so-tired-but-you-cant-miss = Вы так устали... но нельзя пропустить этот шаттл...
# machine draft
very-flushed-and-movements-jerky-with-br = Лицо сильно раскраснелось, движения дёрганые, а изо рта разит алкоголем.
