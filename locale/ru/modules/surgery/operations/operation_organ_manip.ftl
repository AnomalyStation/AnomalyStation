# BandaStation: code/modules/surgery/operations/operation_organ_manip.dm
organ = { $a1 } / орган
# machine draft
remove = снять { CASE($a1, "acc") }
# machine draft
remove-from-the = Извлеките { CASE($a1, "acc") } из { $a2 ->
        [patient] пациента
       *[limb] конечности
    }.
# BandaStation: code/modules/surgery/operations/_operation.dm
patient = пациента
# machine draft
limb = конечность
# BandaStation: code/modules/surgery/operations/operation_organ_manip.dm
insert = Вставить { $a1 }.
# machine draft
insert-into-the = вставьте { CASE($a1, "acc") } в { $a2 ->
        [patient] пациента
       *[limb] конечность
    }.
# machine draft
you-begin-to-remove-from = Вы начинаете вынимать { CASE($a1, "acc") } из { CASE($a2, "gen") }...
# machine draft
begins-to-remove-from = { CAPITALIZE(CASE($a1, "nom")) } начинает вынимать { CASE($a2, "acc") } из { CASE($a3, "gen") }.
# machine draft
begins-to-remove-something-from = { CAPITALIZE(CASE($a1, "nom")) } начинает что-то извлекать из { CASE($a2, "gen") }.
# machine draft
you-feel-a-tugging-sensation-in-your = Вы чувствуете подёргивание в { CASE($a1, "pre") }!
# machine draft
you-begin-to-insert-into = Вы начинаете вставлять { CASE($a1, "acc") } в { CASE($a2, "acc") }...
# machine draft
begins-to-insert-into = { CAPITALIZE(CASE($a1, "nom")) } начинает вставлять { CASE($a2, "acc") } в { CASE($a3, "acc") }.
# machine draft
begins-to-insert-something-into = { CAPITALIZE(CASE($a1, "nom")) } начинает что-то вставлять в { CASE($a2, "acc") }.
# machine draft
you-can-feel-something-being-placed-in = Вы чувствуете, как что-то помещают в вашу { CASE($a1, "acc") }!
# machine draft
you-successfully-extract-from = Вы успешно извлекаете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
successfully-extracts-from = { CAPITALIZE(CASE($a1, "nom")) } успешно извлекает { CASE($a2, "acc") } из { CASE($a3, "gen") }!
# machine draft
successfully-extracts-something-from = { CAPITALIZE(CASE($a1, "nom")) } успешно извлекает что-то из { CASE($a2, "gen") }!
# machine draft
your-throbs-with-pain-you-cant-feel = Ваша { CASE($a1, "nom") } пульсирует болью, вы больше не чувствуете { CASE($a2, "acc") }!
# machine draft
you-successfully-insert-into = Вы успешно вставляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
successfully-inserts-into = { CAPITALIZE(CASE($a1, "nom")) } успешно вставляет { CASE($a2, "acc") } в { CASE($a3, "acc") }.
# machine draft
successfully-inserts-something-into = { CAPITALIZE(CASE($a1, "nom")) } успешно вставляет что-то в { CASE($a2, "acc") }.
# machine draft
your-throbs-with-pain-as-your-new = Ваша { CASE($a1, "nom") } пульсирует болью, пока оживает новый орган: { CASE($a2, "nom") }!
# BandaStation: code/modules/surgery/operations/operation_organ_manip.dm
if-operating-on-the-bone-must-be = если оперируется { $a1 }, кость ДОЛЖНА быть распилена
# BandaStation: code/modules/surgery/operations/operation_amputation.dm
otherwise-the-state-of-the-bone-doesnt = в другом случае состояние кости не имеет значения
