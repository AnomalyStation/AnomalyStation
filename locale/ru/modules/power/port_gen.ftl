# machine draft
you-the-access-panel = Вы { $a1 ->
        [open] открываете
       *[close] закрываете
    } панель доступа.
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
close = перекрыть
# machine draft
you-secure-the-generator-to-the-floor = Вы прикрепляете генератор к полу.
# machine draft
you-unsecure-the-generator-from-the-floo = Вы открепляете генератор от пола.
# machine draft
the-generator-has-units-of-fuel-left = В генераторе осталось { $a1 } ед. топлива { $a2 }, вырабатывается { $a3 }.
# machine draft
it-is-anchored-to-the-ground = Оно прикреплено к земле.
# machine draft
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
you-add-sheets-to = Вы добавляете { $a1 } { $a1 ->
        [one] лист
       *[few] листа
        [many] листов
    } в { CASE($a2, "acc") }.
# machine draft
maximum-power-output-unlocked = максимальная выходная мощность разблокирована
