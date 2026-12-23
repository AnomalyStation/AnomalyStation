# machine draft
material-usage-cost-at = Затраты материалов: <b>{ $a1 }%</b>.
# machine draft
currently-configured-to-drop-printed-obj = Сейчас настроено сбрасывать напечатанные предметы <b>{ $a1 }</b>.
# machine draft
to-reset = <b>Альт-клик</b>, чтобы сбросить.
# machine draft
towards-a-direction-while-next-to-it = <b>Перетащите</b> в сторону (стоя рядом), чтобы изменить направление выброса.
# machine draft
its-maintenance-panel-can-be = Техническую панель можно { $a2 ->
        [closed] закрыть
       *[open] открыть
    } <b>отвёрткой</b>.
# machine draft
the-machine-can-be-apart = Машину можно разобрать <b>ломом</b>.
# machine draft
no-power-to-dispense-sheets = Нет питания для выдачи листов
# machine draft
unable-to-print-voltage-mismatch-in-inte = Невозможно напечатать: несоответствие напряжения во внутренней проводке.
# machine draft
currently-printing = Сейчас идёт печать.
# machine draft
no-valid-materials-with-applicable-amoun = Не обнаружено подходящих материалов в нужных количествах для этой разработки.
# machine draft
select-the-material-to-use = Выберите используемый материал{ $a1 }
# machine draft
for = {" "}для { CASE($a1, "gen") }
# machine draft
material-selection = Выбор материала
# machine draft
not-enough-materials-to-begin-production = Недостаточно материалов для начала производства.
# machine draft
unable-to-continue-production-power-fail = Невозможно продолжить производство, сбой питания.
# machine draft
unable-to-continue-production-apc-overlo = Невозможно продолжить производство, перегрузка ЛКП. Подождите { $a1 } и повторите попытку.
# machine draft
unable-to-continue-production-power-grid = Невозможно продолжить производство, перегрузка энергосети.
# machine draft
unable-to-continue-production-no-apc-in = Невозможно продолжить производство, в зоне нет ЛКП.
# machine draft
unable-to-continue-production-missing-ma = Невозможно продолжить производство, не хватает материалов.
# machine draft
printing-started = печать началась!
# machine draft
dropping = бросаете { CASE($a1, "acc") }
# machine draft
busy-printing = идёт печать!
# machine draft
drop-direction-reset = направление выброса сброшено
# machine draft
its-busy = занято!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
close-the-panel-first = сначала закройте панель!
# machine draft
begins-to-load-in = { CAPITALIZE(CASE($a1, "nom")) } начинает заряжать { CASE($a2, "acc") } в { CASE($a3, "acc") }...
# BandaStation: code/game/machinery/computer/operating_computer.dm
you-hear-the-chatter-of-a-floppy = Вы слышите жужжание дисковода для дискеты.
# machine draft
uploading-design = загрузка проекта...
# BandaStation: code/datums/elements/wall_tearer.dm
interrupted = прервано!
# machine draft
the-following-design-couldnt-be-imported = Не удалось импортировать { $a1 ->
        [s] следующие чертежи
       *[other] следующий чертёж
    }: { $a2 }
# machine draft
this-fabricator-does-not-have-the-necess = У этого фабрикатора нет ключей, необходимых для расшифровки этого чертежа.
# machine draft
deconstruct = Разобрать
# machine draft
panel = { $a1 ->
    [Close] Закрыть панель
   *[Open] Открыть панель
 }
# machine draft
reset-drop = Сбросить точку выгрузки
