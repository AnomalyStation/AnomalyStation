# BandaStation: code/game/objects/items/storage/boxes/job_boxes.dm
hugs = { CAPITALIZE($a1) } обнимает { $a2 }.
# BandaStation: code/game/objects/items/storage/boxes/job_boxes.dm
you-hug = Вы обнимаете { $a1 }.
# machine draft
items-inside = внутри предметы!
# machine draft
wheels-added-honk = колёса добавлены, хонк!
# machine draft
its-it-looks-like-committed-suicide = Это { $a1 }! Похоже, { WORD($a2) } покончил{ GENDER($a2) ->
        [female] а
        [neuter] о
        [plural] и
       *[male] {""}
    } с собой!
# machine draft
clamps-the-box-of-hugs-on-jugular = { CAPITALIZE(CASE($a1, "nom")) } прижимает коробку объятий к своей яремной вене! Видимо, коробка оказалась не такой уж и ласковой..
# machine draft
opens-and-gets-consumed-by-it-looks = { CAPITALIZE(CASE($a1, "nom")) } открывает { CASE($a2, "acc") } и даёт себя поглотить! Похоже, это попытка покончить с собой!
# machine draft
large = { GENDER($a1) ->
         [female] большая
         [neuter] большое
         [plural] большие
        *[other] большой
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
         [female] большой
         [neuter] большого
         [plural] больших
        *[other] большого
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
         [female] большой
         [neuter] большому
         [plural] большим
        *[other] большому
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
         [female] большую
         [neuter] большое
         [plural] большие
        *[other] большой
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
         [female] большой
         [neuter] большим
         [plural] большими
        *[other] большим
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
         [female] большой
         [neuter] большом
         [plural] больших
        *[other] большом
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
