# machine draft
illegal-limb-production-enabled = незаконное производство конечностей включено
# machine draft
begins-to-load-in = { CAPITALIZE(CASE($a1, "nom")) } начинает заряжать { CASE($a2, "acc") } в { CASE($a3, "acc") }...
# machine draft
you-begin-to-load-designs-from = Вы начинаете загружать чертежи из { CASE($a1, "gen") }...
# machine draft
you-hear-the-clatter-of-a-floppy = Вы слышите лязг дисковода.
# BandaStation: code/modules/food_and_drinks/machinery/microwave.dm
buzzes = { CAPITALIZE(CASE($a1, "nom")) } жужжит.
# machine draft
the-buzzes = { CAPITALIZE(CASE($a1, "nom")) } жужжит.
# machine draft
synthetic = { WORD($a2) } (синтетика, { WORD($a1) })
# machine draft
the-status-display-reads-storing-up-to = Дисплей состояния показывает: хранение до <b>{ $a1 }u</b> реагентов.<br>Расход реагентов: <b>{ $a2 }%</b>.
# machine draft
the-limb-grower-is-busy-please-wait = Выращиватель конечностей занят. Дождитесь завершения предыдущей операции.
# machine draft
chor = { $a1 ->
    [Unan] Открепить
   *[An] Закрепить
 }
# machine draft
panel = { $a1 ->
    [Close] Закрыть панель
    [close] Закрыть панель
   *[Open] Открыть панель
 }
# machine draft
load-limb-designs = Загрузить схемы конечностей
