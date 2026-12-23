# machine draft
ruptured-with-you-in-it = { CAPITALIZE(CASE($a1, "nom")) } разорван{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }, пока вы были внутри!
# machine draft
you-set-the-resonators-fields-to-work = Вы настраиваете поля резонатора на работу в качестве матричных ловушек.
# machine draft
you-set-the-resonators-fields-to-detonat = Вы настраиваете поля резонатора так, чтобы они детонировали только после удара по ним.
# machine draft
you-set-the-resonators-fields-to-automat = Вы настраиваете поля резонатора так, чтобы они детонировали автоматически через 2 секунды.
# machine draft
resonance-matrix = резонансная матрица
    .gen = резонансной матрицы
    .dat = резонансной матрице
    .acc = резонансную матрицу
    .ins = резонансной матрицей
    .pre = резонансной матрице
    .gender = female
# machine draft
strong = { GENDER($a1) ->
        [female] мощная
        [neuter] мощное
        [plural] мощные
       *[male] мощный
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
        [female] мощной
        [neuter] мощного
        [plural] мощных
       *[male] мощного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] мощной
        [neuter] мощному
        [plural] мощным
       *[male] мощному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] мощную
        [neuter] мощное
        [plural] мощные
       *[male] мощный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] мощной
        [neuter] мощным
        [plural] мощными
       *[male] мощным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] мощной
        [neuter] мощном
        [plural] мощных
       *[male] мощном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
