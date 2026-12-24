# machine draft
has-been-drained-completely-and-melts-aw = { CAPITALIZE(CASE($a1, "nom")) } полностью истощается и тает.
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# BandaStation: code/modules/mafia/abilities/abilities.dm
this-can-only-be-used-on-yourself = Это можно использовать только на себе.
# machine draft
presses-against-you = { CAPITALIZE(CASE($a1, "nom")) } прижимает { CASE($a2, "acc") } к вам!
# machine draft
you-press-against-injecting = Вы прижимаете { CASE($a1, "acc") } к { CASE($a2, "dat") }, вводя { CASE($a3, "dat") } содержимое.
# machine draft
you-press-against-yourself-and-it-flatte = Вы прижимаете { CASE($a1, "acc") } к себе, и { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } расплющивается о вас!
# machine draft
theres-no-place-to-stick = Некуда приклеить { CASE($a1, "acc") }!
# machine draft
extract = { WORD($a1) } { WORD($a2) } экстракт
    .gen = { CASE($a1, "gen") } { CASE($a2, "gen") } экстракта
    .dat = { CASE($a1, "dat") } { CASE($a2, "dat") } экстракту
    .acc = { CASE($a1, "acc") } { CASE($a2, "acc") } экстракт
    .ins = { CASE($a1, "ins") } { CASE($a2, "ins") } экстрактом
    .pre = { CASE($a1, "pre") } { CASE($a2, "pre") } экстракте
    .gender = male
