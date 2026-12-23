# machine draft
you-start-putting-into = Вы начинаете класть { CASE($a1, "acc") } в { CASE($a2, "acc") }...
# machine draft
starts-putting-into-the = { CAPITALIZE(CASE($a1, "nom")) } начинает класть { CASE($a2, "acc") } в { CASE($a3, "acc") }.
# machine draft
successfully-loaded-into-life-support-fu = { CAPITALIZE(CASE($a1, "nom")) } успешно загружен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } в { CASE($a2, "acc") }. Функции жизнеобеспечения включены.
# machine draft
loads-into = { CAPITALIZE(CASE($a1, "nom")) } загружает { CASE($a2, "acc") } в { CASE($a3, "acc") }.
# machine draft
will-not-fit-into-the-sleeper-because = { CAPITALIZE(CASE($a1, "nom")) } не поместится в спальную капсулу, потому что пристёгнут{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[male] {""}
    } к { CASE($a3, "dat") }!
# machine draft
the-sleeper-is-already-occupied = Спальная капсула уже занята!
# machine draft
ejected-life-support-functions-disabled = { CAPITALIZE(CASE($a1, "nom")) } извлечён. Функции жизнеобеспечения отключены.
# machine draft
unable-to-detach-equipment-occupied = Не удаётся отсоединить { CASE($a1, "acc") } — оборудование занято!
# machine draft
deactivated-no-power = { CAPITALIZE(CASE($a1, "nom")) } деактивирован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } - нет питания.
# machine draft
no-longer-detected-life-support-function = { CAPITALIZE(CASE($a1, "nom")) } больше не обнаруживается. Функции жизнеобеспечения отключены.
# machine draft
injecting-with-units-of = Введение { CASE($a1, "dat") } { $a2 } ед. { CASE($a3, "gen") }.
# machine draft
reagent-processing-started = Обработка реагентов начата.
# machine draft
no-syringes-loaded = Шприцы не заряжены.
# machine draft
no-available-reagents-to-load-syringe-wi = Нет доступных реагентов для заполнения шприца.
# machine draft
s-syringe-chamber-is-full = Камера шприца { CASE($a1, "gen") } заполнена!
# machine draft
unable-to-load-syringe = Не удаётся зарядить шприц!
# machine draft
syringe-loaded = Шприц заряжен.
# machine draft
the-object-is-too-far-away = Объект слишком далеко!
# machine draft
no-reagent-info-gained-from = Информация о реагентах из { CASE($a1, "gen") } не получена.
# machine draft
analyzing-reagents = Анализ реагентов...
# machine draft
reagent-analyzed-identified-as-and-added = Реагент проанализирован, определён как { $a1 } и добавлен в базу данных.
# machine draft
analysis-complete = Анализ завершён.
# machine draft
reagent-processing-stopped = Обработка реагентов остановлена.
# machine draft
will-not-fit-into-the-sleeper-because-2 = { CAPITALIZE(CASE($a1, "nom")) } не поместится в спальную капсулу: мешают прикреплённые существа!
# machine draft
the-might-be-lethally-chambered-you-dont = Возможно, в { CASE($a1, "pre") } смертельный заряд! Вы не хотите никому навредить...
# machine draft
added-to-production = { $a1 } — добавлено в производство
