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
were-added-to = В { CASE($a4, "acc") } добавлено: { $a2 } ({ $a1 } шт.).
# machine draft
the-was-added-to = { CAPITALIZE(CASE($a1, "nom")) } добавлен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } в { CASE($a2, "acc") }.
# machine draft
worth-sheet-were-added-to = В { CASE($a6, "acc") } добавлено: { $a2 } ({ $a1 } шт.) — это { $a4 } { $a4 ->
        [one] лист
        [few] листа
       *[many] листов
    } материала.
# machine draft
worth-sheet-added-to = В { CASE($a5, "acc") } добавлено: { $a1 } — это { $a2 } { $a2 ->
        [one] лист
        [few] листа
       *[many] листов
    } материала.
# machine draft
has-no-space-to-accept = У { CASE($a1, "gen") } нет места, чтобы принять { CASE($a2, "acc") }!
# machine draft
the-has-no-materials-that-can-be = В { CASE($a1, "pre") } нет материалов, которые может принять { CAPITALIZE(CASE($a2, "nom")) }!
# machine draft
no-materials-that-can-be-accepted-by = { $a1 }: нет материалов, которые может принять { CASE($a3, "nom") }!
# machine draft
the-was-rejected-by = { CAPITALIZE(CASE($a1, "nom")) } отвергнут{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { CASE($a2, "ins") }!
# machine draft
rejected-by = { CAPITALIZE(CASE($a3, "nom")) } не принимает: { $a1 }!
# machine draft
insert = Вставить
# machine draft
insert-stack = Вставить стопку
# machine draft
text-2 = { $a1 }
# machine draft
text = { $a1 }
