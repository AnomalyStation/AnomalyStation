# machine draft
the-sharpening-block-is-too-worn-to = Точильный брусок слишком изношен, чтобы использовать его снова!
# machine draft
is-much-too-powerful-to-sharpen-further = { CAPITALIZE(CASE($a1, "nom")) } слишком мощный, чтобы заточить его ещё сильнее!
# machine draft
you-can-only-sharpen-items-that-are = Вы можете точить только уже острые предметы, например ножи!
# machine draft
you-dont-think-will-be-the-thing = Вы сомневаетесь, что изменится { $a1 }, если использовать его на { CASE($a2, "pre") }!
# machine draft
is-not-able-to-be-sharpened-right = { CAPITALIZE(CASE($a1, "nom")) } сейчас нельзя заточить!
# machine draft
has-already-been-refined-before-it-canno = { CAPITALIZE(CASE($a1, "nom")) } уже был{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } очищен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } ранее. Дальше заострить нельзя!
# machine draft
sharpens-with = { CAPITALIZE(CASE($a1, "nom")) } затачивает { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }!
# machine draft
you-sharpen-making-it-much-more-deadly = Вы затачиваете { CASE($a1, "acc") }, делая { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } гораздо смертоноснее прежнего.
# machine draft
worn-out-2 = изношенный{" "}
