# machine draft
repairs-the-suit-sensors-on-with = { CAPITALIZE(CASE($a1, "nom")) } чинит датчики костюма { CASE($a2, "gen") } с помощью { CASE($a3, "gen") }.
# machine draft
already-has-sensors = уже есть датчики!
# machine draft
installing-sensors = установка датчиков...
# machine draft
sensors-installed = датчики установлены
# machine draft
accessory-attached = аксессуар прикреплён
# BandaStation: code/modules/clothing/under/_under.dm
accessory-removed = аксессуар снят
# BandaStation: code/modules/clothing/under/_under.dm
no-accessories-to-remove = нет аксессуаров для снятия!
# BandaStation: code/modules/clothing/under/_under.dm
non-functional-repair-with-cable-coil = <font color='#ffcc33'>Не работают: Почините с помощью проводов</font>
# BandaStation: code/modules/clothing/under/_under.dm
not-present = Отсутствуют
# BandaStation: code/modules/clothing/under/_under.dm
functional-locked = Работают, Заблокированы
# BandaStation: code/modules/clothing/under/_under.dm
functional = Работают
# machine draft
alt-click-on-to-wear-it = Alt-клик по { CASE($a1, "dat") }, чтобы носить { $a2 ->
        [normally] как обычно
       *[casually] небрежно
    }.
# BandaStation: code/modules/clothing/under/_under.dm
normally = стандартный
# BandaStation: code/modules/clothing/under/_under.dm
casually = свободный
# BandaStation: code/modules/clothing/under/_under.dm
the-medical-sensors-appear-to-be-shorted = Похоже, медицинские датчики закоротили. Вы можете починить их с помощью проводов.
# BandaStation: code/modules/clothing/under/_under.dm
its-sensors-appear-to-be-disabled = Датчики, похоже, отключены.
# BandaStation: code/modules/clothing/under/_under.dm
its-binary-life-sensors-appear-to-be = Датчики "жив-мертв", похоже, включены.
# BandaStation: code/modules/clothing/under/_under.dm
its-vital-tracker-appears-to-be-enabled = Датчики жизненных показателей, похоже, включены.
# BandaStation: code/modules/clothing/under/_under.dm
its-vital-tracker-and-tracking-beacon-ap = Датчики жизненных показателей и маячок слежения, похоже, включены.
# BandaStation: code/modules/clothing/under/_under.dm
you-can-always-get-new-suit-sensors = Вы всегда можете получить новые датчики из автолата
# BandaStation: code/modules/clothing/under/_under.dm
it-isnt-equipped-with-medical-sensors = Отсутствуют медицинские датчики.
# BandaStation: code/modules/clothing/under/_under.dm
it-has-attached = Имеет прикрепленные: { $a1 }.
# BandaStation: code/modules/clothing/under/_under.dm
alt-right-click-to-remove = Альт-ПКМ для снятия { CASE($a1, "gen") }.
# machine draft
doesnt-have-sensors = нет датчиков!
# machine draft
cutting-out-sensors = вырезание датчиков...
# BandaStation: code/modules/clothing/under/_under.dm
s-medical-sensors-short-out = Медицинские датчики на { CASE($a1, "pre") } коротят!
# BandaStation: code/modules/clothing/under/_under.dm
the-makes-an-electronic-sizzling-sound = { CAPITALIZE(CASE($a1, "nom")) } издает электронный шипящий звук!
# machine draft
sensors = датчики { $a1 ->
        [missing] отсутствуют
       *[other] не сломаны
    }!
# BandaStation: code/modules/clothing/under/_under.dm
the-s-medical-sensors-flash-and-change = Медицинские датчики на { CASE($a1, "pre") } быстро мигают и меняются!
# BandaStation: code/modules/clothing/under/_under.dm
select-a-sensor-mode = Выберите режим датчиков
# BandaStation: code/modules/clothing/under/_under.dm
suit-sensors = Медицинские датчики
# BandaStation: code/modules/clothing/under/_under.dm
you-disable-your-suits-remote-sensing-eq = Вы отключаете датчики на комбинезоне.
# BandaStation: code/modules/clothing/under/_under.dm
your-suit-will-now-only-report-whether = Ваш комбинезон теперь будет сообщать только о том, живы вы или мертвы.
# BandaStation: code/modules/clothing/under/_under.dm
your-suit-will-now-only-report-your = Ваш комбинезон теперь будет сообщать только о ваших жизненных показателях.
# BandaStation: code/modules/clothing/under/_under.dm
your-suit-will-now-report-your-exact = Ваш комбинезон теперь будет сообщать о ваших жизненных показателях и ваши текущие координаты.
# BandaStation: code/modules/clothing/under/_under.dm
set-to-tracking = режим - слежение
# BandaStation: code/modules/clothing/under/_under.dm
too-far = слишком далеко!
# BandaStation: code/modules/clothing/under/_under.dm
sensor-controls-locked = управление датчиков заблокировано!
# BandaStation: code/modules/clothing/under/_under.dm
sensors-shorted = датчики коротят!
# BandaStation: code/modules/clothing/under/_under.dm
no-sensors-to-adjust = отсутствуют датчики!
# BandaStation: code/modules/clothing/under/_under.dm
toggle-suit-sensors = Переключить датчики
# BandaStation: code/modules/clothing/under/_under.dm
set-suit-sensors-to-tracking = Поставить датчики на слежение
# BandaStation: code/modules/clothing/under/_under.dm
attach-accessory = Прикрепить аксессуар
# BandaStation: code/modules/clothing/under/_under.dm
remove-accessory = Убрать аксессуар
# BandaStation: code/modules/clothing/under/_under.dm
repair-suit-sensors = Починить датчики
# machine draft
install-suit-sensors = Установить датчики костюма
# machine draft
cut-suit-sensors = Перерезать датчики костюма
# machine draft
wear = { $a1 ->
        [normally] Носить как обычно
       *[casually] Носить небрежно
    }
# BandaStation: code/modules/clothing/under/_under.dm
cant-be-adjusted = нельзя сменить стиль!
# BandaStation: code/modules/clothing/under/_under.dm
you-adjust-the-suit-to-wear-it = Вы изменяете стиль на свободный.
# BandaStation: code/modules/clothing/under/_under.dm
you-adjust-the-suit-back-to-normal = Вы изменяете стиль на стандартный.
# machine draft
under = нательная одежда
    .gen = нательной одежды
    .dat = нательной одежде
    .acc = нательную одежду
    .ins = нательной одеждой
    .pre = нательной одежде
    .gender = female
