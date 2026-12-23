# machine draft
alt-click-to-toggle-cup-lid = Alt-клик, чтобы переключить крышку стакана.
# machine draft
the-cap-seems-to-be-missing = Похоже, колпачка нет.
# machine draft
the-cap-is-firmly-on-to-prevent = Крышка плотно закрыта, чтобы не расплескать. Alt-клик, чтобы снять крышку.
# machine draft
the-cap-has-been-taken-off-alt = Колпачок снят. Alt-клик, чтобы надеть колпачок.
# machine draft
the-cap-seems-to-be-missing-where = Кажется, колпачок пропал! Куда он делся?
# machine draft
you-fumble-with-s-cap-the-cap = Вы возитесь с крышкой { CASE($a1, "gen") }! Крышка падает на землю и просто исчезает. Куда она, чёрт возьми, делась?
# machine draft
you-remove-the-cap-from = Вы снимаете колпачок с { CASE($a1, "gen") }.
# machine draft
you-put-the-cap-on = Вы надеваете колпачок на { CASE($a1, "acc") }.
# machine draft
lands-upright = { CAPITALIZE(CASE($a1, "nom")) } приземляется на ноги!
# machine draft
the-writing-reads = Надпись гласит: «{ $a1 }».
# machine draft
alt-click-to-disable-custom-drink-naming = Alt-клик, чтобы отключить своё название напитка
# machine draft
alt-click-to-enable-custom-drink-naming = Alt-клик, чтобы включить пользовательское название напитка
# machine draft
drinks-poured-from-this-shaker-will-have = Напитки, налитые из этого шейкера, будут называться так: { $a1 }
# machine draft
drinks-poured-from-this-shaker-will-have-2 = Напитки, налитые из этого шейкера, будут иметь следующее описание: { $a1 }
# machine draft
drink-name = Название напитка
# machine draft
set-drink-name = Задать название напитка
# machine draft
drink-description = Описание напитка
# machine draft
set-drink-description = Задать описание напитка
# machine draft
a-cheap-mass-produced-style-of-cup = Дешёвый массовый стаканчик, какие обычно берут на вечеринки. Ого, а этот красный! Какого чёрта?
# machine draft
nanotrasen-20th-anniversary-shaker = юбилейный шейкер к 20-летию Нанотрейзен
    .gen = юбилейного шейкера к 20-летию Нанотрейзен
    .dat = юбилейному шейкеру к 20-летию Нанотрейзен
    .acc = юбилейный шейкер к 20-летию Нанотрейзен
    .ins = юбилейным шейкером к 20-летию Нанотрейзен
    .pre = юбилейном шейкере к 20-летию Нанотрейзен
    .gender = male
# machine draft
custom-drinks-disabled = свои напитки отключены
# machine draft
invalid-drink-name = недопустимое название напитка!
# machine draft
invalid-drink-description = недопустимое описание напитка!
# machine draft
now-pouring-custom-drinks = теперь разливаются свои напитки
# machine draft
lid = { $a1 ->
    [Close] Закрыть крышку
    [Add] Закрыть крышку
    [Remove] Снять крышку
   *[Open] Открыть крышку
 }
# machine draft
custom-drinks = { $a1 ->
        [Disable] Отключить
       *[Enable] Включить
    } свои напитки
