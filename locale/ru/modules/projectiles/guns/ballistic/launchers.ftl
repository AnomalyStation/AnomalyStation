# machine draft
you-aim-at-the-ground-to-perform = Вы направляете { CASE($a1, "acc") } в землю, чтобы совершить безумный ракетный прыжок...
# machine draft
looks-about-the-room-realizing-still-the = { CAPITALIZE(CASE($a1, "nom")) } оглядывает комнату, понимая, что { GENDER($a2) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } всё ещё здесь. { GENDER($a3) ->
       *[male] Он
        [female] Она
        [neuter] Оно
        [plural] Они
    } принима{ GENDER($a3) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } засовывать { CASE($a4, "acc") } себе в глотку и душить { GENDER($a5) ->
       *[male] себя
        [female] себя
        [neuter] себя
        [plural] себя
    } им!
# machine draft
you-look-around-after-realizing-youre-st = Осознав, что вы всё ещё здесь, вы оглядываетесь, а затем душите себя до смерти с помощью { CASE($a1, "gen") }!
# machine draft
aims-at-the-ground-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } целится из { CASE($a2, "gen") } в землю! Похоже на безумный ракетный прыжок!
