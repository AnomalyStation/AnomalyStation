# machine draft
high-power-uranium-mode = режим высокой мощности урана
# machine draft
medium-power-plasma-mode = плазменный режим средней мощности
# machine draft
its-set-to = Установлено на { CASE($a1, "acc") }.
# machine draft
you-can-switch-the-mode-by-using = Вы можете сменить режим, использовав отвёртку на { CASE($a1, "pre") }.
# machine draft
you-set-the-board-for = Вы настраиваете плату на { CASE($a1, "acc") }
# machine draft
you-change-the-circuitboard-to-layer = Вы переключаете плату на слой { $a1 }.
# machine draft
it-is-set-to-layer = Установлен слой { $a1 }.
# machine draft
vendor = Автомат { CASE($a1, "gen") }
# machine draft
hydroponics-tray = Гидропонная грядка { $a1 }
# machine draft
defaulting-indicator-location = возврат положения индикатора по умолчанию
# machine draft
hydroponics-tray-alt = Гидропонная грядка (Alt) { $a1 }
# machine draft
moved-indicators-location = расположение индикаторов изменено
# machine draft
you-able-the-security-on = Вы { $a1 ->
        [en] включаете
       *[dis] отключаете
    } защиту на { CASE($a2, "pre") }
# machine draft
there-is-a-connection-port-on-this = На этой плате есть порт подключения, который можно <b>пульсировать</b>
# machine draft
there-is-a-red-light-flashing-next = Рядом со словом «secure» мигает красный огонёк
# machine draft
you-set-the-board-to = Вы настраиваете плату на { CASE($a1, "acc") }.
# machine draft
is-set-to-you-can-use-a = { CAPITALIZE(CASE($a1, "nom")) } настроен на { CASE($a2, "acc") }. Вы можете перенастроить его отвёрткой.
# machine draft
you-change-the-circuit-board-setting-to = Вы меняете настройку платы на «{ $a1 }».
# machine draft
new-cost-for-using-this-medical-kiosk = Новая стоимость использования этого медицинского киоска
# machine draft
pricing = Расценки
# machine draft
you-must-hold-the-circuitboard-to-change = Нужно держать плату в руках, чтобы изменить её стоимость!
# machine draft
the-cost-is-now-set-to = Цена теперь установлена: { $a1 }.
# machine draft
the-cost-to-use-this-kiosk-is = Стоимость использования этого киоска: { $a1 }.
# machine draft
the-safety-chip-looks-fried = Предохранительный чип выглядит сгоревшим.
# machine draft
sparks-fly-out-of = Из { CASE($a1, "gen") } летят искры!
# machine draft
safeties-disabled = предохранители отключены
# machine draft
identical-machine-present = такая же машина уже есть!
# machine draft
no-wall-to-install-on = нет стены для установки!
# machine draft
you-change-s-linked-venue = Вы меняете привязанное заведение { CASE($a1, "gen") }.
# machine draft
is-linked-to-venue = { CAPITALIZE(CASE($a1, "nom")) } связан{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } с заведением { CASE($a2, "gen") }.
# machine draft
name-protocols-successfully-updated = Протоколы имён успешно обновлены.
# machine draft
defaulting-name-protocols = Имена возвращаются к стандартным.
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
enabled = включено
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
disabled = выключено
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
enable = включить
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
disable = выключить
# machine draft
no-room-3x3 = нет места! (3x3)
# machine draft
its-suction-function-is-use-it-in = Функция всасывания { $a1 ->
         [enabled] включена
        *[disabled] выключена
    }. Используйте в руке, чтобы переключить.
# machine draft
its-disposal-auto-transmit-function-is-a = Функция автопередачи в мусоропровод { $a1 ->
         [enabled] включена
        *[disabled] выключена
    }. Alt-клик, чтобы переключить.
# machine draft
you-the-boards-suction-function = Вы { $a1 ->
         [enable] включаете
        *[disable] выключаете
    } функцию всасывания платы.
# machine draft
you-the-boards-automatic-disposal-transm = Вы { $a1 ->
         [enable] включаете
        *[disable] выключаете
    } автоматическую передачу платы в мусоропровод.
# BandaStation: modular_bandastation/translations/public/ru_names/food_processor.toml
food-processor = пищевой комбайн
    .gen = пищевого комбайна
    .dat = пищевому комбайну
    .acc = пищевой комбайн
    .ins = пищевым комбайном
    .pre = пищевом комбайне
    .gender = male
# BandaStation: modular_bandastation/translations/public/ru_names/slime_processor.toml
slime-processor = переработчик слаймов
    .gen = переработчика слаймов
    .dat = переработчику слаймов
    .acc = переработчик слаймов
    .ins = переработчиком слаймов
    .pre = переработчике слаймов
    .gender = male
# machine draft
select-an-item = Выберите предмет
# machine draft
choose-a-new-brand = Выберите новую марку
# machine draft
n3000 = { WORD($a1) } 3000
