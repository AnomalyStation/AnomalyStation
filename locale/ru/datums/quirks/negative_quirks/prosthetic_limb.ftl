# machine draft
patient-uses-a-low-budget-prosthetic-on = Пациент использует дешёвый протез на { CASE($a1, "pre") }.
# machine draft
your-has-been-replaced-with-a-surplus = { CAPITALIZE(CASE($a1, "nom")) } заменён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } излишковым протезом. У него почти нет мышечной силы, и одно его наличие ухудшает ваше здоровье. Кроме того, для ремонта нужны сварочный инструмент и кабели вместо швов и регенеративной сетки.
