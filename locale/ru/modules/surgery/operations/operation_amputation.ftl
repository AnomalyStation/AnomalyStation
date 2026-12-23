# machine draft
you-begin-to-sever-s = Вы начинаете отсекать { CASE($a2, "acc") } { CASE($a1, "gen") }...
# machine draft
begins-to-sever-s = { CAPITALIZE(CASE($a1, "nom")) } начинает отсекать { CASE($a3, "acc") } { CASE($a2, "gen") }.
# machine draft
begins-to-sever-s-with = { CAPITALIZE(CASE($a1, "nom")) } начинает отрезать { CASE($a3, "acc") } { CASE($a2, "gen") } с помощью { CASE($a4, "gen") }.
# machine draft
you-feel-a-gruesome-pain-in-your = Вы чувствуете жуткую боль в суставе { CASE($a1, "gen") }!
# machine draft
you-successfully-amputate-s = Вы успешно ампутируете { CASE($a2, "acc") } { CASE($a1, "gen") }!
# machine draft
successfully-amputates-s = { CAPITALIZE(CASE($a1, "nom")) } успешно ампутирует { CASE($a3, "acc") } { CASE($a2, "gen") }!
# machine draft
finishes-severing-s = { CAPITALIZE(CASE($a1, "nom")) } заканчивает отсекать { CASE($a3, "acc") } { CASE($a2, "gen") }.
# machine draft
you-can-no-longer-feel-your = Вы больше не чувствуете свою { CASE($a1, "acc") }!
# BandaStation: code/modules/surgery/operations/operation_amputation.dm
if-operating-on-the-head-the-bone = при операции на голове кость должна быть распилена
# BandaStation: code/modules/surgery/operations/operation_amputation.dm
otherwise-the-state-of-the-bone-doesnt = в другом случае состояние кости не имеет значения
# BandaStation: code/modules/surgery/operations/operation_amputation.dm
the-limb-must-be-wooden = конечность должна быть деревянной
