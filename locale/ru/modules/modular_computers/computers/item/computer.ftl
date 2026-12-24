# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-insert-into-the-card-slot = Вы вставляете { $a1 } в слот карты.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
inserted-id = вставлен ID
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-insert-into-the-secondary-card-slot = Вы вставляете { $a1 } в слот дополнительной карты.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
inserted-secondary-id = вставлен дополнительный ID
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-remove-from-the-secondary-card-slot = Вы вытаскиваете { $a1 } из слота дополнительной карты.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
removed-secondary-id = дополнительный ID извлечён
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-remove-from-the-card-slot = Вы вытаскиваете { $a1 } со слота карты.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
removed-id = извлечён ID
# BandaStation: code/game/objects/items/cards_ids.dm
yes = Да
# BandaStation: code/game/objects/items/cards_ids.dm
no = Нет
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-swipe-with-a-console-window-fills = Вы проводите по { CASE($a1, "dat") } { CASE($a2, "ins") }. Окно консоли включается, но оно быстро закрывается после того, как в него записывается всего несколько строк.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-swipe-with-a-console-window-momentar = Вы проводите по { CASE($a1, "dat") } { CASE($a2, "ins") }. Окно консоли на мгновение заполняет белый текст, быстро прокручиваемый по экрану.
# BandaStation: code/game/machinery/_machinery.dm
it-looks-slightly-damaged = Имеет незначительные повреждения.
# BandaStation: code/game/machinery/_machinery.dm
it-appears-heavily-damaged = Имеет значительные повреждения.
# BandaStation: code/game/machinery/_machinery.dm
its-falling-apart = Разваливается на части!
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
it-is-upgraded-with-an-experimental-long = Он оснащён экспериментальными сетевыми возможностями дальнего действия, позволяющими работать на частотах NTNet на удалении.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
it-has-gq-of-storage-capacity = Ёмкость жёсткого диска { $a1 } GQ.
# machine draft
it-has-card-inserted-in-its-card = В слот для карты вставлена карта { CASE($a1, "gen") }.{ $a2 }
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
alt-click-to-eject-it = Alt+ЛКМ, чтобы вытащить.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
its-identification-card-slot-is-currentl = Слот ID-карты занят.
# machine draft
it-has-card-stored-in-its-secondary = В его дополнительном слоте для карт хранится карта { CASE($a1, "gen") }. { $a2 }
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
its-secondary-identification-card-slot-i = Дополнительный слот ID-карты занят.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
right-click-it-with-a-screwdriver-to = ПКМ с отвёрткой, чтобы вытащить { CASE($a1, "acc") }.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
storage-capacity-gq = Жёсткий диск: { $a1 }/{ $a2 }GQ
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
paper-level = Количество бумаги: { $a1 } / { $a2 }.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-send-an-activation-signal-to-but = Вы отправляете сигнал активации на { CASE($a1, "acc") }, но он выдаёт код ошибки. Должно быть, он повреждён.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-press-the-power-button-but-the = Вы нажимаете кнопку питания, но компьютер не загружается, отображая различные ошибки, прежде чем снова выключиться.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-send-an-activation-signal-to-turning = Вы отправляете сигнал активации на { CASE($a1, "acc") }, включая его.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-press-the-power-button-and-start = Вы нажимаете кнопку питания, включая { CASE($a1, "acc") }.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-send-an-activation-signal-to-but-2 = Вы отправляете сигнал активации на { CASE($a1, "acc") }, но он не отвечает.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-press-the-power-button-but-does = Вы нажимаете кнопку питания { CASE($a1, "acc") }, но он не отвечает.
# machine draft
displays-a-notification = { CAPITALIZE(CASE($a1, "nom")) } показывает уведомление { $a2 }: { $a3 }
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
s-screen-shows-i-o-error-unable = Монитор { CASE($a1, "gen") } показывает предупреждение "ОШИБКА ВВОДА/ВЫВОДА - Невозможно запустить программу".
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
displays-a-maximal-cpu-load-reached-unab = { CAPITALIZE($a1) } показывает ошибку "Максимальная нагрузка на ЦП. Не удаётся запустить другую программу.".
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
s-screen-shows-unable-to-connect-to = { CAPITALIZE($a1) } показывает предупреждение "Не удаётся подключиться к NTNet. Пожалуйста, повторите попытку. Если проблема не устраняется, обратитесь к своему системному администратору.".
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
shuts-down = { CAPITALIZE($a1) } выключается.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
disrupted = сбой!
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
cell-removed = батарея извлечена
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
no-cell = нет батареи!
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
disassembled = разобрано
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
does-not-require-repairs = { CAPITALIZE($a1) } не требует починки.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-begin-repairing-damage-to = Вы начинаете чинить повреждения { CASE($a1, "acc") }...
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-repair = Вы чините { CASE($a1, "acc") }.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
no-id = нет ID!
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
inserted-pai = пИИ установлен
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-try-to-connect-to-but-its = Вы пытаетесь установить { CASE($a1, "acc") } к { CASE($a2, "dat") }, но разъём уже занят.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
you-plug-to = Вы вставляете { CASE($a1, "acc") } в { CASE($a2, "dat") }.
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
no-space = заполнено!
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
photo-scanned = фото отсканировано
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
disks-swapped = диски поменяны местами
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
disk-inserted = диск вставлен
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
no-more-room = нет больше места!
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
inserted-paper = бумага вставлена
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
empty-bin = корзина пуста!
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
added-in-new-sheets-you-now-have = Добавлено { $a1 } новых листов. У вас теперь { $a2 } / { $a3 } сохранённой бумага для печати.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
breaks-apart = { CAPITALIZE($a1) } распадается на части!
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
removed-pai = пИИ извлечён
# machine draft
is-displaying = На { CASE($a1, "pre") } отображается { CASE($a2, "nom") }:
# machine draft
text = { $a1 } ({ WORD($a2) })
    .gen = { CASE($a1, "gen") } ({ WORD($a2) })
    .dat = { CASE($a1, "dat") } ({ WORD($a2) })
    .acc = { CASE($a1, "acc") } ({ WORD($a2) })
    .ins = { CASE($a1, "ins") } ({ WORD($a2) })
    .pre = { CASE($a1, "pre") } ({ WORD($a2) })
# machine draft
modular-microcomputer = модульный микрокомпьютер
    .gen = модульного микрокомпьютера
    .dat = модульному микрокомпьютеру
    .acc = модульный микрокомпьютер
    .ins = модульным микрокомпьютером
    .pre = модульном микрокомпьютере
    .gender = male
# machine draft
a-small-portable-microcomputer = Небольшой портативный микрокомпьютер.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
already-emagged = уже емагнут!
# machine draft
turn-it-on-first = сначала включите!
# machine draft
syndieos-loaded = syndieOS загружена
# machine draft
deconstruct = Разобрать
# machine draft
insert-id = Вставить ID-карту
# machine draft
remove-cell = Вынуть батарею
# machine draft
remove-id = Вынуть ID-карту
# machine draft
swap-id = Заменить ID-карту
# machine draft
swap-secondary-id = Заменить вторую ID-карту
# machine draft
insert-secondary-id = Вставить вторую ID-карту
# machine draft
remove-secondary-id = Вынуть вторую ID-карту
# machine draft
remove-pai = Вынуть пИИ
# machine draft
remove-disk = Вынуть диск
# machine draft
this-computer-is-turned-off-would-you = Этот компьютер выключен. Хотите включить его?
