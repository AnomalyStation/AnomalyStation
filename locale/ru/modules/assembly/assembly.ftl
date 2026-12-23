# machine draft
is-unsecured = { CAPITALIZE(CASE($a1, "nom")) } не закреплён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
cant-attach-another = нельзя прикрепить ещё { CASE($a1, "acc") }!
# machine draft
is-not-attachable = { CAPITALIZE(CASE($a1, "nom")) } нельзя прикрепить!
# machine draft
parts-combined = части соединены
# machine draft
is-ready = { CAPITALIZE(CASE($a1, "nom")) } готов{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
can-now-be-attached = { CAPITALIZE(CASE($a1, "nom")) } теперь можно прикрепить!
# machine draft
text = { $a1 } { $a2 }
# machine draft
is-secured-and-ready-to-be-used = закреплён и готов к использованию!
# machine draft
can-be-attached-to-other-things = можно прикрепить к другим вещам.
# machine draft
assembly = Сборка
    .gen = Сборки
    .dat = Сборке
    .acc = Сборку
    .ins = Сборкой
    .pre = Сборке
    .gender = female
# machine draft
a-small-electronic-device-that-should-ne = Маленькое электронное устройство, которого не должно существовать.
