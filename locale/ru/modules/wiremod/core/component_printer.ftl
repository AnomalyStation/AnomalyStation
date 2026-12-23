# machine draft
worth-sheets-of-material-was-consumed-by = { CAPITALIZE(CASE($a1, "nom")) } материалов на { $a2 } { $a2 ->
        [one] лист
       *[few] листа
        [many] листов
    } было поглощено { CASE($a3, "ins") }
# machine draft
was-rejected-by = { CAPITALIZE(CASE($a1, "nom")) } отвергнут{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { CASE($a2, "ins") }
# machine draft
not-enough-materials = Недостаточно материалов.
# machine draft
printed = напечатано { $a1 }
# machine draft
successfully-linked-to-the-integrated-ci = успешно привязано к интегральной схеме
# machine draft
integrated-circuit-cannot-be-saved = интегральная схема не может быть сохранена!
# machine draft
a-module-that-has-been-loaded-in = Модуль, загруженный { CASE($a1, "ins") }.
# machine draft
an-integrated-circuit-that-has-been-load = Интегральная схема, загруженная { CASE($a1, "ins") }.
# machine draft
it-needs-a-name = нужно имя!
# machine draft
name-already-exists = имя уже существует!
# machine draft
module-has-been-saved = модуль сохранён.
