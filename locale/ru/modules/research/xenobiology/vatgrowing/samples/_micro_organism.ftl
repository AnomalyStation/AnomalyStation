# machine draft
pops-out-of = { CAPITALIZE(CASE($a1, "nom")) } выскакивает из { CASE($a2, "gen") }!
# machine draft
growth-progress = { CAPITALIZE(CASE($a1, "nom")) } - прогресс роста: { $a2 }%
# machine draft
requires = Требуется:
# machine draft
likes = Любит:
# machine draft
hates = Ненавидит:
# machine draft
text = { $a1 ->
        [glitched] { GENDER($a2) ->
            [female] глючная
            [neuter] глючное
            [plural] глючные
           *[male] глючный
        } { $a2 }
        [painted] { GENDER($a2) ->
            [female] раскрашенная
            [neuter] раскрашенное
            [plural] раскрашенные
           *[male] раскрашенный
        } { $a2 }
        [rare] { GENDER($a2) ->
            [female] редкая
            [neuter] редкое
            [plural] редкие
           *[male] редкий
        } { $a2 }
        [shiny] { GENDER($a2) ->
            [female] блестящая
            [neuter] блестящее
            [plural] блестящие
           *[male] блестящий
        } { $a2 }
        [mutant] { $a2 }-мутант
       *[other] { $a2 }, король мутантов
    }
    .gen = { $a1 ->
        [glitched] { GENDER($a2) ->
            [female] глючной
            [neuter] глючного
            [plural] глючных
           *[male] глючного
        } { CASE($a2, "gen") }
        [painted] { GENDER($a2) ->
            [female] раскрашенной
            [neuter] раскрашенного
            [plural] раскрашенных
           *[male] раскрашенного
        } { CASE($a2, "gen") }
        [rare] { GENDER($a2) ->
            [female] редкой
            [neuter] редкого
            [plural] редких
           *[male] редкого
        } { CASE($a2, "gen") }
        [shiny] { GENDER($a2) ->
            [female] блестящей
            [neuter] блестящего
            [plural] блестящих
           *[male] блестящего
        } { CASE($a2, "gen") }
        [mutant] { CASE($a2, "gen") }-мутант
       *[other] { CASE($a2, "gen") }, король мутантов
    }
    .dat = { $a1 ->
        [glitched] { GENDER($a2) ->
            [female] глючной
            [neuter] глючному
            [plural] глючным
           *[male] глючному
        } { CASE($a2, "dat") }
        [painted] { GENDER($a2) ->
            [female] раскрашенной
            [neuter] раскрашенному
            [plural] раскрашенным
           *[male] раскрашенному
        } { CASE($a2, "dat") }
        [rare] { GENDER($a2) ->
            [female] редкой
            [neuter] редкому
            [plural] редким
           *[male] редкому
        } { CASE($a2, "dat") }
        [shiny] { GENDER($a2) ->
            [female] блестящей
            [neuter] блестящему
            [plural] блестящим
           *[male] блестящему
        } { CASE($a2, "dat") }
        [mutant] { CASE($a2, "dat") }-мутант
       *[other] { CASE($a2, "dat") }, король мутантов
    }
    .acc = { $a1 ->
        [glitched] { GENDER($a2) ->
            [female] глючную
            [neuter] глючное
            [plural] глючные
           *[male] глючного
        } { CASE($a2, "acc") }
        [painted] { GENDER($a2) ->
            [female] раскрашенную
            [neuter] раскрашенное
            [plural] раскрашенные
           *[male] раскрашенного
        } { CASE($a2, "acc") }
        [rare] { GENDER($a2) ->
            [female] редкую
            [neuter] редкое
            [plural] редкие
           *[male] редкого
        } { CASE($a2, "acc") }
        [shiny] { GENDER($a2) ->
            [female] блестящую
            [neuter] блестящее
            [plural] блестящие
           *[male] блестящего
        } { CASE($a2, "acc") }
        [mutant] { CASE($a2, "acc") }-мутант
       *[other] { CASE($a2, "acc") }, король мутантов
    }
    .ins = { $a1 ->
        [glitched] { GENDER($a2) ->
            [female] глючной
            [neuter] глючным
            [plural] глючными
           *[male] глючным
        } { CASE($a2, "ins") }
        [painted] { GENDER($a2) ->
            [female] раскрашенной
            [neuter] раскрашенным
            [plural] раскрашенными
           *[male] раскрашенным
        } { CASE($a2, "ins") }
        [rare] { GENDER($a2) ->
            [female] редкой
            [neuter] редким
            [plural] редкими
           *[male] редким
        } { CASE($a2, "ins") }
        [shiny] { GENDER($a2) ->
            [female] блестящей
            [neuter] блестящим
            [plural] блестящими
           *[male] блестящим
        } { CASE($a2, "ins") }
        [mutant] { CASE($a2, "ins") }-мутант
       *[other] { CASE($a2, "ins") }, король мутантов
    }
    .pre = { $a1 ->
        [glitched] { GENDER($a2) ->
            [female] глючной
            [neuter] глючном
            [plural] глючных
           *[male] глючном
        } { CASE($a2, "pre") }
        [painted] { GENDER($a2) ->
            [female] раскрашенной
            [neuter] раскрашенном
            [plural] раскрашенных
           *[male] раскрашенном
        } { CASE($a2, "pre") }
        [rare] { GENDER($a2) ->
            [female] редкой
            [neuter] редком
            [plural] редких
           *[male] редком
        } { CASE($a2, "pre") }
        [shiny] { GENDER($a2) ->
            [female] блестящей
            [neuter] блестящем
            [plural] блестящих
           *[male] блестящем
        } { CASE($a2, "pre") }
        [mutant] { CASE($a2, "pre") }-мутант
       *[other] { CASE($a2, "pre") }, король мутантов
    }
    .gender = { GENDER($a2) }
