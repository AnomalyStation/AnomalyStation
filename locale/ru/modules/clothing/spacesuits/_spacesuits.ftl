# BandaStation: code/modules/clothing/spacesuits/_spacesuits.dm
you-want-proof-ill-give-you-proof = Тебе нужны доказательства? Я дам тебе доказательства! Вот доказательство того, что с тобой случится, если ты останешься здесь со своей дурью!
# machine draft
is-removing-helmet-to-make-a-point = { CAPITALIZE(CASE($a1, "nom")) } снимает шлем, чтобы доказать свою мысль! Эй, срань господня, { WORD($a3) } мёртв{ GENDER($a3) ->
        [female] а
        [neuter] о
        [plural] ы
       *[male] {""}
    }!
# machine draft
the-thermal-regulator-cuts-off-as-runs = Терморегулятор отключается, поскольку { CAPITALIZE(CASE($a1, "nom")) } разряжается.
# BandaStation: code/modules/projectiles/guns/energy.dm
error-unable-to-interface-with = ОШИБКА: невозможно взаимодействие с { CASE($a1, "ins") }.
# BandaStation: code/modules/food_and_drinks/machinery/stove_component.dm
on = включить
# BandaStation: code/datums/components/seclight_attachable.dm
off = выключается
# machine draft
the-power-meter-shows-charge-remaining = Индикатор питания показывает оставшийся заряд: { $a1 }.
# machine draft
invalid = !неверно!
# machine draft
the-cell-cover-is-open-exposing-the = Крышка элемента питания открыта, обнажая элемент и ручки настройки.
# machine draft
the-slot-for-a-cell-is-empty = Слот для элемента питания пуст.
# machine draft
is-firmly-in-place = { CAPITALIZE(CASE($a1, "nom")) } прочно стоит на месте.
# machine draft
what-temperature-would-you-like-to-set = Какую температуру вы хотите установить на терморегуляторе? ({ $a1 }-{ $a2 } градусов Цельсия)
# machine draft
you-see-the-readout-change-to-c = Вы видите, что показания меняются на { $a1 } c.
# machine draft
already-has-a-cell-installed = В { CASE($a1, "pre") } уже установлен элемент питания.
# machine draft
you-successfully-install-into = Вы успешно устанавливаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# BandaStation: code/modules/power/apc/apc_attack.dm
removes-from = { CAPITALIZE($a1) } вытаскивает { CASE($a2, "acc") } из { CASE($a3, "gen") }!
# machine draft
you-remove = Вы убираете { CASE($a1, "acc") }.
# machine draft
you-the-cell-cover-on = Вы { $a1 ->
        [open] открываете
       *[close] закрываете
    } крышку элемента питания на { CASE($a2, "pre") }.
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
close = перекрыть
# machine draft
the-thermal-regulator-on-has-no-charge = У терморегулятора { CASE($a1, "gen") } нет заряда.
# machine draft
you-turn-s-thermal-regulator = Вы { $a1 ->
        [on] включаете
       *[off] выключаете
    } терморегулятор { CASE($a2, "gen") }.
# machine draft
you-feel-s-thermal-regulator-switch-by = Вы чувствуете, как терморегулятор { CASE($a1, "gen") } сам по себе { $a2 ->
        [on] включается
       *[off] выключается
    }!
# machine draft
is-beating-self-with-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } избивает себя { CASE($a3, "ins") }! Похоже на попытку самоубийства!
# machine draft
the-thermal-regulator-is-and-the-tempera = Терморегулятор { $a1 ->
        [on] включён
       *[off] выключен
    }, установленная температура — { $a2 } &deg;C ({ $a3 } &deg;F)
# machine draft
thermal-regulator-restrictions-overridde = ограничения терморегулятора обойдены
