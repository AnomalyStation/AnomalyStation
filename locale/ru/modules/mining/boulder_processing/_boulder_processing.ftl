# machine draft
the-machine-reads-that-it-has-stored = Машина показывает, что хранит { $a1 }. Проведите ID, чтобы забрать их.
# machine draft
mining-points = { $a1 } шахтёрских очков
# machine draft
to-manually-remove-a-stored-boulder = { CAPITALIZE($a1) }, чтобы вручную извлечь сохранённый валун.<br />
# machine draft
right-click = Правый клик
# machine draft
storage-capacity-boulders = Вместимость хранилища = <b>{ $a1 }/{ $a2 } валунов</b>.
# machine draft
this-machine-can-process-up-to-at = Эта машина может обрабатывать до { $a1 } за раз.
# machine draft
boulders = { $a1 } валунов
# machine draft
its-in-place = Он <b>прикручен</b> на месте.
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
anchored = прикручена
# machine draft
it-needs-to-be-to-start-operations = Чтобы начать работу, машину нужно <b>прикрутить</b>.
# machine draft
its-maintenance-panel-can-be = Техническую панель можно открыть или закрыть <b>отвёрткой</b>.
# BandaStation: code/modules/bitrunning/objects/byteforge.dm
screwed = закрыта
# BandaStation: code/game/machinery/_machinery.dm
closed = закрыта
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# machine draft
the-whole-machine-can-be-apart = Всю машину можно разобрать <b>ломом</b>.
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
pried = ломом
# machine draft
this-machines-output-is-boosted-by-chemi = Выход этой машины усиливается <b>поступлением химикатов:</b><br>
# machine draft
provides-boost = &bull; { $a1 }: даёт { $a2 }% усиления
# machine draft
upon-being-boosted-successfully-will-pro = <br>При успешном усилении { CASE($a1, "nom") } будет производить: { $a2 }.
# machine draft
not-enough-energy = Не хватает энергии!
# machine draft
is-processed-by = { CAPITALIZE(CASE($a1, "nom")) } перерабатывается { CASE($a2, "ins") }!
# machine draft
your-are-shred-into-bits-by = { CAPITALIZE(CASE($a2, "nom")) } разрывает ваш { CASE($a1, "acc") } на куски!
# machine draft
you-get-processed-into-bits-by = { CAPITALIZE(CASE($a1, "nom")) } перерабатывает вас на кусочки!
# machine draft
cannot-accept = не принимается!
# machine draft
accepted = принято
# machine draft
no-points-to-claim = нет очков для получения!
# machine draft
transfer-points = Передать очки
# machine draft
you-claim-mining-points-from-to = Вы переводите { $a1 } шахтёрских очков из { CASE($a2, "gen") } на { CASE($a3, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
anchor-it-first = нужно прикрутить к полу!
# machine draft
close-panel = закройте панель!
# machine draft
no-boulders-to-remove = нет валунов для снятия!
# machine draft
no-space-to-remove = нет места для снятия!
# machine draft
how-many-mining-points-do-you-wish = Сколько шахтёрских очков вы хотите получить? Баланс ID-карты: { $a1 }, накоплено шахтёрских очков: { $a2 }
# machine draft
chor = { $a1 ->
    [Unan] Открепить
   *[An] Закрепить
 }
# machine draft
deconstruct = Разобрать
# machine draft
panel = { $a1 ->
    [Close] Закрыть панель
    [close] Закрыть панель
   *[Open] Открыть панель
 }
# machine draft
remove-boulder = Вынуть валун
# machine draft
insert-boulder = Вставить валун
# machine draft
claim-mining-points = Получить шахтёрские очки
