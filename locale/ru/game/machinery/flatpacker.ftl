# machine draft
the-status-display-reads = Дисплей состояния показывает:
# machine draft
capable-of-packing-up-to-tier = Способно упаковать детали вплоть до <b>уровня { $a1 }</b>.
# machine draft
storing-up-to-material-units = Вмещает до <b>{ $a1 }</b> единиц материала.
# machine draft
material-consumption-at = Расход материалов: <b>{ $a1 }%</b>.
# machine draft
its-maintenance-panel-can-be = Техническую панель можно { $a2 ->
        [close] закрыть
       *[open] открыть
    } <b>отвёрткой</b>.
# machine draft
it-can-be-apart = Его можно разобрать <b>ломом</b>.
# machine draft
the-board-can-be-ejected-via = Плату можно извлечь: <b>Ctrl-клик</b>.
# machine draft
the-following-components-must-be-inserte = Следующие компоненты нужно вставить вручную перед упаковкой:
# machine draft
text = { CASE($a1, "nom") }: { $a2 }.
# BandaStation: code/datums/elements/wall_tearer.dm
busy = заняты!
# machine draft
max-count-reached = достигнут максимум!
# machine draft
is-stuck-in-hand = { CAPITALIZE(CASE($a1, "nom")) } застрял{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } в руке!
# machine draft
design-too-complex = Слишком сложный чертёж.
# machine draft
not-enough = Недостаточно { CASE($a1, "gen") }.
# machine draft
not-enough-materials-to-begin-production = Недостаточно материалов для начала производства.
# machine draft
no-power-to-dispense-sheets = Нет питания для выдачи листов
# machine draft
deconstruct = Разобрать
# machine draft
insert-board = Вставить плату
# machine draft
panel = { $a1 ->
    [Close] Закрыть панель
    [close] Закрыть панель
   *[Open] Открыть панель
 }
# machine draft
eject-board = Извлечь плату
# machine draft
insert-flatpack-component = Вставить деталь плоской упаковки
