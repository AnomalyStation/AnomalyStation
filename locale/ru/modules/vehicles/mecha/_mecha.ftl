# machine draft
equipment = { $a1 ->
        [safe] вооружение на предохранителе
       *[ready] вооружение готово
    }
# machine draft
equipment-control-unit-has-been-rebooted = Блок управления оборудованием успешно перезагружен.
# machine draft
its-equipped-with = Оборудовано:
# machine draft
text = { CAPITALIZE($a1) }.
# machine draft
servo-reduces-movement-power-usage-by = Серво снижает расход энергии на движение на { $a1 }%
# machine draft
its-missing-a-servo = Не хватает сервопривода.
# machine draft
capacitor-increases-armor-against-energy = Конденсатор повышает защиту от энергетических атак на { $a1 }.
# machine draft
its-missing-a-capacitor = Не хватает конденсатора.
# machine draft
its-missing-a-scanning-module = Не хватает модуля сканирования.
# machine draft
appears-to-be-piloting-itself = { CAPITALIZE(CASE($a1, "nom")) }, похоже, пилотирует себя сам{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    }...
# machine draft
you-can-see-inside = Вы видите { CASE($a1, "acc") } внутри.
# BandaStation: code/modules/clothing/clothing.dm
it-has-a-tag-listing-its-protection = Имеется <a href='byond://?src={ $a1 };list_armor=1'>бирка</a>, указывающая классы защиты.
# machine draft
the-panel-is-open-you-could-use = Панель открыта. Вы можете использовать <b>лом</b>, чтобы извлечь детали, или закрыть панель обратно <b>отвёрткой</b>.
# machine draft
you-could-unlock-the-maintenance-cover-w = Вы можете разблокировать крышку техобслуживания <b>отвёрткой</b>.
# BandaStation: code/modules/clothing/clothing.dm
armor-i-x = <b><u>БРОНЯ (I-X)</u></b>
# BandaStation: code/modules/clothing/clothing.dm
durability-i-x = <b><u>ПРОЧНОСТЬ (I-X)</u></b>
# machine draft
it-can-withstand-temperatures-up-to-k = Выдерживает температуру до { $a1 } K.
# machine draft
protection-classes = КЛАССЫ ЗАЩИТЫ
# machine draft
its-fully-intact = Полностью цело.
# machine draft
its-slightly-damaged = Слегка повреждено.
# machine draft
its-badly-damaged = Сильно повреждено.
# machine draft
its-heavily-damaged = Сильно повреждено.
# BandaStation: code/game/machinery/_machinery.dm
its-falling-apart = Разваливается на части!
# machine draft
wrong-seat-for-equipment = не то место для оборудования!
# BandaStation: code/_onclick/item_attack.dm
you-dont-want-to-harm-other-living = Вы не хотите причинять вред другим живым существам!
# machine draft
youre-in-the-wrong-seat-to-interact = Вы не на том сиденье, чтобы взаимодействовать руками.
# machine draft
youre-in-the-wrong-seat-to-control = Вы не на том месте, чтобы управлять движением.
# machine draft
cabin-cant-be-sealed = кабину не герметизировать!
# BandaStation: code/modules/station_goals/meteor_shield.dm
on-cooldown = на перезарядке!
# machine draft
cabin = кабина { $a1 ->
        [sealed] загерметизирована
       *[unsealed] разгерметизирована
    }
# machine draft
s-lights-burn-out = Свет { CASE($a1, "gen") } перегорает!
# machine draft
text-2 = { $a1 ->
        [siren] Сирена
       *[overclock] Разгон
    }: { $a2 ->
        [on] вкл.
       *[off] выкл.
    }
# machine draft
starts-heating-up-making-humming-sounds = { CAPITALIZE(CASE($a1, "nom")) } начинает нагреваться, издавая гудение.
# machine draft
cools-down-and-the-humming-stops = { CAPITALIZE(CASE($a1, "nom")) } остывает, и гудение прекращается.
# machine draft
mech-has-no-lights = у меха нет фар!
# machine draft
no-power-for-lights = нет питания для света!
# machine draft
lights = свет { $a1 ->
        [on] включён
       *[off] выключен
    }
# machine draft
it-looks-like-you-can-hit-the = Похоже, можно попасть прямо по пилоту, если целиться в центр или выше.
# machine draft
it-fully-encloses-its-occupants-protecti = Полностью закрывает тех, кто внутри, защищая их от атмосферы или её отсутствия.
# machine draft
exosuit = экзокостюм
    .gen = экзокостюма
    .dat = экзокостюму
    .acc = экзокостюм
    .ins = экзокостюмом
    .pre = экзокостюме
    .gender = male
# machine draft
exosuit-2 = Экзокостюм
