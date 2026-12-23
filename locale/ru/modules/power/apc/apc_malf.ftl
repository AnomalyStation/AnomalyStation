# BandaStation: code/modules/power/apc/apc_malf.dm
you-are-already-hacking-an-apc = Вы уже взламываете ЛКП!
# BandaStation: code/modules/power/apc/apc_malf.dm
beginning-override-of-apc-systems-this-t = Запуск взлома систем ЛКП. Это займет некоторое время, в течении которого вы не сможете выполнять другие действия.
# BandaStation: code/modules/power/apc/apc_malf.dm
you-must-evacuate-your-current-apc-first = Вы должны сначала эвакуироваться из вашего текущего ЛКП!
# BandaStation: code/modules/power/apc/apc_malf.dm
you-cannot-shunt = Перемещение невозможно!
# BandaStation: code/modules/power/apc/apc_malf.dm
is-already-occupied = { CAPITALIZE($a1) } уже занята!
# BandaStation: code/modules/power/apc/apc_malf.dm
theres-nothing-in-to-transfer = В { CASE($a1, "dat") } ничего нет для передачи!
# BandaStation: code/modules/power/apc/apc_malf.dm
is-either-inactive-or-destroyed = { CAPITALIZE($a1) } неактивен или уничтожен!
# BandaStation: code/modules/power/apc/apc_malf.dm
is-refusing-all-attempts-at-transfer = { CAPITALIZE($a1) } блокирует все попытки передачи!
# BandaStation: code/modules/power/apc/apc_malf.dm
theres-already-a-transfer-in-progress = Передача уже выполняется!
# BandaStation: code/modules/power/apc/apc_malf.dm
slots-into = { CAPITALIZE($a1) } вставляет { CASE($a2, "acc") } в { CASE($a3, "acc") }...
# BandaStation: code/modules/power/apc/apc_malf.dm
transfer-process-initiated-sending-reque = Процесс передачи запущен. Отправлен запрос на подтверждение ИИ...
# BandaStation: code/modules/power/apc/apc_malf.dm
ai-denied-transfer-request-process-termi = ИИ отклонил запрос на передачу. Процесс прерван.
# BandaStation: code/modules/power/apc/apc_malf.dm
location-changed-process-terminated = Местоположение изменено. Процесс прерван.
# BandaStation: code/modules/power/apc/apc_malf.dm
moved-away-transfer-canceled = { CAPITALIZE($a1) } отошёл! Передача отменена.
# BandaStation: code/modules/power/apc/apc_malf.dm
ai-accepted-request-transferring-stored = ИИ принял запрос. Передача сохранённого сознания в { CASE($a1, "acc") }...
# BandaStation: code/modules/power/apc/apc_malf.dm
transfer-starting-you-will-be-moved-to = Начало передачи. Вы будете перемещены в { CASE($a1, "acc") } в ближайшее время.
# BandaStation: code/modules/power/apc/apc_malf.dm
was-interrupted-transfer-canceled = { CAPITALIZE($a1) } прервали! Передача отменена.
# BandaStation: code/modules/power/apc/apc_malf.dm
transfers-to = { CAPITALIZE($a1) } перемещает { $a2 } в { CASE($a3, "acc") }!
# BandaStation: code/modules/power/apc/apc_malf.dm
transfer-complete-is-now-stored-in = Передача завершена! { $a1 } теперь сохранён в { CASE($a2, "acc") }.
# BandaStation: code/modules/power/apc/apc_malf.dm
transfer-complete-youve-been-stored-in-s = Передача завершена! Вы были сохранены в { $a2 } у { $a1 }.
# machine draft
apc-copy = копия в ЛКП ({ $a1 })
    .gen = копии в ЛКП ({ $a1 })
    .dat = копии в ЛКП ({ $a1 })
    .acc = копию в ЛКП ({ $a1 })
    .ins = копией в ЛКП ({ $a1 })
    .pre = копии в ЛКП ({ $a1 })
    .gender = female
# machine draft
ai-eye = { $a1 } (глаз ИИ)
    .gen = { $a1 } (глаз ИИ)
    .dat = { $a1 } (глаз ИИ)
    .acc = { $a1 } (глаз ИИ)
    .ins = { $a1 } (глаз ИИ)
    .pre = { $a1 } (глаз ИИ)
    .gender = male
# machine draft
are-you-sure-that-you-want-to = Вы уверены, что хотите переселиться? Вы покинете своё ядро!
# machine draft
shunt-to = Переселиться в { CASE($a1, "acc") }?
# machine draft
is-attempting-to-transfer-you-to-do = { CAPITALIZE(CASE($a1, "nom")) } пытается перенести вас в { CASE($a2, "acc") }. Вы согласны?
# machine draft
apc-transfer = Перенос в АПЦ
