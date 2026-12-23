# machine draft
there-is-space-for-envelope-inside = Мест для конвертов внутри{ $a1 }осталось: <b>{ $a2 }</b>
# machine draft
there-envelope-inside = Конвертов внутри: <b>{ $a2 ->
        [no] нет
       *[other] { $a2 }
    }</b>.
# machine draft
alt-click-to-rotate-the-output-direction = Alt-клик, чтобы повернуть направление выхода.
# machine draft
theres-no-mail-inside = Внутри нет почты!
# machine draft
dumps-envelope-on-the-floor = { CAPITALIZE(CASE($a1, "nom")) } высыпает на пол { $a2 } { $a2 ->
        [one] конверт
       *[few] конверта
        [many] конвертов
    }.
# machine draft
choose-the-department-to-sort-mail-for = Выберите отдел для сортировки почты
# machine draft
mail-sorting = Сортировка почты
# machine draft
no-mail-for-the-following-department = Нет почты для следующего отдела: { $a1 }.
# machine draft
envelope-sorted-successfully = Успешно отсортировано конвертов: { $a1 }.
# machine draft
ejects-envelope = { CAPITALIZE(CASE($a1, "nom")) } выдаёт конвертов: { $a2 }.
# machine draft
couldnt-sort-envelope = Не удалось рассортировать { $a1 } { $a1 ->
        [one] конверт
       *[few] конверта
        [many] конвертов
    }.
# machine draft
envelope-processed = Конвертов обработано: { $a1 }.
# machine draft
the-is-empty = { CAPITALIZE(CASE($a1, "nom")) } пуст{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
there-is-no-space-for-more-mail = В { CASE($a1, "pre") } нет места для новой почты!
# machine draft
loads-with = { CAPITALIZE(CASE($a1, "nom")) } заряжает { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
you-load-with = Вы заряжаете { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
some-items-are-refused = Некоторые предметы не влазят.
# machine draft
there-is-nothing-in-to-put-in = В { CASE($a1, "pre") } нет ничего, что можно положить в { CASE($a2, "acc") }!
# machine draft
the-whizzles-as-it-accepts-the = { CAPITALIZE(CASE($a1, "nom")) } жужжит, принимая { CASE($a2, "acc") }.
# machine draft
choose-the-envelope-to-eject = Выберите конверт для выброса
# machine draft
reluctantly-spits-out = { CAPITALIZE(CASE($a1, "nom")) } неохотно выплёвывает { CASE($a2, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
is-stuck-to-your-hand-you-cannot = { CAPITALIZE(CASE($a1, "nom")) } застревает на вашей руке - нельзя переместить { CASE($a1, "acc") } в { CASE($a2, "acc") }!
# machine draft
you-change-s-i-o-settings-setting = Вы меняете настройки ввода-вывода { CASE($a1, "gen") }, задавая выход { $a2 }.
# machine draft
no-more = {" "}больше не{" "}
