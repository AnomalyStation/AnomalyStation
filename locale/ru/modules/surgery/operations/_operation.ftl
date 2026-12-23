# BandaStation: code/modules/surgery/operations/_operation.dm
already-performing-surgery = операция уже проводится!
# BandaStation: code/modules/surgery/operations/_operation.dm
operation-site-is-obstructed = операционная зона перекрыта!
# BandaStation: code/modules/surgery/operations/_operation.dm
not-lying-down = не лежит!
# BandaStation: code/modules/surgery/operations/_operation.dm
nothing-to-do-with = ничего не сделать с данным инструментом!
# machine draft
attempts-to-close-own-with = { CAPITALIZE(CASE($a1, "nom")) } пытается закрыть { CASE($a3, "acc") } с помощью { CASE($a4, "gen") }...
# machine draft
you-attempt-to-close-your-own-with = Вы пытаетесь закрыть свою { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }...
# machine draft
you-hear-sounds = Вы слышите { $a1 ->
        [singeing] шипящие
       *[stitching] шуршащие
    } звуки.
# BandaStation: code/modules/surgery/operations/_operation.dm
singeing = шипение
# BandaStation: code/modules/surgery/operations/_operation.dm
stitching = шуршание
# machine draft
closes-own-with = { CAPITALIZE(CASE($a1, "nom")) } закрывает свою { CASE($a3, "acc") } с помощью { CASE($a4, "gen") }.
# machine draft
you-close-your-own-with = Вы закрываете свою { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# BandaStation: code/modules/surgery/operations/_operation.dm
no-available-surgeries = Нет доступных операций.
# BandaStation: code/modules/surgery/operations/_operation.dm
available-surgeries = Доступные операции:<br><hr>{ $a1 }
# BandaStation: code/modules/surgery/operations/_operation.dm
bodypart-missing = Часть тела отсуствует
# BandaStation: code/modules/surgery/operations/_operation.dm
ready-for-surgery = Готов к операции
# BandaStation: code/modules/surgery/operations/_operation.dm
bodypart-is-obstructed-by-clothing = Часть тела закрыта одеждой
# BandaStation: code/modules/surgery/operations/_operation.dm
bodypart-lacks-bones-counts-as = В части тела отсутствуют кости (считается { $a1 })
# BandaStation: code/modules/surgery/operations/_operation.dm
bodypart-lacks-blood-vessels-counts-as = В части тела отсутствуют кровеносные сосуды (считается { $a1 })
# BandaStation: code/modules/surgery/operations/_operation.dm
bodypart-lacks-skin-counts-as = На части тела отсутствует кожа (считается { $a1 })
# BandaStation: code/modules/surgery/operations/_operation.dm
any-item = Любой предмет
# BandaStation: code/modules/surgery/operations/_operation.dm
must = требуется
# BandaStation: code/modules/surgery/operations/_operation.dm
the-patient-must-be-lying-down = пациент должен лежать
# BandaStation: code/modules/surgery/operations/_operation.dm
the-bone-must-be-sawed-or-drilled = кость должна быть распилена или просверлена
# BandaStation: code/modules/surgery/operations/_operation.dm
the-skin-must-be-cut-or-opened = кожа должна быть разрезана или вскрыта
# BandaStation: code/modules/surgery/operations/_operation.dm
the-blood-vessels-must-be-clamped-or = кровеносные сосуды должны быть зажаты или разжаты
# BandaStation: code/modules/surgery/operations/_operation.dm
a-surgeon-may-perform-this-on-themselves = хирург может сделать это самостоятельно
# BandaStation: code/modules/surgery/operations/_operation.dm
the-bone-must-be-intact = кость должна быть целой
# BandaStation: code/modules/surgery/operations/_operation.dm
the-skin-must-be-intact = кожа должна быть целой
# BandaStation: code/modules/surgery/operations/_operation.dm
the-blood-vessels-must-be-intact = кровеносные сосуды должны быть целы
# BandaStation: code/modules/surgery/operations/_operation.dm
must-not = не требуется
# BandaStation: code/modules/surgery/operations/_operation.dm
the-operation-site-must-not-be-obstructe = рабочая область не должна быть закрыта одеждой
# BandaStation: code/modules/surgery/operations/_operation.dm
a-brief-pain = короткая боль
# BandaStation: code/modules/surgery/operations/_operation.dm
your-body-tense-up = ваше тело напрягается
# BandaStation: code/modules/surgery/operations/_operation.dm
an-unnerving-sensation = неприятное ощущение
# machine draft
you-feel-as-you-are-operated-on = Пока вас оперируют, вы чувствуете: { $a1 }.
# BandaStation: code/modules/surgery/operations/_operation.dm
you-feel-a-dull-numb-sensation-as = Вы испытываете притупленное покалывание, пока ваше тело оперируют.
# BandaStation: code/modules/surgery/operations/_operation.dm
you-begin-to-operate-on = Вы начинаете оперировать { CASE($a1, "gen") }...
# BandaStation: code/modules/surgery/operations/_operation.dm
begins-to-operate-on = { CAPITALIZE($a1) } начинает оперировать { CASE($a2, "gen") }.
# BandaStation: code/modules/surgery/operations/_operation.dm
you-succeed = Вы преуспеваете.
# BandaStation: code/modules/surgery/operations/_operation.dm
succeeds = { CAPITALIZE($a1) } преуспел!
# BandaStation: code/modules/surgery/operations/_operation.dm
finishes = { CAPITALIZE($a1) } заканчивает операцию.
# BandaStation: code/modules/surgery/operations/_operation.dm
you-almost-had-it-though = {" "}А ведь у вас почти получилось...
# BandaStation: code/modules/surgery/operations/_operation.dm
this-is-hard-to-get-right-in = {" "}В таких условиях это трудно сделать правильно...
# BandaStation: code/modules/surgery/operations/_operation.dm
this-is-practically-impossible-in-these = {" "}В данных условиях это практически невозможно...
# BandaStation: code/modules/surgery/operations/_operation.dm
intentionally = {" "}Намеренно.
# BandaStation: code/modules/surgery/operations/_operation.dm
you-screw-up = Вы облажались!{ $a1 }
# BandaStation: code/modules/surgery/operations/operation_organ_repair.dm
screws-up = { CAPITALIZE($a1) } совершает ошибку!
# machine draft
operate-on-target = операция: { CASE($a1, "nom") } (цель: { CASE($a2, "nom") })
# machine draft
operate-on-patient = оперировать пациента
# BandaStation: code/modules/surgery/operations/_operation.dm
the-patient-must-not-be-organic = пациент не должен быть органиком
# BandaStation: code/modules/surgery/operations/_operation.dm
the-patient-must-not-be-robotic = пациент не должен быть роботом
# BandaStation: code/modules/surgery/operations/_operation.dm
the-limb-must-not-be-organic = конечность не должна быть органической
# BandaStation: code/modules/surgery/operations/_operation.dm
the-limb-must-not-be-cybernetic = конечность не должна быть кибернетической
# BandaStation: code/modules/surgery/operations/_operation.dm
the-organ-must-not-be-organic = орган не должен быть органическим
# BandaStation: code/modules/surgery/operations/_operation.dm
the-organ-must-not-be-cybernetic = орган не должен быть кибернетическим
