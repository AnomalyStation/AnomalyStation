# BandaStation: code/game/machinery/computer/apc_control.dm
access-controller-shorted = управление доступами замкнуто
# machine draft
logging-restored-to-full-functionality-a = -=- С этого момента ведение журнала полностью восстановлено -=-
# machine draft
is-being-controlled-by-someone-else = { CAPITALIZE(CASE($a1, "nom")) } управляется кем-то другим!
# machine draft
remotely-accessed-apc-in = { CAPITALIZE(CASE($a1, "nom")) } удалённо получил доступ к ЛКП в { CASE($a2, "pre") }
# machine draft
logged-in-to-the-terminal = { CAPITALIZE(CASE($a1, "nom")) } вошёл в терминал
# machine draft
attempted-to-log-into-the-terminal = { CAPITALIZE(CASE($a1, "nom")) } пытается войти в терминал
# machine draft
id-rejected-access-denied = ID отклонена, доступ запрещён!
# machine draft
logged-out-of-the-terminal = { CAPITALIZE(CASE($a1, "nom")) } вышел из терминала
# machine draft
checked-logs = Проверены логи
# machine draft
checked-apcs = Проверены ЛКП
# BandaStation: code/_globalvars/lists/clothing.dm
off = Отключено
# machine draft
auto-off = Автовыкл
# machine draft
on = Вкл
# machine draft
auto-on = Автовкл
# machine draft
set-apc-to = ЛКП { $a1 }: задано «{ $a2 ->
         [equipment] оборудование
         [lighting] освещение
        *[environ] среда
    }» — { $a3 }
# machine draft
turned-apc-s-breaker = Выключатель ЛКП { CASE($a1, "gen") }: { $a2 }
# BandaStation: code/game/machinery/computer/apc_control.dm
does-not-support-ai-control = { CAPITALIZE($a1) } не доступен для контроля ИИ.
