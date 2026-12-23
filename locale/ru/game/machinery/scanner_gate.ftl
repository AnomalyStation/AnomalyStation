# machine draft
its-set-to-scan-for = Настроен на поиск { CASE($a1, "gen") }.
# machine draft
the-control-panel-is-id-locked-swipe = Панель управления заблокирована по ID. Проведите действующей ID-картой, чтобы разблокировать.
# machine draft
the-control-panel-is-unlocked-swipe-an = Панель управления разблокирована. Проведите ID-картой, чтобы заблокировать.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
unlocked = разблокирован
# BandaStation: code/modules/power/apc/apc_tool_act.dm
nothing-happens = ничего не произошло!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
locked = заблокирован
# machine draft
id-checker-disabled = проверка ID отключена
# BandaStation: code/game/machinery/scanner_gate.dm
warrant = ордер на задержание
# BandaStation: code/game/machinery/scanner_gate.dm
mindshield = имплант защиты разума
# BandaStation: code/game/machinery/scanner_gate.dm
infection = инфекцию уровня «{ $a1 }»
# BandaStation: code/game/machinery/scanner_gate.dm
romerol-infection = вирус Ромерола
# BandaStation: code/game/machinery/scanner_gate.dm
weapons = оружие
# BandaStation: code/game/machinery/scanner_gate.dm
starvation = голодание
# BandaStation: code/game/machinery/scanner_gate.dm
obesity = ожирение
# BandaStation: code/game/machinery/scanner_gate.dm
detection-bypassed = Отмена сканирования на { $a1 }.
# machine draft
not-detected = { CAPITALIZE($a1) } не обнаружено!!
# machine draft
detected = { CAPITALIZE(CASE($a1, "nom")) } обнаружен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!!
