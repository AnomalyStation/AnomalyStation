# machine draft
you-need-a-crowbar-to-pry-this = Чтобы вскрыть это, нужен лом!
# machine draft
pries-open = { CAPITALIZE(CASE($a1, "nom")) } вскрывает { CASE($a2, "acc") }.
# machine draft
you-pry-open = Вы вскрываете { CASE($a1, "acc") }.
# machine draft
you-hear-splitting-wood = Вы слышите треск раскалываемого дерева.
# machine draft
unusual = { GENDER($a1) ->
         [female] необычная
         [neuter] необычное
         [plural] необычные
        *[other] необычный
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
         [female] необычной
         [neuter] необычного
         [plural] необычных
        *[other] необычного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
         [female] необычной
         [neuter] необычному
         [plural] необычным
        *[other] необычному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
         [female] необычную
         [neuter] необычное
         [plural] необычные
        *[other] необычный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
         [female] необычной
         [neuter] необычным
         [plural] необычными
        *[other] необычным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
         [female] необычной
         [neuter] необычном
         [plural] необычных
        *[other] необычном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
