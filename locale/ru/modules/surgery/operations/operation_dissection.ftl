# BandaStation: code/modules/surgery/operations/operation_autopsy.dm
the-patient-must-be-deceased = пациент должен быть мёртвым
# BandaStation: code/modules/surgery/operations/operation_dissection.dm
the-patient-must-not-have-been-dissected = пациент ранее не должен подвергаться вскрытию
# BandaStation: code/modules/surgery/operations/operation_dissection.dm
you-begin-to-dissect = Вы начинаете вскрывать { CASE($a1, "gen") }...
# BandaStation: code/modules/surgery/operations/operation_dissection.dm
begins-to-dissect = { CAPITALIZE($a1) } начинает вскрывать { CASE($a2, "gen") }.
# BandaStation: code/modules/surgery/operations/operation_dissection.dm
you-dissect-but-dont-find-anything-parti = Вы производите вскрытие { CASE($a1, "gen") }, но не находите ничего интересного.
# BandaStation: code/modules/surgery/operations/operation_dissection.dm
dissects = { CAPITALIZE($a1) } производит вскрытие { CASE($a2, "gen") }.
# machine draft
you-dissect-discovering-point-of-data = Вы вскрываете { CASE($a1, "acc") }, получая { $a2 } { $a2 ->
        [one] единицу
        [few] единицы
       *[many] единиц
    } данных!
# BandaStation: code/modules/surgery/operations/operation_dissection.dm
it-is-worth-research-points = Это стоит { $a1 } исследовательских очков.
# machine draft
revolutionary-discovery-in-the-field-of = революционное открытие в области { CASE($a1, "gen") }
# machine draft
essay-about = эссе о { CASE($a1, "pre") }
# machine draft
notes-of = заметки { CASE($a1, "gen") }
# machine draft
fragmentary-data-of = фрагментарные данные о { CASE($a1, "pre") }
