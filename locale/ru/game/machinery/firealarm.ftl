# machine draft
sparks-fly-out-of = Из { CASE($a1, "gen") } летят искры!
# machine draft
the-local-area-hazard-light-is-flashing = Сигнальная лампа опасности в этой зоне мигает.
# machine draft
the-fault-location-display-is = Дисплей места неисправности: { $a1 } ({ $a2 }).
# machine draft
automatic-detection = Автоматическое обнаружение
# machine draft
manual-trigger = Ручной запуск
# machine draft
the-station-security-alert-level-is = Уровень угрозы станции: { $a1 }.
# machine draft
left-click-to-activate-all-firelocks-in = <b>Левый клик</b>, чтобы активировать все пожарные шлюзы в этой области.
# machine draft
right-click-to-reset-firelocks-in-this = <b>Правый клик</b>, чтобы сбросить пожарные шлюзы в этой зоне.
# machine draft
the-local-area-thermal-detection-light-i = Индикатор теплового обнаружения в окрестностях { $a1 ->
         [lit] горит
        *[unlit] не горит
    }.
# BandaStation: code/modules/language/moffic.dm
lit = лит
# machine draft
unlit = не горит
# machine draft
wires = провода { $a1 ->
        [exposed] открыты
       *[unexposed] закрыты
    }
# BandaStation: code/modules/antagonists/heretic/magic/flesh_surgery.dm
already-in-good-condition = уже в хорошем состоянии!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
repairing = ремонтируем...
# BandaStation: code/modules/power/apc/apc_tool_act.dm
repaired = отремонтирован
# machine draft
no-wires-to-cut = нет проводов для перерезания!
# machine draft
wires-removed = провода убраны
# machine draft
removing-circuit = снятие схемы...
# machine draft
broken-circuit-removed = сломанная схема извлечена
# machine draft
circuit-removed = схема извлечена
# machine draft
remove-first = сначала уберите { $a1 ->
        [wires] провода
       *[circuit] плату
    }!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
removed = снятие { CASE($a1, "gen") }
# machine draft
expose-wires-first = сначала откройте провода!
# machine draft
need-5-cables = нужно 5 кабелей!
# machine draft
wires-installed = провода установлены
# machine draft
cant-install = нельзя установить!
# machine draft
circuit-installed = схема установлена
# machine draft
cannot-place-in-this-area = нельзя размещать в этой зоне!
# machine draft
control-circuitry-malfunctioning = схемы управления неисправны!
# machine draft
text = { CASE($a2, "nom") } { $a3 } ({ $a1 })
    .gen = { CASE($a2, "gen") } { $a3 } ({ $a1 })
    .dat = { CASE($a2, "dat") } { $a3 } ({ $a1 })
    .acc = { CASE($a2, "acc") } { $a3 } ({ $a1 })
    .ins = { CASE($a2, "ins") } { $a3 } ({ $a1 })
    .pre = { CASE($a2, "pre") } { $a3 } ({ $a1 })
    .gender = { GENDER($a2) }
# machine draft
circuitry-fried = схемы сгорели
# machine draft
triggered-alarm = тревога включена!
# machine draft
reset-alarm = тревога сброшена
# machine draft
thermal-sensors-unresponsive = термодатчики не отвечают!
# machine draft
thermal-sensors = термодатчики { $a1 ->
        [enabled] включены
       *[disabled] выключены
    }
# machine draft
examine-wires = Осмотреть провода
# machine draft
install-wires = Проложить провода
# machine draft
remove-wires = Вынуть провода
# machine draft
repair = Починить
# machine draft
turn-off = Выключить
# machine draft
turn-off-alarm = Выключить тревогу
# machine draft
turn-on = Включить
# machine draft
turn-on-alarm = Включить тревогу
# machine draft
wires-2 = { $a1 ->
    [Unexpose] Закрыть провода
   *[Expose] Открыть провода
 }
# machine draft
toggle-automatic-fire-detection = Переключить автоматическое обнаружение пожара
# machine draft
remove-circuit = Извлечь плату
# machine draft
remove-fire-alarm = Снять пожарную сигнализацию
# machine draft
install-circuit = Установить плату
