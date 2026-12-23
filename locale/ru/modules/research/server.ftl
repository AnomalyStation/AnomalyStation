# machine draft
offline-server-unpowered = Не в сети - сервер обесточен
# machine draft
offline-server-control-disabled = Не в сети - управление сервером отключено
# machine draft
offline-reboot-required = Не в сети - нужна перезагрузка
# machine draft
it-looks-incredibly-resistant-to-damage = Выглядит невероятно устойчивым к повреждениям!
# machine draft
nominal-hard-drive-missing = Норма — жёсткий диск отсутствует
# machine draft
the-front-panel-is-dangling-open-the = Передняя панель болтается открытой. Жёсткий диск в защищённом корпусе. Похоже, его придётся <b>выломать</b>.
# machine draft
the-front-panel-is-dangling-open-the-2 = Передняя панель болтается открытой. Жёсткий диск вынут из корпуса. Он всё ещё подключён <b>проводами</b>.
# machine draft
the-front-panel-is-dangling-open-all = Передняя панель болтается открытой. Внутри видны только перерезанные провода и искорёженный металл.
# machine draft
the-front-panel-is-dangling-open-the-3 = Передняя панель болтается открытой. Жёсткий диск внутри уничтожен, а провода все сгорели.
# machine draft
you-can-see-screw-you-start-unscrewing = Вы видите { $a1 } { $a1 ->
        [one] винт
       *[few] винта
        [many] винтов
    }. Вы начинаете откручивать { CASE($a2, "acc") }...
# machine draft
the-screw-breaks-as-you-remove-it = Винт ломается, когда вы его вынимаете. Осталось всего { $a1 }...
# machine draft
you-remove-the-last-screw-from-s = Вы выкручиваете последний винт из передней панели { CASE($a1, "gen") }.
# machine draft
you-can-see-in-a-secure-housing = Вы видите { CASE($a1, "acc") } в защищённом корпусе за передней панелью. Вы начинаете высвобождать его...
# machine draft
you-destroy-the-housing-prying-free = Вы разрушаете корпус, высвобождая { CASE($a1, "acc") }.
# machine draft
there-are-wire-connected-to-you-start = { $a1 ->
        [one] К { CASE($a2, "dat") } подключён { $a1 } провод. Вы начинаете перерезать { CASE($a3, "acc") }...
        [few] К { CASE($a2, "dat") } подключено { $a1 } провода. Вы начинаете перерезать { CASE($a3, "acc") }...
       *[many] К { CASE($a2, "dat") } подключено { $a1 } проводов. Вы начинаете перерезать { CASE($a3, "acc") }...
    }
# machine draft
you-cut-the-final-wire-and-remove = Вы перерезаете последний провод и снимаете { CASE($a1, "acc") }.
# machine draft
you-delicately-cut-the-wire-wire-left = Вы аккуратно перерезаете провод. Осталось проводов: { $a1 }...
# machine draft
the-front-panel-is-closed-you-can = Передняя панель закрыта. Видны углубления, в которых могут быть <b>винты</b>.
# machine draft
text = { $a1 } { $a2 }
    .gen = { CASE($a1, "gen") } { $a2 }
    .dat = { CASE($a1, "dat") } { $a2 }
    .acc = { CASE($a1, "acc") } { $a2 }
    .ins = { CASE($a1, "ins") } { $a2 }
    .pre = { CASE($a1, "pre") } { $a2 }
    .gender = { GENDER($a1) }
# BandaStation: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm
saved-to-multitool-buffer = сохранён в буффер мультитула
# machine draft
you-cant-find-an-obvious-maintenance-hat = не найти техлюк!
# machine draft
you-cant-find-a-place-to-insert = не найти, куда вставить!
# machine draft
you-werent-trained-to-install-this = вас не учили это устанавливать!
# machine draft
the-hdd-housing-is-completely-broken-it = отсек жёсткого диска разбит, не влезет!
# machine draft
the-hdd-housing-is-completely-broken-and = отсек диска разбит, все провода перерезаны!
# machine draft
the-inside-is-scorched-and-all-the = внутри всё обуглено, провода сгорели!
# machine draft
master = { CASE($a1, "nom") } (главный)
    .gen = { CASE($a1, "gen") } (главный)
    .dat = { CASE($a1, "dat") } (главный)
    .acc = { CASE($a1, "acc") } (главный)
    .ins = { CASE($a1, "ins") } (главный)
    .pre = { CASE($a1, "pre") } (главный)
    .gender = { GENDER($a1) }
