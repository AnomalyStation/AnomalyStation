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
# machine draft
text = { WORD($a1) } { WORD($a2) }
# machine draft
text-2 = { WORD($a1) }{ WORD($a2) }
# machine draft
at-least-it-used-to = { $a1 } По крайней мере, когда-то.
# machine draft
worn-out = { GENDER($a1) ->
         [female] сточенная
         [neuter] сточенное
         [plural] сточенные
        *[other] сточенный
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
         [female] сточенной
         [neuter] сточенного
         [plural] сточенных
        *[other] сточенного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
         [female] сточенной
         [neuter] сточенному
         [plural] сточенным
        *[other] сточенному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
         [female] сточенную
         [neuter] сточенное
         [plural] сточенные
        *[other] сточенный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
         [female] сточенной
         [neuter] сточенным
         [plural] сточенными
        *[other] сточенным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
         [female] сточенной
         [neuter] сточенном
         [plural] сточенных
        *[other] сточенном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
