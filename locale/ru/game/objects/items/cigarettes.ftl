# machine draft
is-already-lit = { CAPITALIZE(CASE($a1, "nom")) } уже горит!
# machine draft
holds-out-for-and-lights = { CAPITALIZE(CASE($a1, "nom")) } протягивает { CASE($a2, "acc") } { CASE($a3, "dat") } и поджигает { CASE($a4, "acc") }.
# machine draft
no-air = нет воздуха!
# machine draft
there-is-nothing-to-smoke = Нечего курить!
# machine draft
you-dip-into = Вы окунаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# machine draft
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
burns-up = { CAPITALIZE(CASE($a1, "nom")) } сгорает!
# machine draft
s-burns-up-as-fall-to-the = { CAPITALIZE(CASE($a2, "nom")) } { CASE($a1, "gen") } сгорает и падает на землю!
# machine draft
the-solution-violently-explodes = Раствор яростно взрывается!
# machine draft
your-goes-out = { CAPITALIZE(CASE($a1, "nom")) } гаснет.
# machine draft
exhales-a-large-cloud-of-smoke-from = { CAPITALIZE(CASE($a1, "nom")) } выдыхает большое облако дыма из { CASE($a2, "gen") }.
# machine draft
you-exhale-a-large-cloud-of-smoke = Вы выдыхаете большое облако дыма из { CASE($a1, "gen") }.
# machine draft
exhales-a-large-cloud-of-smoke-from-2 = { CAPITALIZE(CASE($a1, "nom")) } выдыхает большое облако дыма из { CASE($a2, "gen") } прямо в лицо { CASE($a3, "dat") }!
# machine draft
you-exhale-a-large-cloud-of-smoke-2 = Вы выдыхаете большое облако дыма из { CASE($a1, "gen") } прямо в лицо { CASE($a2, "dat") }.
# machine draft
you-get-a-face-full-of-smoke = Вам в лицо бьёт дым из { CASE($a2, "gen") } { CASE($a1, "gen") }!
# machine draft
exhales-a-large-cloud-of-smoke-from-3 = { CAPITALIZE(CASE($a1, "nom")) } выдыхает большое облако дыма из { CASE($a2, "gen") } на { CASE($a3, "acc") }.
# machine draft
you-exhale-a-large-cloud-of-smoke-3 = Вы выдыхаете большое облако дыма из { CASE($a1, "gen") } на { CASE($a2, "acc") }.
# machine draft
calmly-drops-and-treads-on-putting-it = { CAPITALIZE(CASE($a1, "nom")) } спокойно падает и топчет { CASE($a2, "acc") }, мгновенно гася { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    }.
# machine draft
pinches-out = { CAPITALIZE(CASE($a1, "nom")) } тушит { CASE($a2, "acc") }.
# machine draft
lights-with-s-burning-body-what-a = { CAPITALIZE(CASE($a1, "nom")) } поджигает { CASE($a2, "acc") } о горящее тело { CASE($a3, "gen") }. Какой хладнокровный крутой парень.
# machine draft
is-already-lit-2 = { CAPITALIZE(CASE($a1, "nom")) } уже зажжён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
holds-out-for-and-lights-2 = { CAPITALIZE(CASE($a1, "nom")) } подносит { CASE($a2, "acc") } { CASE($a3, "dat") } и поджигает { CASE($a5, "acc") }.
# machine draft
puts-out = { CAPITALIZE(CASE($a1, "nom")) } тушит { CASE($a2, "acc") }.
# machine draft
you-put-out = Вы тушите { CASE($a1, "acc") }.
# machine draft
it-is-already-packed = Уже упаковано!
# machine draft
it-has-to-be-dried-first = Сначала нужно высушить!
# machine draft
you-stuff-into = Вы запихиваете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
you-empty-onto = Вы высыпаете { CASE($a1, "acc") } на { CASE($a2, "acc") }.
# machine draft
is-puffin-hard-on-dat-vape-trying = { CAPITALIZE(CASE($a1, "nom")) } жадно тянет этот вейп, { GENDER($a2) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a2) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } уйти в вейп-жизнь на совсем другой плоскости бытия!
# machine draft
you-open-the-cap-on = Вы открываете крышку { CASE($a1, "gen") }.
# machine draft
you-close-the-cap-on = Вы закрываете крышку { CASE($a1, "gen") }.
# machine draft
you-increase-the-voltage-of = Вы повышаете напряжение { CASE($a1, "gen") }.
# machine draft
you-decrease-the-voltage-of = Вы понижаете напряжение { CASE($a1, "gen") }.
# machine draft
cant-be-modified = { CAPITALIZE(CASE($a1, "nom")) } нельзя изменить!
# machine draft
open-the-cap-first = сначала откройте крышку!
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
already-emagged = уже емагнут!
# machine draft
voltage-maximized = напряжение максимальное
# machine draft
you-empty-of-all-reagents = Вы опустошаете { CASE($a1, "acc") } от всех реагентов.
# machine draft
you-need-to-close-the-cap-first = Сначала нужно закрыть крышку!
# machine draft
you-start-puffing-on-the-vape = Вы начинаете затягиваться вейпом.
# machine draft
suddenly-explodes-in-your-mouth = { CAPITALIZE(CASE($a1, "nom")) } внезапно взрывается у вас во рту!
# machine draft
is-huffing-as-quickly-as-can-it = { CAPITALIZE(CASE($a1, "nom")) } изо всех сил затягивается { CASE($a2, "ins") }! Похоже, это попытка заработать себе рак.
# machine draft
packed = { CASE($a2, "nom") } с { CASE($a1, "ins") }
    .gen = { CASE($a2, "gen") } с { CASE($a1, "ins") }
    .dat = { CASE($a2, "dat") } с { CASE($a1, "ins") }
    .acc = { CASE($a2, "acc") } с { CASE($a1, "ins") }
    .ins = { CASE($a2, "ins") } с { CASE($a1, "ins") }
    .pre = { CASE($a2, "pre") } с { CASE($a1, "ins") }
    .gender = { GENDER($a2) }
