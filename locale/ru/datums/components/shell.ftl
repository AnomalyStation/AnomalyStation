# BandaStation: code/datums/components/shell.dm
there-is-no-integrated-circuit-attached = Нет прикреплённой интегральной платы.
# BandaStation: code/datums/components/shell.dm
there-is-an-integrated-circuit-attached = Прикреплена интегральная плата. Используйте мультитул для доступа к проводке. Используйте отвёртку, чтобы извлечь её из { CASE($a1, "acc") }.
# machine draft
the-cover-panel-to-the-integrated-circui = Крышка интегральной схемы заблокирована.
# machine draft
the-cover-panel-to-the-integrated-circui-2 = Крышка интегральной схемы разблокирована.
# machine draft
the-charge-meter-reads = Индикатор заряда показывает { $a1 }%.
# machine draft
there-is-a-usb-port-on-the = Спереди есть <b>USB-порт</b>.
# machine draft
the-shell-does-not-require-a-battery = Корпусу не нужна батарея для работы, он будет брать питание от ЛКП зоны, когда возможно.
# machine draft
cant-put-cell-in-directly = нельзя вставить элемент питания напрямую!
# machine draft
locked = заперто { $a1 }
# machine draft
unlocked = отперто { $a1 }
# machine draft
owner-id-set-for = владелец ID установлен: { CASE($a1, "acc") }
# machine draft
there-is-already-a-circuitboard-inside = внутри уже есть печатная плата!
# machine draft
this-is-too-large-to-fit-into = это слишком велико, чтобы поместиться в { CASE($a1, "acc") }!
# machine draft
its-locked = заперто!
# machine draft
you-unscrew-from = вы выкручиваете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
it-wont-fit = не влезет!
# machine draft
this-shell-has-no-usb-ports = у этой оболочки нет USB-портов
# machine draft
no-circuit-inside = внутри нет схемы
# machine draft
circuit-is-locked = схема заблокирована!
# machine draft
the-integrated-circuit-is-non-functional = <b>Интегральная схема не работает, пока оболочка не закреплена.</b>
# machine draft
text = { CASE($a1, "nom") } ({ $a2 })
    .gen = { CASE($a1, "gen") } ({ $a2 })
    .dat = { CASE($a1, "dat") } ({ $a2 })
    .acc = { CASE($a1, "acc") } ({ $a2 })
    .ins = { CASE($a1, "ins") } ({ $a2 })
    .pre = { CASE($a1, "pre") } ({ $a2 })
    .gender = { GENDER($a1) }
