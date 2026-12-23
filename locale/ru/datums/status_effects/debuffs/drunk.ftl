# machine draft
slightly-flushed = { CAPITALIZE(CASE($a1, "nom")) } слегка покраснел{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    }.
# machine draft
flushed = { CAPITALIZE(WORD($a1)) } раскраснел{ GENDER($a1) ->
        [female] ась
        [neuter] ось
        [plural] ись
       *[male] ся
    }.
# machine draft
quite-flushed-and-breath-smells-of-alcoh = { CAPITALIZE(WORD($a1)) } заметно раскраснел{ GENDER($a1) ->
        [female] ась
        [neuter] ось
        [plural] ись
       *[male] ся
    }, изо рта пахнет алкоголем.
# machine draft
look-like-a-drunken-mess = { CAPITALIZE(WORD($a1)) } выгляд{ GENDER($a1) ->
        [female] ит
        [neuter] ит
        [plural] ят
       *[male] ит
    } как пьянь подзаборная.
# machine draft
a-shitfaced-slobbering-wreck = { CAPITALIZE(WORD($a1)) } — в стельку пьяная, пускающая слюни развалина.
# machine draft
maybe-you-should-lie-down-for-a = Может, вам стоит немного полежать...
# machine draft
you-stumbled-and-fall-over = Вы спотыкаетесь и падаете!
# machine draft
youre-so-tired-but-you-cant-miss = Вы так устали... но нельзя пропустить этот шаттл...
# machine draft
very-flushed-and-movements-jerky-with-br = Лицо сильно раскраснелось, движения дёрганые, а изо рта разит алкоголем.
