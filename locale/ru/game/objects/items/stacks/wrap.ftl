# machine draft
baps-on-the-head-with = { CAPITALIZE(CASE($a1, "nom")) } хлопает { CASE($a2, "acc") } по голове с помощью { CASE($a3, "gen") }!
# machine draft
you-bap-on-the-head-with = Вы хлопаете { CASE($a1, "acc") } по голове с помощью { CASE($a2, "gen") }!
# machine draft
not-enough-paper = не хватает бумаги!
# machine draft
cant-be-wrapped = нельзя обернуть!
# machine draft
cant-wrap-while-open = нельзя заворачивать, пока открыто!
# machine draft
cant-wrap = не завернуть!
# machine draft
cant-wrap-while-anchored = нельзя обернуть, пока закреплено!
# machine draft
wraps = { CAPITALIZE(CASE($a1, "nom")) } оборачивает { CASE($a2, "acc") }.
# machine draft
begins-wrapping-self-in-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } начинает заворачиваться в { CASE($a3, "acc") }! Похоже, это попытка покончить с собой!
# machine draft
select-a-base-color = Выберите основной цвет
# machine draft
select-a-ribbon-color = Выберите цвет ленты
# machine draft
floppy-disk-parcel = посылка с дискетой
    .gen = посылки с дискетой
    .dat = посылке с дискетой
    .acc = посылку с дискетой
    .ins = посылкой с дискетой
    .pre = посылке с дискетой
    .gender = female
# machine draft
parcel = { $a1 ->
         [tiny] крошечная
         [small] маленькая
         [bulky] громоздкая
         [huge] огромная
         [gigantic] гигантская
        *[normal-sized] средняя
    } посылка
    .gen = { $a1 ->
         [tiny] крошечной
         [small] маленькой
         [bulky] громоздкой
         [huge] огромной
         [gigantic] гигантской
        *[normal-sized] средней
    } посылки
    .dat = { $a1 ->
         [tiny] крошечной
         [small] маленькой
         [bulky] громоздкой
         [huge] огромной
         [gigantic] гигантской
        *[normal-sized] средней
    } посылке
    .acc = { $a1 ->
         [tiny] крошечную
         [small] маленькую
         [bulky] громоздкую
         [huge] огромную
         [gigantic] гигантскую
        *[normal-sized] среднюю
    } посылку
    .ins = { $a1 ->
         [tiny] крошечной
         [small] маленькой
         [bulky] громоздкой
         [huge] огромной
         [gigantic] гигантской
        *[normal-sized] средней
    } посылкой
    .pre = { $a1 ->
         [tiny] крошечной
         [small] маленькой
         [bulky] громоздкой
         [huge] огромной
         [gigantic] гигантской
        *[normal-sized] средней
    } посылке
    .gender = female
