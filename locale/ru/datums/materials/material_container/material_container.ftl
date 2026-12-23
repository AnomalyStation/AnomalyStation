# machine draft
it-has-sheets-of-stored = Хранит { $a1 } { $a1 ->
        [one] лист
       *[few] листа
        [many] листов
    } { CASE($a2, "gen") }.
# machine draft
has-its-storage-locked = Хранилище { CASE($a1, "gen") } заблокировано
# machine draft
does-not-have-enough-space-for = У { CASE($a1, "gen") } недостаточно места для { CASE($a2, "gen") }!
# machine draft
how-much-do-you-want-to-insert = Сколько вы хотите вставить?
# machine draft
inserting-s = Вставка { CASE($a1, "gen") }
# machine draft
were-added-to = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }{ $a3 } добавлено в { CASE($a4, "acc") }.
# machine draft
the-was-added-to = { CAPITALIZE(CASE($a1, "nom")) } добавлен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } в { CASE($a2, "acc") }.
# machine draft
worth-sheet-were-added-to = { $a1 } { $a2 }{ $a3 } стоимостью { $a4 } { $a4 ->
        [one] лист
       *[few] листа
        [many] листов
    }{ $a5 } добавлены в { CASE($a6, "acc") }.
# machine draft
worth-sheet-added-to = { $a1 }, стоимостью { $a2 } { $a2 ->
        [one] лист
       *[few] листа
        [many] листов
    }, { $a4 } к { CASE($a5, "dat") }.
# machine draft
has-no-space-to-accept = У { CASE($a1, "gen") } нет места, чтобы принять { CASE($a2, "acc") }!
# machine draft
the-has-no-materials-that-can-be = В { CASE($a1, "pre") } нет материалов, которые может принять { CAPITALIZE(CASE($a2, "nom")) }!
# machine draft
no-materials-that-can-be-accepted-by = { $a1 }{ $a2 } нет материалов, которые может принять { $a3 }!
# machine draft
the-was-rejected-by = { CAPITALIZE(CASE($a1, "nom")) } отвергнут{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { CASE($a2, "ins") }!
# machine draft
rejected-by = { CAPITALIZE(CASE($a1, "nom")) }{ $a2 } отвергнут{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { CASE($a3, "ins") }!
