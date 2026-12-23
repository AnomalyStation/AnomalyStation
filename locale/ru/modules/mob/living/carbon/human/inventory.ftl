# machine draft
wont-budge-its-impossible-to-put-it = { CAPITALIZE(CASE($a1, "nom")) } не сдвинуть, его невозможно надеть!
# BandaStation: code/modules/mob/living/carbon/human/inventory.dm
you-are-trying-to-equip-this-item = Вы пытаетесь экипировать предмет в слот, который не поддерживется кодом игры. Сообщите кодерам!
# machine draft
you-have-no-to-take-something-out = У вас нет { $a1 ->
        [belt] пояса
        [backpack] рюкзака
       *[other] нужной вещи
    }, чтобы что-то оттуда достать!
# machine draft
you-cant-fit-into-your = Вы не можете поместить { CASE($a1, "acc") } в свой { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/carbon/human/inventory.dm
is-locked = Замок на { CASE($a1, "pre") } закрыт!
# BandaStation: code/modules/mob/living/carbon/human/inventory.dm
theres-nothing-in-your-to-take-out = Нечего вытаскивать из { CASE($a1, "gen") }!
# BandaStation: code/modules/mob/living/carbon/human/inventory.dm
cant-use = { CAPITALIZE(CASE($a1, "nom")) } не может использовать { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/carbon/human/inventory.dm
isnt-airtight-you-need-a-mask = { CAPITALIZE(CASE($a1, "nom")) } не герметична! Вам нужна маска!
# BandaStation: code/modules/mob/living/carbon/human/inventory.dm
you-need-a-mask = Вам нужна маска!
