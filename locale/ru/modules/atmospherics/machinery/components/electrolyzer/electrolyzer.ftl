# machine draft
turn = { $a1 ->
         [off] Выключить
        *[on] Включить
    }
# machine draft
panel = { $a1 ->
         [Close] Закрыть панель
         [Open] Открыть панель
         [opened] панель открыта
        *[closed] панель закрыта
    }
# machine draft
chor = { $a1 ->
         [Unan] Открепить
        *[An] Закрепить
    }
# machine draft
is-and-the-panel-is = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [on] работает
       *[off] не работает
    }, а панель { $a3 ->
        [open] открыта
       *[closed] закрыта
    }.
# BandaStation: code/modules/food_and_drinks/machinery/stove_component.dm
on = включить
# BandaStation: code/datums/components/seclight_attachable.dm
off = выключается
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# BandaStation: code/game/machinery/_machinery.dm
closed = закрыта
# machine draft
the-charge-meter-reads = Индикатор заряда показывает { $a1 }%.
# machine draft
there-is-no-power-cell-installed = Элемент питания не установлен.
# machine draft
alt-click-to-toggle = <b>Alt-клик</b>, чтобы { $a1 ->
        [off] выключить
       *[on] включить
    }.
# machine draft
it-will-drain-power-from-the = Источник энергии: { $a1 }.
# machine draft
areas-apc = ЛКП зоны
# machine draft
internal-power-cell = внутренняя батарея
# machine draft
open-panel = откройте панель!
# machine draft
cell-inside = внутри батарея!
# machine draft
inserted-cell = батарея вставлена
# machine draft
close-panel = закройте панель!
# machine draft
insert-cell-or-anchor = вставьте батарею или якорь!
# machine draft
turned = { $a1 ->
         [on] включено
        *[off] выключено
    }
# machine draft
anchor-it-to-drain-power-from-the = <b>Закрепите</b> его, чтобы он брал энергию из ЛКП зоны, а не из внутренней батареи.
# machine draft
electrolyzer = электролизёр
    .gen = электролизёра
    .dat = электролизёру
    .acc = электролизёр
    .ins = электролизёром
    .pre = электролизёре
    .gender = male
# machine draft
a-portable-electrolyzer-allowing-for-on = Переносной электролизёр, позволяющий производить водород прямо на месте. При использовании клоунами гарантия аннулируется.
