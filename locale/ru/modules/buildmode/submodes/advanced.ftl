# machine draft
right-mouse-button-on-buildmode-button-l = { CAPITALIZE($a1) } -> Правая кнопка мыши на кнопке режима строительства{"\u000A"}{ $a2 } -> Левая кнопка мыши + Alt на turf/obj{"\u000A"}{ $a3 } -> Левая кнопка мыши на turf/obj{"\u000A"}{ $a4 } -> Правая кнопка мыши{"\u000A"}{"\u000A"}Используйте кнопку в левом верхнем углу, чтобы изменить направление строящихся объектов.
# machine draft
set-object-type = Задать тип объекта
# machine draft
copy-object-type = Скопировать тип объекта
# machine draft
place-objects = Размещать объекты
# machine draft
delete-objects = Удалить объекты
# machine draft
enter-typepath = Введите путь типа:
# machine draft
typepath = Путь типа
# machine draft
no-path-was-selected = Путь не выбран
# machine draft
that-path-is-not-allowed = Этот путь не разрешён.
# machine draft
is-not-something-that-can-be-built = { CAPITALIZE(CASE($a1, "nom")) } нельзя построить.
# machine draft
selected = { CAPITALIZE($a1) } ({ $a2 }) выбран{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
is-not-a-turf-object-or-mob = { CAPITALIZE(CASE($a1, "nom")) } не является ни тайлом, ни объектом, ни мобом! Выберите снова.
# machine draft
select-object-type-first = Сначала выберите тип объекта.
