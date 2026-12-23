# BandaStation: code/modules/mob/living/living_defense.dm
s = атаку { CAPITALIZE(CASE($a1, "acc")) }
# BandaStation: code/game/objects/items/cards_ids.dm
s-id-card = ID-карта «{ $a1 }»
# machine draft
theft = { $a1 }: { $a2 }кража
# machine draft
grand = крупная{" "}
# machine draft
steal = Украдите: { $a1 }{ $a2 }
# machine draft
burglary = { $a1 }: кража со взломом
# machine draft
steal-found-in = Украдите { CASE($a1, "acc") } (зона: { $a2 }).
# machine draft
you-feel-something-missing-where-your-on = Вы чувствуете, что чего-то не хватает: пропал предмет «{ $a1 }».
# machine draft
steal-from-you-can-accomplish-this-via = Украдите { CASE($a1, "acc") } (владелец: { $a2 }). Это можно сделать грубой силой или просканировав владельца аплинком, пока он недееспособен.
# machine draft
s-pda = КПК ({ $a1 })
# machine draft
s-heirloom = Семейная реликвия ({ $a1 })
# machine draft
youve-been-stolen-you-are-shipped-off = Вас украли! Вас отправляют на чёрный рынок и разбирают на запчасти...
# machine draft
abduction = { $a1 }: похищение
# machine draft
abduct-the-stations-robot-assistant = Похитьте робота-ассистента станции: { $a1 }.
