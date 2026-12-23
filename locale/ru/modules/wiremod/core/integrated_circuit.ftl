# machine draft
the-charge-meter-reads = Индикатор заряда показывает { $a1 }%.
# machine draft
there-is-no-power-cell-installed = Элемент питания не установлен.
# machine draft
there-already-is-a-cell-inside = внутри уже есть элемент питания!
# machine draft
inserts-a-power-cell-into = { CAPITALIZE(CASE($a1, "nom")) } вставляет элемент питания в { CASE($a2, "acc") }.
# machine draft
you-insert-the-power-cell-into = Вы вставляете элемент питания в { CASE($a1, "acc") }.
# machine draft
owner-id-set-for = владелец ID установлен: { CASE($a1, "acc") }
# machine draft
power-cell-missing = нет батареи!
# machine draft
unscrews-the-power-cell-from = { CAPITALIZE(CASE($a1, "nom")) } выкручивает батарею из { CASE($a2, "gen") }.
# machine draft
you-unscrew-the-power-cell-from = Вы выкручиваете батарею из { CASE($a1, "gen") }.
# machine draft
updated-s-value-to-marked-object = значение { CASE($a1, "gen") } обновлено на помеченный объект.
# machine draft
cleared-port-s-value = Значение порта («{ $a1 }») очищено.
# machine draft
updated-port-s-value-to-the-marked = Значение порта ('{ $a1 }') обновлено до помеченной сущности.
# machine draft
value = { $a1 } значение: { $a2 }
# machine draft
setter-and-getter-count-at-maximum-capac = достигнуто максимальное количество сеттеров и геттеров
# machine draft
linked-printer-not-found = подключённый принтер не найден!
# machine draft
failed-to-make-the-component = не удалось сделать компонент!
# machine draft
circuit-needs-to-be-in-a-compatible = схема должна находиться в совместимой оболочке
# machine draft
you-cant-insert-multiple-instances-of-th = Нельзя вставить несколько экземпляров этого компонента в одну схему!
# machine draft
text = { $a1 } ({ $a2 })
    .gen = { CASE($a1, "gen") } ({ $a2 })
    .dat = { CASE($a1, "dat") } ({ $a2 })
    .acc = { CASE($a1, "acc") } ({ $a2 })
    .ins = { CASE($a1, "ins") } ({ $a2 })
    .pre = { CASE($a1, "pre") } ({ $a2 })
    .gender = { GENDER($a1) }