# machine draft
empty = { GENDER($a1) ->
        [female] пустая
        [neuter] пустое
        [plural] пустые
       *[other] пустой
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
        [female] пустой
        [plural] пустых
       *[other] пустого
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] пустой
        [plural] пустым
       *[other] пустому
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] пустую
        [neuter] пустое
        [plural] пустые
       *[other] пустой
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] пустой
        [plural] пустыми
       *[other] пустым
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] пустой
        [plural] пустых
       *[other] пустом
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
lit = { GENDER($a1) ->
         [female] зажжённая
         [neuter] зажжённое
         [plural] зажжённые
        *[other] зажжённый
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
         [female] зажжённой
         [neuter] зажжённого
         [plural] зажжённых
        *[other] зажжённого
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
         [female] зажжённой
         [neuter] зажжённому
         [plural] зажжённым
        *[other] зажжённому
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
         [female] зажжённую
         [neuter] зажжённое
         [plural] зажжённые
        *[other] зажжённый
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
         [female] зажжённой
         [neuter] зажжённым
         [plural] зажжёнными
        *[other] зажжённым
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
         [female] зажжённой
         [neuter] зажжённом
         [plural] зажжённых
        *[other] зажжённом
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
burnt = { GENDER($a1) ->
         [female] сгоревшая
         [neuter] сгоревшее
         [plural] сгоревшие
        *[other] сгоревший
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
         [female] сгоревшей
         [neuter] сгоревшего
         [plural] сгоревших
        *[other] сгоревшего
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
         [female] сгоревшей
         [neuter] сгоревшему
         [plural] сгоревшим
        *[other] сгоревшему
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
         [female] сгоревшую
         [neuter] сгоревшее
         [plural] сгоревшие
        *[other] сгоревший
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
         [female] сгоревшей
         [neuter] сгоревшим
         [plural] сгоревшими
        *[other] сгоревшим
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
         [female] сгоревшей
         [neuter] сгоревшем
         [plural] сгоревших
        *[other] сгоревшем
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
broken = { GENDER($a1) ->
         [female] сломанная
         [neuter] сломанное
         [plural] сломанные
        *[other] сломанный
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
         [female] сломанной
         [neuter] сломанного
         [plural] сломанных
        *[other] сломанного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
         [female] сломанной
         [neuter] сломанному
         [plural] сломанным
        *[other] сломанному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
         [female] сломанную
         [neuter] сломанное
         [plural] сломанные
        *[other] сломанный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
         [female] сломанной
         [neuter] сломанным
         [plural] сломанными
        *[other] сломанным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
         [female] сломанной
         [neuter] сломанном
         [plural] сломанных
        *[other] сломанном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
this-one-is-lit = { $a1 } Эта подожжена.
# machine draft
this-one-has-seen-better-days = { $a1 } Эта явно видала лучшие дни.
# machine draft
this-one-is-broken = { $a1 } Эта сломана.
