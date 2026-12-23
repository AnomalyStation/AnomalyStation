# machine draft
its-buffer = Его буфер { $a1 }
# machine draft
contains = содержит { CASE($a1, "acc") }.
# machine draft
is-empty = пусто.
# machine draft
couldnt-find-apc = ЛКП не найден!
# machine draft
found-apc = ЛКП найден!
# machine draft
you-can-right-click-to-scan-for = Вы можете щёлкнуть правой кнопкой, чтобы просканировать ближайшие невидимые места. Они будут показаны ровно 8 секунд из-за ограничений батареи.
# machine draft
an-ai-is-probably-looking-at-you = ИИ (вероятно) смотрит на вас. Вам, пожалуй, стоит это спрятать.
# machine draft
you-toggle-the-ai-detection-feature-on = Вы { $a2 ->
        [on] включаете
       *[off] отключаете
    } функцию обнаружения ИИ на { CASE($a1, "pre") }.
# machine draft
puts-the-to-chest-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } приставляет { CASE($a2, "acc") } к своей груди. Похоже, это попытка отключить себе сердце импульсом!
# machine draft
no-ai-should-be-currently-looking-at = Сейчас на вас не должен смотреть ни один ИИ. Продолжайте свои тайные дела.
# machine draft
an-ai-is-getting-uncomfortably-close-may = ИИ подбирается неприятно близко. Возможно, пора бросить то, чем вы заняты.
# machine draft
recharging = перезарядка!
# machine draft
nearby-unseen-spots-shown = показаны скрытые точки поблизости
