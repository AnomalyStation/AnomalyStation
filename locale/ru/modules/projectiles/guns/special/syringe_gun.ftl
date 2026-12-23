# machine draft
can-hold-syringe-has-syringe-remaining = Вмещает { $a1 } { $a1 ->
        [one] шприц
       *[few] шприца
        [many] шприцев
    }. Осталось { $a2 } { $a2 ->
        [one] шприц
       *[few] шприца
        [many] шприцев
    }.
# BandaStation: code/modules/projectiles/guns/special/syringe_gun.dm
its-pressure-regulator-is-set-to-low = Регулятор давление выставлен в минимальный режим, что гарантирует, что шприцы будут медленно впрыскивать реагенты в цель.
# BandaStation: code/modules/projectiles/guns/special/syringe_gun.dm
its-pressure-regulator-is-cranked-to-the = Регулятор давление выкручен на максимум, что гарантирует моментальный ввод реагентов, уничтожая при этом шприц.
# machine draft
right-click-in-hand-to-switch-it = Щёлкните правой кнопкой, держа { CASE($a1, "acc") } в руке, чтобы переключить на { $a2 ->
        [full] полную
       *[low] низкую
    } мощность.
# BandaStation: code/datums/components/earprotection.dm
full = полную
# BandaStation: code/modules/clothing/clothing.dm
low = низких
# BandaStation: code/modules/food_and_drinks/machinery/microwave.dm
its-empty = пусто!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
unloaded = { $a1 } извлечён
# machine draft
enabled-low-power-mode = режим низкого энергопотребления включён
# machine draft
you-carefully-lower-the-pressure-regulat = Вы аккуратно понижаете настройку регулятора давления, чтобы выпущенные шприцы вонзались в цель.
# machine draft
enabled-high-power-mode = включён режим высокой мощности
# machine draft
you-crank-the-pressure-regulator-to-the = Вы выкручиваете регулятор давления на максимум, чтобы выпущенные шприцы мгновенно вводили содержимое.
# BandaStation: code/modules/projectiles/guns/special/syringe_gun.dm
is-too-big = { CAPITALIZE($a1) } не влезает!
# BandaStation: code/modules/food_and_drinks/machinery/microwave.dm
its-full = заполнено!
# BandaStation: code/modules/projectiles/guns/special/syringe_gun.dm
loaded = вставка { CASE($a1, "gen") }
# machine draft
shoots-the-blowgun = { CAPITALIZE(CASE($a1, "nom")) } стреляет из духовой трубки!
# BandaStation: code/modules/projectiles/guns/special/syringe_gun.dm
is-used-up = внутри { CASE($a1, "gen") } пусто!
# BandaStation: code/modules/projectiles/guns/special/syringe_gun.dm
its-already-full = нет места!
