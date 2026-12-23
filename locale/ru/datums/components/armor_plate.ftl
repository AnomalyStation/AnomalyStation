# machine draft
its-armor-is-enhanced-with = Его броня усилена { CASE($a1, "ins") } { CASE($a2, "ins") }.
# machine draft
its-wearing-a-fearsome-carapace-entirely = На нём устрашающий панцирь, целиком состоящий из { CASE($a1, "gen") } - его пилот, должно быть, опытный охотник на монстров.
# machine draft
it-has-been-strengthened-with = Усилено: { $a1 }/{ $a2 } { CASE($a3, "gen") }.
# machine draft
it-can-be-strengthened-with-up-to = Можно усилить, использовав до { $a1 } { CASE($a2, "gen") }.
# machine draft
you-cant-improve-any-further = Вы не можете улучшить { CASE($a1, "acc") } ещё больше!
# machine draft
doesnt-have-any-availible-armor-slots = У { CASE($a1, "gen") } нет доступных слотов брони!
# machine draft
cannot-be-used-for-armoring-while-theres = { CAPITALIZE(CASE($a1, "nom")) } нельзя использовать для бронирования, пока внутри что-то есть!
# machine draft
you-strengthen-improving-its-resistance = Вы укрепляете { CASE($a1, "acc") }, улучшая { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } сопротивление атакам.
# machine draft
it-has-attachment-points-for-strapping-m = Есть крепления, на которые можно закрепить шкуру монстра для дополнительной защиты.
# machine draft
text = { $a1 ->
        [empowered] { GENDER($a2) ->
                [female] усиленная
                [neuter] усиленное
                [plural] усиленные
               *[male] усиленный
            }
       *[reinforced] { GENDER($a2) ->
                [female] укреплённая
                [neuter] укреплённое
                [plural] укреплённые
               *[male] укреплённый
            }
    } { CASE($a2, "nom") }
    .gen = { $a1 ->
        [empowered] { GENDER($a2) ->
                [female] усиленной
                [neuter] усиленного
                [plural] усиленных
               *[male] усиленного
            }
       *[reinforced] { GENDER($a2) ->
                [female] укреплённой
                [neuter] укреплённого
                [plural] укреплённых
               *[male] укреплённого
            }
    } { CASE($a2, "gen") }
    .dat = { $a1 ->
        [empowered] { GENDER($a2) ->
                [female] усиленной
                [neuter] усиленному
                [plural] усиленным
               *[male] усиленному
            }
       *[reinforced] { GENDER($a2) ->
                [female] укреплённой
                [neuter] укреплённому
                [plural] укреплённым
               *[male] укреплённому
            }
    } { CASE($a2, "dat") }
    .acc = { $a1 ->
        [empowered] { GENDER($a2) ->
                [female] усиленную
                [neuter] усиленное
                [plural] усиленные
               *[male] усиленный
            }
       *[reinforced] { GENDER($a2) ->
                [female] укреплённую
                [neuter] укреплённое
                [plural] укреплённые
               *[male] укреплённый
            }
    } { CASE($a2, "acc") }
    .ins = { $a1 ->
        [empowered] { GENDER($a2) ->
                [female] усиленной
                [neuter] усиленным
                [plural] усиленными
               *[male] усиленным
            }
       *[reinforced] { GENDER($a2) ->
                [female] укреплённой
                [neuter] укреплённым
                [plural] укреплёнными
               *[male] укреплённым
            }
    } { CASE($a2, "ins") }
    .pre = { $a1 ->
        [empowered] { GENDER($a2) ->
                [female] усиленной
                [neuter] усиленном
                [plural] усиленных
               *[male] усиленном
            }
       *[reinforced] { GENDER($a2) ->
                [female] укреплённой
                [neuter] укреплённом
                [plural] укреплённых
               *[male] укреплённом
            }
    } { CASE($a2, "pre") }
    .gender = { GENDER($a2) }
