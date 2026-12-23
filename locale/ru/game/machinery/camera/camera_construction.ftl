# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-hear-welding = Вы слышите звук сварки.
# machine draft
unwelds-leaving-it-as-just-a-frame = { CAPITALIZE(CASE($a1, "nom")) } разваривает { CASE($a2, "acc") }, оставляя лишь каркас, прикрученный к стене.
# machine draft
you-unweld-leaving-it-as-just-a = Вы отвариваете { CASE($a1, "acc") }, оставляя только раму, прикрученную к стене
# machine draft
no-network-found-please-hang-up-and = Сеть не найдена, пожалуйста, положите трубку и повторите звонок!
# machine draft
you-screw-the-cameras-panel = Вы { $a1 ->
        [open] открываете
       *[closed] закрываете
    } панель камеры отвёрткой.
# machine draft
you-cut-the-wires-from-the-circuits = Вы отрезаете провода от схемы.
# machine draft
you-detach-from-its-place = Вы отсоединяете { CASE($a1, "acc") } от его места.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
you-remove-from = Вы извлекаете { CASE($a1, "acc") } из { CASE($a2, "acc") }.
# machine draft
you-the-cameras-focus = Вы { $a1 ->
        [restore] восстанавливаете
       *[other] сбиваете
    } фокус камеры.
# machine draft
already-has-that-upgrade = У { CASE($a1, "gen") } уже есть это улучшение!
# machine draft
you-attach-into-s-inner-circuits = Вы прикрепляете { CASE($a1, "acc") } к внутренним схемам { CASE($a2, "gen") }.
# machine draft
you-need-two-lengths-of-cable-to = Нужно два мотка кабеля, чтобы подключить { CASE($a1, "acc") }!
# machine draft
you-add-wires-to = Вы добавляете провода в { CASE($a1, "acc") }.
# machine draft
you-hold-up-up-to-the-camera = Вы подносите { CASE($a1, "acc") } к камере...
# machine draft
holds-up-to-your-camera = { CAPITALIZE(CASE($a1, "nom")) } подносит <a href='byond://?_src_=usr;show_paper_note={ $a2 };'>{ CASE($a3, "acc") }</a> к вашей камере...
# machine draft
holds-up-to-one-of-your-cameras = { CAPITALIZE($a1) } подносит <a href='byond://?_src_=usr;{ $a2 };'>{ $a3 }</a> к одной из ваших камер...
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
welded = приварены
# machine draft
welding = { $a1 ->
        [un] разваривание...
       *[other] сваривание...
    }
# machine draft
stopped-welding = { $a1 ->
        [un] разваривание прервано!
       *[other] сваривание прервано!
    }
# machine draft
unwelded = разварено
# machine draft
part-removal = Удаление детали
# machine draft
which-networks-would-you-like-to-connect = К каким сетям подключить эту камеру? Разделяйте сети запятой. Без пробелов!{"\u000A"}Например: SS13,Security,Secret
# machine draft
set-network = Задать сеть
# machine draft
select-a-part-to-remove = Выберите деталь для извлечения
